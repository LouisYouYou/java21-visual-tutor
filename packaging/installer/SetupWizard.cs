using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Management;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Java21 Visual Tutor Setup")]
[assembly: AssemblyDescription("Java21 Visual Tutor Windows 64-bit 標準安裝程式")]
[assembly: AssemblyCompany("Java21 Visual Tutor")]
[assembly: AssemblyProduct("Java21 Visual Tutor")]
[assembly: AssemblyVersion("1.4.2.0")]
[assembly: AssemblyFileVersion("1.4.2.0")]

namespace Java21VisualTutorSetup
{
    internal static class Program
    {
        internal const string AppVersion = "1.4.2";
        internal const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Java21VisualTutor";

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool silent = false;
            string customDir = null;
            bool skipShortcuts = false;
            foreach (string arg in args)
            {
                if (string.Equals(arg, "/S", StringComparison.OrdinalIgnoreCase)) silent = true;
                else if (string.Equals(arg, "/NOSHORTCUTS", StringComparison.OrdinalIgnoreCase)) skipShortcuts = true;
                else if (arg.StartsWith("/D=", StringComparison.OrdinalIgnoreCase))
                    customDir = arg.Substring(3).Trim('"');
            }

            string defaultDir = customDir ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Java21VisualTutor"
            );

            if (silent)
            {
                try
                {
                    InstallEngine.ExecuteInstall(defaultDir, !skipShortcuts, !skipShortcuts, !skipShortcuts, null);
                    Console.WriteLine("INSTALL_OK " + defaultDir);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("INSTALL_FAIL " + ex.Message);
                    return 1;
                }
            }

