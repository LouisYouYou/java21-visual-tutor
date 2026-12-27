using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Java21VisualTutorWpf.Config;

namespace Java21VisualTutorWpf.UI
{
    /// <summary>
    /// Native Windows System Tray (Notification Area) Resident Manager.
    /// Keeps Java21 Visual Tutor running in the bottom-right taskbar tray when minimized or closed,
    /// supports single/double-click restore, right-click menu (Studio / Dashboard / Exit),
    /// and clean icon disposal on exit.
    /// </summary>
    public sealed class SystemTrayManager : IDisposable
    {
        private NotifyIcon _notifyIcon;
        private ContextMenuStrip _menu;
        private bool _disposed;
        private bool _shownMinimizeTip;

        public event Action RestoreStudioRequested;
        public event Action RestoreDashboardRequested;
        public event Action ExitApplicationRequested;

        public bool IsInitialized { get { return _notifyIcon != null && !_disposed; } }
        public bool IsVisible { get { return _notifyIcon != null && !_disposed && _notifyIcon.Visible; } }
        public int ContextMenuItemCount { get { return _menu != null ? _menu.Items.Count : 0; } }

        public SystemTrayManager(bool enableTrayIcon = true)
        {
            if (!enableTrayIcon) return;

            _menu = new ContextMenuStrip();
            _menu.ShowImageMargin = false;
            _menu.Font = new Font("Microsoft JhengHei UI", 9.5f);

            var itemOpenStudio = new ToolStripMenuItem("✨ 開啟視覺化解析室（還原視窗）");
            itemOpenStudio.Font = new Font(_menu.Font, FontStyle.Bold);
            itemOpenStudio.Click += (s, e) =>
            {
                if (RestoreStudioRequested != null) RestoreStudioRequested();
            };

            var itemOpenDash = new ToolStripMenuItem("🧠 開啟智慧學習儀表板");
            itemOpenDash.Click += (s, e) =>
            {
                if (RestoreDashboardRequested != null) RestoreDashboardRequested();
            };

            var itemExit = new ToolStripMenuItem("❌ 完全結束程式");
            itemExit.Click += (s, e) =>
            {
                if (ExitApplicationRequested != null) ExitApplicationRequested();
            };

            _menu.Items.Add(itemOpenStudio);
            _menu.Items.Add(itemOpenDash);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(itemExit);

            _notifyIcon = new NotifyIcon
            {
                Icon = LoadTrayIcon(),
                Text = "Java21 Visual Tutor — 互動視覺化學習導師",
                ContextMenuStrip = _menu,
                Visible = true
            };

            _notifyIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (RestoreStudioRequested != null) RestoreStudioRequested();
                }
            };
            _notifyIcon.DoubleClick += (s, e) =>
            {
                if (RestoreStudioRequested != null) RestoreStudioRequested();
            };
        }

        public void ShowMinimizedToTrayBalloon(string reason)
        {
            if (_notifyIcon == null || _disposed) return;
            _notifyIcon.Visible = true;
            if (_shownMinimizeTip) return;
            _shownMinimizeTip = true;
            try
            {
                _notifyIcon.ShowBalloonTip(
                    2600,
                    "Java21 Visual Tutor 已常駐右下角系統匣",
                    reason + "點擊右下角圖示可立即喚回視窗，點擊右鍵可選擇「完全結束程式」。",
                    ToolTipIcon.Info);
            }
            catch { }
        }

        private static Icon LoadTrayIcon()
        {
            // 1. Prefer icon file alongside executable
            try
            {
                string[] candidates = new[]
                {
                    Path.Combine(AppConfig.BaseDirectory, "Assets", "Java21VisualTutor.ico"),
                    Path.Combine(AppConfig.BaseDirectory, "Java21VisualTutor.ico")
                };
                foreach (string p in candidates)
                {
                    if (File.Exists(p))
                    {
                        return new Icon(p);
                    }
                }
            }
            catch { }

            // 2. Fallback: extract Win32 icon directly compiled into Java21VisualTutorWpf.exe
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    Icon associated = Icon.ExtractAssociatedIcon(exePath);
                    if (associated != null) return associated;
                }
            }
            catch { }

            return SystemIcons.Application;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_notifyIcon != null)
            {
                try
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                }
                catch { }
                _notifyIcon = null;
            }
            if (_menu != null)
            {
                try { _menu.Dispose(); } catch { }
                _menu = null;
            }
        }
    }
}
