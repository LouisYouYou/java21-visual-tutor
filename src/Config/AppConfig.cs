using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Java21VisualTutorWpf.Config
{
    public sealed class JdkInfo
    {
        public bool Available { get; set; }
        public string JavaPath { get; set; }
        public string JavacPath { get; set; }
        public string VersionHint { get; set; }
    }

    public static class AppConfig
    {
        public const string AppName = "Java21 Visual Tutor";
        public const string AppVersion = "2.2.0";

        private static string _dataDirOverride;

        public static string BaseDirectory
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static void SetDataDirectoryOverride(string dir)
        {
            _dataDirOverride = dir;
        }

        private const int APPMODEL_ERROR_NO_PACKAGE = 15700;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = false)]
        private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, StringBuilder packageFullName);

        /// <summary>
        /// Returns the current MSIX Package Full Name if running inside a packaged MSIX container,
        /// or null when running as a standalone portable executable.
        /// </summary>
        public static string GetCurrentMsixPackageFullName()
        {
            try
            {
                int len = 0;
                int rc = GetCurrentPackageFullName(ref len, null);
                if (rc == APPMODEL_ERROR_NO_PACKAGE || len <= 0) return null;
                var sb = new StringBuilder(len);
                rc = GetCurrentPackageFullName(ref len, sb);
                return rc == 0 ? sb.ToString() : null;
            }
            catch
            {
                return null;
            }
        }

        public static bool IsRunningAsMsixPackage()
        {
            return !string.IsNullOrEmpty(GetCurrentMsixPackageFullName());
        }

        public static string GetDataRoot()
        {
            if (!string.IsNullOrEmpty(_dataDirOverride))
            {
                Directory.CreateDirectory(_dataDirOverride);
                return _dataDirOverride;
            }

            string envOverride = Environment.GetEnvironmentVariable("JAVA21_TUTOR_DATA_DIR");
            if (!string.IsNullOrEmpty(envOverride))
            {
                Directory.CreateDirectory(envOverride);
                return envOverride;
            }

            // Inside MSIX (WindowsApps read-only package folder), always store SQLite DB in LocalAppData
            if (IsRunningAsMsixPackage())
            {
                return GetLocalAppDataRoot();
            }

            string candidate = Path.Combine(BaseDirectory, "data");
            try
            {
                Directory.CreateDirectory(candidate);
                string probe = Path.Combine(candidate, ".write_test");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return candidate;
            }
            catch
            {
                return GetLocalAppDataRoot();
            }
        }

        private static string GetLocalAppDataRoot()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(localApp))
            {
                localApp = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
            string fallback = Path.Combine(localApp, "Java21VisualTutorWpf", "data");
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        public static string GetDefaultDbPath()
        {
            return Path.Combine(GetDataRoot(), "java21_learning.db");
        }

        public static JdkInfo DetectLocalJdk()
        {
            string javaBin = FindExecutableOnPath("java.exe");
            string javacBin = FindExecutableOnPath("javac.exe");

            // Prefer concrete JDK installation under C:\Program Files\Java\jdk-* if PATH points to Oracle javapath stub or missing
            string concreteJdkDir = FindInstalledJdkDirectory();
            if (!string.IsNullOrEmpty(concreteJdkDir))
            {
                string j1 = Path.Combine(concreteJdkDir, "bin", "java.exe");
                string jc1 = Path.Combine(concreteJdkDir, "bin", "javac.exe");
                if (File.Exists(j1) && File.Exists(jc1))
                {
                    javaBin = j1;
                    javacBin = jc1;
                }
            }

            string hint = "";
            if (!string.IsNullOrEmpty(javacBin))
            {
                try
                {
                    DirectoryInfo binDir = Directory.GetParent(javacBin);
                    if (binDir != null && binDir.Parent != null)
                    {
                        hint = binDir.Parent.Name;
                    }
                }
                catch { }
            }

            return new JdkInfo
            {
                Available = !string.IsNullOrEmpty(javaBin) && !string.IsNullOrEmpty(javacBin) && File.Exists(javaBin) && File.Exists(javacBin),
                JavaPath = javaBin,
                JavacPath = javacBin,
                VersionHint = hint
            };
        }

        private static string FindInstalledJdkDirectory()
        {
            string javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(javaHome) && File.Exists(Path.Combine(javaHome, "bin", "javac.exe")))
            {
                return javaHome;
            }

            string[] roots = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Java"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Eclipse Adoptium"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Zulu")
            };

            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                try
                {
                    var dirs = Directory.GetDirectories(root)
                        .Where(d => File.Exists(Path.Combine(d, "bin", "javac.exe")) && File.Exists(Path.Combine(d, "bin", "java.exe")))
                        .OrderByDescending(d => d.IndexOf("21", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0)
                        .ThenByDescending(d => d, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    if (dirs.Count > 0)
                    {
                        return dirs[0];
                    }
                }
                catch { }
            }
            return null;
        }

        private static string FindExecutableOnPath(string exeName)
        {
            string pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrEmpty(pathEnv)) return null;
            string[] parts = pathEnv.Split(Path.PathSeparator);
            foreach (string p in parts)
            {
                if (string.IsNullOrWhiteSpace(p)) continue;
                try
                {
                    string candidate = Path.Combine(p.Trim().Trim('"'), exeName);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
                catch { }
            }
            return null;
        }
    }
}
