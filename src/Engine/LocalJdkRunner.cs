using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Java21VisualTutorWpf.Config;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.Engine
{
    /// <summary>
    /// Compiles and executes Java SE 21 source code using local JDK (javac + java) with
    /// full Windows Traditional Chinese UTF-8 safety (JEP 400 stdout/stderr UTF-8 flags + CP950 fallback).
    /// </summary>
    public static class LocalJdkRunner
    {
        public static readonly string[] RequiredUtf8Flags = new[]
        {
            "-Dfile.encoding=UTF-8",
            "-Dstdout.encoding=UTF-8",
            "-Dstderr.encoding=UTF-8",
            "-Dsun.stdout.encoding=UTF-8",
            "-Dsun.stderr.encoding=UTF-8",
            "-J-Dstdout.encoding=UTF-8",
            "-J-Dstderr.encoding=UTF-8"
        };

        public static string DecodeProcessBytes(byte[] raw)
        {
            if (raw == null || raw.Length == 0) return "";
            try
            {
                var strictUtf8 = new UTF8Encoding(false, true);
                return strictUtf8.GetString(raw);
            }
            catch (DecoderFallbackException)
            {
                int[] fallbackCodePages = new[] { 950, 936 };
                foreach (int cp in fallbackCodePages)
                {
                    try
                    {
                        var enc = Encoding.GetEncoding(cp, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
                        return enc.GetString(raw);
                    }
                    catch { }
                }
                return Encoding.UTF8.GetString(raw);
            }
        }

        public static JdkRunResult RunCode(string code, JdkInfo jdkInfo)
        {
            if (jdkInfo == null || !jdkInfo.Available)
            {
                return new JdkRunResult
                {
                    Ok = false,
                    Available = false,
                    Message = "本機未偵測到完整的 JDK (javac + java)，但離線視覺化詳解、流程圖與 Stack/Heap 模擬仍可 100% 正常使用。"
                };
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                return new JdkRunResult
                {
                    Ok = false,
                    Available = true,
                    Stage = "validate",
                    Stderr = "請先輸入 Java 程式碼"
                };
            }

            Match pkgM = Regex.Match(code, @"^\s*package\s+([\w.]+)\s*;", RegexOptions.Multiline);
            string pkgName = pkgM.Success ? pkgM.Groups[1].Value : "";

            Match pubM = Regex.Match(code, @"\bpublic\s+class\s+(\w+)");
            Match anyM = Regex.Match(code, @"\bclass\s+(\w+)");
            string className = pubM.Success ? pubM.Groups[1].Value : (anyM.Success ? anyM.Groups[1].Value : "Main");
            string fqcn = !string.IsNullOrEmpty(pkgName) ? (pkgName + "." + className) : className;

            string src = code;
            if (!anyM.Success)
            {
                src = "public class " + className + " {\n    public static void main(String[] args) {\n" + code + "\n    }\n}\n";
            }

            string tmpDir = Path.Combine(Path.GetTempPath(), "java21_wpf_run_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tmpDir);
            var sw = Stopwatch.StartNew();

            try
            {
                string javaFile = Path.Combine(tmpDir, className + ".java");
                File.WriteAllText(javaFile, src, new UTF8Encoding(false));

                string javacArgs = string.Format(
                    "-encoding UTF-8 -J-Dfile.encoding=UTF-8 -J-Dstdout.encoding=UTF-8 -J-Dstderr.encoding=UTF-8 -d \"{0}\" \"{1}\"",
                    tmpDir, javaFile);

                var comp = RunProcessCaptureBytes(jdkInfo.JavacPath, javacArgs, tmpDir, 12000);
                if (comp.TimedOut)
                {
                    return new JdkRunResult { Ok = false, Available = true, Stage = "compile", Stderr = "編譯逾時（超過 12 秒）", DurationMs = sw.ElapsedMilliseconds };
                }

                string compOut = DecodeProcessBytes(comp.Stdout);
                string compErr = DecodeProcessBytes(comp.Stderr);
                if (comp.ExitCode != 0)
                {
                    return new JdkRunResult
                    {
                        Ok = false,
                        Available = true,
                        Stage = "compile",
                        ExitCode = comp.ExitCode,
                        Stdout = compOut,
                        Stderr = compErr,
                        DurationMs = sw.ElapsedMilliseconds
                    };
                }

                // Java 18+/21 (JEP 400): Force UTF-8 across file/stdout/stderr/sun properties
                string javaArgs = string.Format(
                    "-Dfile.encoding=UTF-8 -Dstdout.encoding=UTF-8 -Dstderr.encoding=UTF-8 -Dsun.stdout.encoding=UTF-8 -Dsun.stderr.encoding=UTF-8 -cp \"{0}\" {1}",
                    tmpDir, fqcn);

                var run = RunProcessCaptureBytes(jdkInfo.JavaPath, javaArgs, tmpDir, 6000);
                if (run.TimedOut)
                {
                    return new JdkRunResult
                    {
                        Ok = false,
                        Available = true,
                        Stage = "run",
                        Stderr = "執行逾時（超過 6 秒，請檢查是否有無窮迴圈或等待 GUI 關閉）",
                        DurationMs = sw.ElapsedMilliseconds
                    };
                }

                return new JdkRunResult
                {
                    Ok = run.ExitCode == 0,
                    Available = true,
                    Stage = "run",
                    ClassName = fqcn,
                    ExitCode = run.ExitCode,
                    Stdout = DecodeProcessBytes(run.Stdout),
                    Stderr = DecodeProcessBytes(run.Stderr),
                    DurationMs = sw.ElapsedMilliseconds
                };
            }
            catch (Exception ex)
            {
                return new JdkRunResult
                {
                    Ok = false,
                    Available = true,
                    Stage = "run",
                    Stderr = "執行本機 JDK 時發生例外：" + ex.Message,
                    DurationMs = sw.ElapsedMilliseconds
                };
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
                }
                catch { }
            }
        }

        private sealed class ProcCapture
        {
            public bool TimedOut;
            public int ExitCode;
            public byte[] Stdout;
            public byte[] Stderr;
        }

        private static ProcCapture RunProcessCaptureBytes(string fileName, string arguments, string workDir, int timeoutMs)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (var proc = new Process { StartInfo = psi })
            {
                proc.Start();
                var outMs = new MemoryStream();
                var errMs = new MemoryStream();

                var tOut = System.Threading.Tasks.Task.Factory.StartNew(() =>
                {
                    try { proc.StandardOutput.BaseStream.CopyTo(outMs); } catch { }
                });
                var tErr = System.Threading.Tasks.Task.Factory.StartNew(() =>
                {
                    try { proc.StandardError.BaseStream.CopyTo(errMs); } catch { }
                });

                bool finished = proc.WaitForExit(timeoutMs);
                if (!finished)
                {
                    try { proc.Kill(); } catch { }
                    return new ProcCapture { TimedOut = true, ExitCode = -1, Stdout = new byte[0], Stderr = new byte[0] };
                }

                System.Threading.Tasks.Task.WaitAll(new[] { tOut, tErr }, 1500);
                return new ProcCapture
                {
                    TimedOut = false,
                    ExitCode = proc.ExitCode,
                    Stdout = outMs.ToArray(),
                    Stderr = errMs.ToArray()
                };
            }
        }
    }
}
