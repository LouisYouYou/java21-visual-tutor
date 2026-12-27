using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Java21 Visual Tutor")]
[assembly: AssemblyDescription("Java SE 21 程式碼即時白話詳解、圖視化流程圖、Stack/Heap 記憶體動畫與智慧學習系統")]
[assembly: AssemblyCompany("Java21 Visual Tutor")]
[assembly: AssemblyProduct("Java21 Visual Tutor")]
[assembly: AssemblyVersion("1.4.2.0")]
[assembly: AssemblyFileVersion("1.4.2.0")]

namespace Java21VisualTutorLauncher
{
    internal static class NativeMethods
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        public const uint WM_CLOSE = 0x0010;
        public const int SW_RESTORE = 9;

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    }

    internal static class Program
    {
        private static readonly string UrlStateFile = Path.Combine(Path.GetTempPath(), "Java21VisualTutor_active_url.txt");
        internal static readonly string WebAppProfileMarker = Path.Combine("Java21VisualTutor", "WebAppProfile");

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool checkHealthOnly = false;
            foreach (string arg in args)
            {
                if (string.Equals(arg, "--check-health", StringComparison.OrdinalIgnoreCase))
                {
                    checkHealthOnly = true;
                }
            }

            if (checkHealthOnly)
            {
                return RunSelfCheck();
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, @"Local\Java21VisualTutor_Desktop_Mutex_v1", out createdNew))
            {
                if (!createdNew)
                {
                    if (BringExistingAppWindowToFront())
                    {
                        return 0;
                    }
                    try
                    {
                        if (File.Exists(UrlStateFile))
                        {
                            string existingUrl = File.ReadAllText(UrlStateFile).Trim();
                            if (!string.IsNullOrEmpty(existingUrl))
                            {
                                OpenDesktopWindow(existingUrl);
                                return 0;
                            }
                        }
                    }
                    catch { }
                    MessageBox.Show(
                        "Java21 Visual Tutor 已在背景執行中，請點擊右下角系統匣圖示開啟視窗。",
                        "Java21 Visual Tutor",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                    return 0;
                }

                try
                {
                    using (TutorTrayContext ctx = new TutorTrayContext())
                    {
                        if (ctx.StartApp())
                        {
                            Application.Run(ctx);
                        }
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "啟動 Java21 Visual Tutor 時發生錯誤：\n\n" + ex.Message,
                        "Java21 Visual Tutor 啟動錯誤",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                    return 1;
                }
            }
        }

        private static int RunSelfCheck()
        {
            Process pyProc = null;
            string baseUrl = null;
            try
            {
                string appRoot = ResolveAppRoot();
                string pyExe = ResolvePythonExe(appRoot);
                string mainPy = Path.Combine(appRoot, "app", "main.py");
                if (string.IsNullOrEmpty(pyExe) || !File.Exists(mainPy))
                {
                    Console.Error.WriteLine("SELFCHECK_FAIL missing python or app/main.py");
                    return 2;
                }

                int port = FindFreePort(18990);
                baseUrl = "http://127.0.0.1:" + port;
                pyProc = StartBackendProcess(pyExe, appRoot, port);
                string healthUrl = baseUrl + "/api/health";
                if (!WaitForHealth(healthUrl, 12000))
                {
                    Console.Error.WriteLine("SELFCHECK_FAIL health timeout");
                    return 3;
                }
                Console.WriteLine("SELFCHECK_PASS " + healthUrl);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELFCHECK_ERROR " + ex.Message);
                return 4;
            }
            finally
            {
                StopBackendGracefully(pyProc, baseUrl);
            }
        }

        internal static string ResolveAppRoot()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            if (File.Exists(Path.Combine(exeDir, "app", "main.py")))
                return exeDir;
            DirectoryInfo parent = Directory.GetParent(exeDir.TrimEnd('\\'));
            if (parent != null && File.Exists(Path.Combine(parent.FullName, "app", "main.py")))
                return parent.FullName;
            return exeDir;
        }

        internal static string ResolvePythonExe(string appRoot)
        {
            string bundled = Path.Combine(appRoot, "runtime", "python", "python.exe");
            if (File.Exists(bundled)) return bundled;

            string[] candidates = new[] { "python.exe", "py.exe" };
            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathEnv.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                foreach (string c in candidates)
                {
                    string full = Path.Combine(dir.Trim(), c);
                    if (File.Exists(full)) return full;
                }
            }
            return null;
        }

        internal static int FindFreePort(int preferredStart)
        {
            for (int port = preferredStart; port < preferredStart + 100; port++)
            {
                try
                {
                    TcpListener l = new TcpListener(IPAddress.Loopback, port);
                    l.Start();
                    l.Stop();
                    return port;
                }
                catch { }
            }
            TcpListener any = new TcpListener(IPAddress.Loopback, 0);
            any.Start();
            int picked = ((IPEndPoint)any.LocalEndpoint).Port;
            any.Stop();
            return picked;
        }

        internal static Process StartBackendProcess(string pyExe, string appRoot, int port)
        {
            int myPid = Process.GetCurrentProcess().Id;
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = pyExe,
                Arguments = "-m app.main --host 127.0.0.1 --port " + port + " --parent-pid " + myPid,
                WorkingDirectory = appRoot,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            psi.EnvironmentVariables["PYTHONUTF8"] = "1";
            psi.EnvironmentVariables["JAVA21_TUTOR_PORT"] = port.ToString();
            return Process.Start(psi);
        }

        internal static bool WaitForHealth(string healthUrl, int timeoutMs)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(healthUrl);
                    req.Timeout = 1500;
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    {
                        if ((int)resp.StatusCode == 200) return true;
                    }
                }
                catch
                {
                    Thread.Sleep(150);
                }
            }
            return false;
        }

        internal static string FindChromiumBrowser()
        {
            string[] paths = new[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
            };
            foreach (string p in paths)
            {
                if (File.Exists(p)) return p;
            }
            return null;
        }

        private static List<int> FindIsolatedBrowserPids()
        {
            List<int> pids = new List<int>();
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='msedge.exe' OR Name='chrome.exe'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string cmd = obj["CommandLine"] as string;
                        if (!string.IsNullOrEmpty(cmd) &&
                            cmd.IndexOf(WebAppProfileMarker, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            pids.Add(Convert.ToInt32(obj["ProcessId"]));
                        }
                    }
                }
            }
            catch { }
            return pids;
        }

        internal static bool BringExistingAppWindowToFront()
        {
            HashSet<uint> appPids = new HashSet<uint>();
            foreach (int pid in FindIsolatedBrowserPids())
            {
                appPids.Add((uint)pid);
            }
            if (appPids.Count == 0) return false;

            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumWindows((hWnd, lParam) =>
            {
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                if (!appPids.Contains(pid)) return true;

                int len = NativeMethods.GetWindowTextLength(hWnd);
                if (len <= 0) return true;
                StringBuilder sb = new StringBuilder(len + 1);
                NativeMethods.GetWindowText(hWnd, sb, sb.Capacity);
                string title = sb.ToString();
                if (title.IndexOf("Java21 Visual Tutor", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    found = hWnd;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            if (found != IntPtr.Zero)
            {
                NativeMethods.ShowWindow(found, NativeMethods.SW_RESTORE);
                NativeMethods.SetForegroundWindow(found);
                return true;
            }
            return false;
        }

        internal static void OpenDesktopWindow(string url)
        {
            if (BringExistingAppWindowToFront())
            {
                return;
            }

            string browser = FindChromiumBrowser();
            if (!string.IsNullOrEmpty(browser))
            {
                string profileDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    WebAppProfileMarker
                );
                Directory.CreateDirectory(profileDir);
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = browser,
                    Arguments = "--app=\"" + url + "\" --user-data-dir=\"" + profileDir + "\" --window-size=1440,920",
                    UseShellExecute = false,
                };
                Process.Start(psi);
            }
            else
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
        }

        internal static void CloseAllAppBrowserWindows()
        {
            List<int> browserPids = FindIsolatedBrowserPids();
            if (browserPids.Count == 0) return;

            HashSet<uint> pidSet = new HashSet<uint>();
            foreach (int pid in browserPids) pidSet.Add((uint)pid);

            // Step 1: Send gentle WM_CLOSE to all top-level windows belonging strictly to our isolated WebAppProfile
            try
            {
                NativeMethods.EnumWindows((hWnd, lParam) =>
                {
                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                    if (pidSet.Contains(pid))
                    {
                        NativeMethods.PostMessage(hWnd, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }

            Thread.Sleep(350);

            // Step 2: Force-terminate any remaining background processes strictly belonging to Java21VisualTutor\WebAppProfile
            foreach (int pid in FindIsolatedBrowserPids())
            {
                try
                {
                    Process p = Process.GetProcessById(pid);
                    if (!p.HasExited)
                    {
                        p.Kill();
                        p.WaitForExit(1500);
                    }
                    p.Dispose();
                }
                catch { }
            }
        }

        internal static void StopBackendGracefully(Process proc, string baseUrl)
        {
            if (proc == null) return;
            try
            {
                if (!string.IsNullOrEmpty(baseUrl) && !proc.HasExited)
                {
                    try
                    {
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(baseUrl + "/api/shutdown");
                        req.Method = "POST";
                        req.ContentLength = 0;
                        req.Timeout = 1000;
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse()) { }
                    }
                    catch { }
                    proc.WaitForExit(1500);
                }
                if (!proc.HasExited)
                {
                    proc.Kill();
                    proc.WaitForExit(3000);
                }
            }
            catch { }
            try { proc.Dispose(); } catch { }
        }

        internal static void KillStaleAppBackends(string appRoot)
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT ProcessId, ExecutablePath, CommandLine FROM Win32_Process WHERE Name='python.exe' OR Name='pythonw.exe'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string cmd = (obj["CommandLine"] as string) ?? "";
                        string exe = (obj["ExecutablePath"] as string) ?? "";
                        bool isOurBackend =
                            cmd.IndexOf("-m app.main", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            (
                                exe.IndexOf("Java21VisualTutor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                cmd.IndexOf("Java21VisualTutor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                (!string.IsNullOrEmpty(appRoot) && exe.IndexOf(appRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) >= 0)
                            );
                        if (isOurBackend)
                        {
                            try
                            {
                                int pid = Convert.ToInt32(obj["ProcessId"]);
                                Process p = Process.GetProcessById(pid);
                                if (!p.HasExited)
                                {
                                    p.Kill();
                                    p.WaitForExit(1500);
                                }
                                p.Dispose();
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }
        }

        internal static void SaveActiveUrl(string url)
        {
            try { File.WriteAllText(UrlStateFile, url); } catch { }
        }

        internal static void ClearActiveUrl()
        {
            try { if (File.Exists(UrlStateFile)) File.Delete(UrlStateFile); } catch { }
        }
    }

    internal sealed class TutorTrayContext : ApplicationContext
    {
        private NotifyIcon _trayIcon;
        private Process _backendProc;
        private string _appUrl;
        private string _appRoot;
        private bool _exiting;

        public bool StartApp()
        {
            _appRoot = Program.ResolveAppRoot();
            string pyExe = Program.ResolvePythonExe(_appRoot);
            string mainPy = Path.Combine(_appRoot, "app", "main.py");

            if (string.IsNullOrEmpty(pyExe))
            {
                MessageBox.Show(
                    "找不到內建 Python 執行環境 (runtime\\python\\python.exe) 或系統 Python。",
                    "Java21 Visual Tutor",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return false;
            }
            if (!File.Exists(mainPy))
            {
                MessageBox.Show(
                    "找不到主程式檔案：" + mainPy,
                    "Java21 Visual Tutor",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return false;
            }

            int port = Program.FindFreePort(18990);
            _appUrl = "http://127.0.0.1:" + port;
            _backendProc = Program.StartBackendProcess(pyExe, _appRoot, port);

            if (!Program.WaitForHealth(_appUrl + "/api/health", 15000))
            {
                Program.StopBackendGracefully(_backendProc, _appUrl);
                MessageBox.Show(
                    "Java21 Visual Tutor 本地智慧學習伺服器啟動逾時，請確認防毒軟體未攔截本地連線。",
                    "Java21 Visual Tutor",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return false;
            }

            Program.SaveActiveUrl(_appUrl);
            SetupTray();
            Program.OpenDesktopWindow(_appUrl);
            return true;
        }

        private void SetupTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("開啟 Java21 Visual Tutor 視窗", null, (s, e) => Program.OpenDesktopWindow(_appUrl));
            menu.Items.Add("以預設瀏覽器開啟", null, (s, e) => Process.Start(new ProcessStartInfo { FileName = _appUrl, UseShellExecute = true }));
            menu.Items.Add("開啟學習資料庫資料夾 (data)", null, (s, e) =>
            {
                string dataDir = Path.Combine(_appRoot, "data");
                Directory.CreateDirectory(dataDir);
                Process.Start(new ProcessStartInfo { FileName = dataDir, UseShellExecute = true });
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("結束 Java21 Visual Tutor", null, (s, e) => ExitApp());

            Icon appIcon = SystemIcons.Application;
            try
            {
                appIcon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location) ?? SystemIcons.Application;
            }
            catch { }

            _trayIcon = new NotifyIcon
            {
                Icon = appIcon,
                Text = "Java21 Visual Tutor (" + _appUrl + ")",
                ContextMenuStrip = menu,
                Visible = true,
            };
            _trayIcon.DoubleClick += (s, e) => Program.OpenDesktopWindow(_appUrl);
            _trayIcon.ShowBalloonTip(
                2500,
                "Java21 Visual Tutor 已啟動",
                "Java SE 21 視覺化導師與智慧學習庫運行於 " + _appUrl,
                ToolTipIcon.Info
            );
        }

        private void PerformFullShutdown()
        {
            if (_exiting) return;
            _exiting = true;

            // 1. Immediately remove tray icon so no ghost icon lingers in taskbar notification area
            if (_trayIcon != null)
            {
                try
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                catch { }
                _trayIcon = null;
            }
            try { Application.DoEvents(); } catch { }

            // 2. Close all open or minimized Java21 Visual Tutor desktop app windows (isolated WebAppProfile)
            Program.CloseAllAppBrowserWindows();

            // 3. Shut down Python backend gracefully + sweep any stale Java21VisualTutor python processes
            Program.ClearActiveUrl();
            Program.StopBackendGracefully(_backendProc, _appUrl);
            _backendProc = null;
            Program.KillStaleAppBackends(_appRoot);
        }

        private void ExitApp()
        {
            PerformFullShutdown();
            ExitThread();
            Application.Exit();
            Environment.Exit(0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                PerformFullShutdown();
            }
            base.Dispose(disposing);
        }
    }
}