            Application.Run(new SetupForm(defaultDir));
            return 0;
        }
    }

    internal static class InstallEngine
    {
        public static void ExecuteInstall(
            string targetDir,
            bool createDesktopShortcut,
            bool createStartMenuShortcut,
            bool registerUninstall,
            Action<int, string> onProgress)
        {
            if (string.IsNullOrWhiteSpace(targetDir))
                throw new ArgumentException("請指定有效的安裝目錄。");

            Directory.CreateDirectory(targetDir);

            // Gracefully shut down running app, its isolated WebAppProfile browser windows, and Python backend
            StopRunningAppCompletely(targetDir);

            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream payload = asm.GetManifestResourceStream("payload.zip"))
            {
                if (payload == null)
                    throw new InvalidOperationException("安裝封裝內部缺少應用程式壓縮資源 (payload.zip)。");

                using (ZipArchive archive = new ZipArchive(payload, ZipArchiveMode.Read))
                {
                    int total = Math.Max(1, archive.Entries.Count);
                    int idx = 0;
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        idx++;
                        string relPath = entry.FullName.Replace('/', '\\');
                        if (relPath.StartsWith(@"Java21VisualTutor\", StringComparison.OrdinalIgnoreCase))
                            relPath = relPath.Substring(@"Java21VisualTutor\".Length);
                        if (string.IsNullOrEmpty(relPath)) continue;

                        string destPath = Path.Combine(targetDir, relPath);
                        if (entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\") || string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(destPath);
                        }
                        else
                        {
                            string parentDir = Path.GetDirectoryName(destPath);
                            if (!string.IsNullOrEmpty(parentDir)) Directory.CreateDirectory(parentDir);
                            entry.ExtractToFile(destPath, true);
                        }

                        if (onProgress != null && (idx % 10 == 0 || idx == total))
                        {
                            int pct = Math.Min(90, (int)(idx * 90.0 / total));
                            onProgress(pct, "正在解壓縮：" + relPath);
                        }
                    }
                }
            }

            string exePath = Path.Combine(targetDir, "Java21VisualTutor.exe");
            string uninstallExe = Path.Combine(targetDir, "Uninstall.exe");

            if (createDesktopShortcut)
            {
                if (onProgress != null) onProgress(93, "正在建立桌面捷徑...");
                string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desk, "Java21 Visual Tutor.lnk"), exePath, targetDir, "Java SE 21 程式碼圖視化詳解與智慧學習導師");
            }

            if (createStartMenuShortcut)
            {
                if (onProgress != null) onProgress(96, "正在建立開始功能表捷徑...");
                string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Java21 Visual Tutor");
                Directory.CreateDirectory(startDir);
                CreateShortcut(Path.Combine(startDir, "Java21 Visual Tutor.lnk"), exePath, targetDir, "啟動 Java21 Visual Tutor");
                if (File.Exists(uninstallExe))
                {
                    CreateShortcut(Path.Combine(startDir, "解除安裝 Java21 Visual Tutor.lnk"), uninstallExe, targetDir, "解除安裝 Java21 Visual Tutor");
                }
            }

            if (registerUninstall)
            {
                if (onProgress != null) onProgress(98, "正在登錄 Windows 應用程式與功能清單...");
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(Program.UninstallRegKey))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "Java21 Visual Tutor");
                        key.SetValue("DisplayVersion", Program.AppVersion);
                        key.SetValue("Publisher", "Java21 Visual Tutor");
                        key.SetValue("InstallLocation", targetDir);
                        key.SetValue("DisplayIcon", exePath);
                        key.SetValue("UninstallString", "\"" + uninstallExe + "\"");
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        key.SetValue("EstimatedSize", 22000, RegistryValueKind.DWord);
                    }
                }
            }

            if (onProgress != null) onProgress(100, "安裝完成！");
        }

        private static void StopRunningAppCompletely(string targetDir)
        {
            // 1. Try graceful HTTP /api/shutdown if active URL file exists
            try
            {
                string urlFile = Path.Combine(Path.GetTempPath(), "Java21VisualTutor_active_url.txt");
                if (File.Exists(urlFile))
                {
                    string url = File.ReadAllText(urlFile).Trim();
                    if (!string.IsNullOrEmpty(url))
                    {
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url + "/api/shutdown");
                        req.Method = "POST";
                        req.ContentLength = 0;
                        req.Timeout = 1000;
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse()) { }
                    }
                }
            }
            catch { }

            // 2. Stop launcher processes
            foreach (Process p in Process.GetProcessesByName("Java21VisualTutor"))
            {
                try { p.Kill(); p.WaitForExit(2000); } catch { }
            }

            // 3. Stop isolated WebAppProfile browser windows and any bundled Python backend for this app
            try
            {
                string profileMarker = Path.Combine("Java21VisualTutor", "WebAppProfile");
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT ProcessId, Name, ExecutablePath, CommandLine FROM Win32_Process WHERE Name='python.exe' OR Name='pythonw.exe' OR Name='msedge.exe' OR Name='chrome.exe'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string name = ((obj["Name"] as string) ?? "").ToLowerInvariant();
                        string cmd = (obj["CommandLine"] as string) ?? "";
                        string exe = (obj["ExecutablePath"] as string) ?? "";
                        bool matchBrowser = (name == "msedge.exe" || name == "chrome.exe") &&
                            cmd.IndexOf(profileMarker, StringComparison.OrdinalIgnoreCase) >= 0;
                        bool matchPython = (name == "python.exe" || name == "pythonw.exe") &&
                            cmd.IndexOf("-m app.main", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            (exe.IndexOf("Java21VisualTutor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             exe.IndexOf(targetDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) >= 0);

                        if (matchBrowser || matchPython)
                        {
                            try
                            {
                                Process proc = Process.GetProcessById(Convert.ToInt32(obj["ProcessId"]));
                                if (!proc.HasExited) { proc.Kill(); proc.WaitForExit(1500); }
                                proc.Dispose();
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }
        }

        private static void CreateShortcut(string lnkPath, string targetExe, string workDir, string desc)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe + ",0" });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { desc });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly TextBox _txtPath;
        private readonly CheckBox _chkDesktop;
        private readonly CheckBox _chkStartMenu;
        private readonly CheckBox _chkLaunch;
        private readonly ProgressBar _progress;
        private readonly Label _lblStatus;
        private readonly Button _btnInstall;
        private readonly Button _btnBrowse;

        public SetupForm(string defaultDir)
        {
            Text = "Java21 Visual Tutor v" + Program.AppVersion + " — Windows 安裝精靈";
            Size = new Size(570, 420);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.FromArgb(226, 232, 240);
            Font = new Font("Microsoft JhengHei UI", 9.5f);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            }
            catch { }

            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = Color.FromArgb(11, 18, 34),
                Padding = new Padding(22, 16, 22, 12),
            };
            Label title = new Label
            {
                Text = "Java21 Visual Tutor Windows 安裝精靈",
                Font = new Font("Microsoft JhengHei UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                AutoSize = true,
                Location = new Point(22, 16),
            };
            Label sub = new Label
            {
                Text = "貼上 Java SE 21 程式碼立即獲得白話詳解、互動流程圖、Stack/Heap 記憶體動畫與 SQLite SM-2 智慧學習庫（內含免安裝 Python 環境）",
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(22, 48),
                Size = new Size(515, 36),
            };
            header.Controls.Add(title);
            header.Controls.Add(sub);

            Label lblDir = new Label
            {
                Text = "安裝目的地資料夾：",
                Location = new Point(24, 112),
                AutoSize = true,
            };
            _txtPath = new TextBox
            {
                Text = defaultDir,
                Location = new Point(24, 136),
                Size = new Size(424, 26),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
            };
            _btnBrowse = new Button
            {
                Text = "瀏覽...",
                Location = new Point(456, 135),
                Size = new Size(76, 27),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
            };
            _btnBrowse.Click += (s, e) =>
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _txtPath.Text;
                    if (fbd.ShowDialog() == DialogResult.OK) _txtPath.Text = fbd.SelectedPath;
                }
            };

            _chkDesktop = new CheckBox { Text = "建立桌面捷徑 (Java21 Visual Tutor)", Checked = true, Location = new Point(24, 178), AutoSize = true };
            _chkStartMenu = new CheckBox { Text = "建立開始功能表捷徑與 Windows 解除安裝登錄", Checked = true, Location = new Point(24, 206), AutoSize = true };
            _chkLaunch = new CheckBox { Text = "安裝完成後立即啟動 Java21 Visual Tutor", Checked = true, Location = new Point(24, 234), AutoSize = true };

            _progress = new ProgressBar { Location = new Point(24, 278), Size = new Size(508, 18), Minimum = 0, Maximum = 100 };
            _lblStatus = new Label
            {
                Text = "準備就緒，點擊「立即安裝」開始部署至本機。",
                Location = new Point(24, 302),
                Size = new Size(508, 22),
                ForeColor = Color.FromArgb(148, 163, 184),
            };

            _btnInstall = new Button
            {
                Text = "立即安裝",
                Location = new Point(324, 334),
                Size = new Size(116, 34),
                BackColor = Color.FromArgb(14, 165, 233),
                ForeColor = Color.FromArgb(4, 17, 29),
                Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
            };
            Button btnClose = new Button
            {
                Text = "取消",
                Location = new Point(448, 334),
                Size = new Size(84, 34),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
            };
            btnClose.Click += (s, e) => Close();
            _btnInstall.Click += OnInstallClick;

            Controls.AddRange(new Control[]
            {
                header, lblDir, _txtPath, _btnBrowse, _chkDesktop, _chkStartMenu,
                _chkLaunch, _progress, _lblStatus, _btnInstall, btnClose
            });
        }

        private async void OnInstallClick(object sender, EventArgs e)
        {
            _btnInstall.Enabled = false;
            _btnBrowse.Enabled = false;
            _txtPath.Enabled = false;
            string dir = _txtPath.Text.Trim();
            bool desk = _chkDesktop.Checked;
            bool start = _chkStartMenu.Checked;
            bool launch = _chkLaunch.Checked;

            try
            {
                await Task.Run(() =>
                {
                    InstallEngine.ExecuteInstall(dir, desk, start, start, (pct, msg) =>
                    {
                        BeginInvoke(new Action(() =>
                        {
                            _progress.Value = pct;
                            _lblStatus.Text = msg;
                        }));
                    });
                });

                MessageBox.Show(
                    "Java21 Visual Tutor 已成功安裝至：\n" + dir,
                    "安裝完成",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                if (launch)
                {
                    string exe = Path.Combine(dir, "Java21VisualTutor.exe");
                    if (File.Exists(exe))
                    {
                        Process.Start(new ProcessStartInfo { FileName = exe, WorkingDirectory = dir, UseShellExecute = true });
                    }
                }
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("安裝過程發生錯誤：\n" + ex.Message, "安裝失敗", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _btnInstall.Enabled = true;
                _btnBrowse.Enabled = true;
                _txtPath.Enabled = true;
            }
        }
    }
}
