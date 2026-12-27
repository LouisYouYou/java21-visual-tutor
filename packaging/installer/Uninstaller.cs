using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Java21 Visual Tutor Uninstaller")]
[assembly: AssemblyProduct("Java21 Visual Tutor")]
[assembly: AssemblyVersion("1.4.2.0")]

namespace Java21VisualTutorUninstaller
{
    internal static class Program
    {
        private const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Java21VisualTutor";

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool silent = false;
            bool deleteData = false;
            foreach (string a in args)
            {
                if (string.Equals(a, "/S", StringComparison.OrdinalIgnoreCase)) silent = true;
                if (string.Equals(a, "/DELETEDATA", StringComparison.OrdinalIgnoreCase)) deleteData = true;
            }

            string installDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');

            if (!silent)
            {
                using (Form dlg = new Form())
                {
                    dlg.Text = "解除安裝 Java21 Visual Tutor";
                    dlg.Size = new Size(470, 235);
                    dlg.StartPosition = FormStartPosition.CenterScreen;
                    dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                    dlg.MaximizeBox = false;
                    dlg.MinimizeBox = false;

                    Label lbl = new Label
                    {
                        Text = "您確定要從此電腦移除 Java21 Visual Tutor？\n安裝路徑：" + installDir,
                        Location = new Point(20, 20),
                        Size = new Size(415, 50),
                    };
                    CheckBox chk = new CheckBox
                    {
                        Text = "同時刪除個人 SQLite 智慧學習資料庫與程式碼筆記 (data 資料夾)",
                        Location = new Point(20, 82),
                        Size = new Size(420, 26),
                        Checked = false,
                    };
                    Button btnOk = new Button
                    {
                        Text = "確認解除安裝",
                        DialogResult = DialogResult.OK,
                        Location = new Point(228, 134),
                        Size = new Size(112, 34),
                    };
                    Button btnCancel = new Button
                    {
                        Text = "取消",
                        DialogResult = DialogResult.Cancel,
                        Location = new Point(350, 134),
                        Size = new Size(85, 34),
                    };
                    dlg.Controls.AddRange(new Control[] { lbl, chk, btnOk, btnCancel });
                    dlg.AcceptButton = btnOk;
                    dlg.CancelButton = btnCancel;

                    if (dlg.ShowDialog() != DialogResult.OK) return 0;
                    deleteData = chk.Checked;
                }
            }

            try
            {
                foreach (Process p in Process.GetProcessesByName("Java21VisualTutor"))
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }

                // Also terminate any isolated WebAppProfile window or bundled Python backend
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
                                exe.IndexOf("Java21VisualTutor", StringComparison.OrdinalIgnoreCase) >= 0;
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

                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Java21 Visual Tutor.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

                string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Java21 Visual Tutor");
                if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);

                Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, false);

                string cleanupCmd;
                if (deleteData)
                {
                    cleanupCmd = "/c ping 127.0.0.1 -n 2 >nul & rmdir /s /q \"" + installDir + "\"";
                }
                else
                {
                    cleanupCmd =
                        "/c ping 127.0.0.1 -n 2 >nul " +
                        "& rmdir /s /q \"" + Path.Combine(installDir, "app") + "\" " +
                        "& rmdir /s /q \"" + Path.Combine(installDir, "runtime") + "\" " +
                        "& del /f /q \"" + Path.Combine(installDir, "Java21VisualTutor.exe") + "\" " +
                        "& del /f /q \"" + Path.Combine(installDir, "Uninstall.exe") + "\"";
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = cleanupCmd,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden,
                });

                if (!silent)
                {
                    MessageBox.Show(
                        deleteData
                            ? "Java21 Visual Tutor 及所有個人學習資料已完全移除。"
                            : "Java21 Visual Tutor 程式已解除安裝（您的 data 學習資料庫與程式碼筆記已保留）。",
                        "解除安裝完成",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent)
                {
                    MessageBox.Show("解除安裝發生錯誤：" + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return 1;
            }
        }
    }
}
