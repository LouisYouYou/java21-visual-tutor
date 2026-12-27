using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Java21VisualTutorWpf.Config;
using Java21VisualTutorWpf.Data;
using Java21VisualTutorWpf.Engine;
using Java21VisualTutorWpf.Models;
using Microsoft.Win32;

namespace Java21VisualTutorWpf.UI
{
    /// <summary>
    /// Refactored Human-Centered Native WPF Main Window for Java21 Visual Tutor (v2.1.0).
    /// Features:
    ///   - Unified single-row 52px dark WindowChrome App Bar (clean brand title, center navigation,
    ///     learner XP pill, '?' shortcuts guide, and crisp vector Minimize/Maximize/Close buttons)
    ///   - Discoverable interactive GridSplitter + 1-click Focus Mode (full-width diagram stage)
    ///   - Editor file open (.java), copy, live font zoom (A-/A+), clickable line-number gutter,
    ///     collapsible overview summary, slim status bar with live Line:Col, and global shortcuts
    ///   - Windows System Tray resident lifecycle on Minimize &amp; Close
    /// </summary>
    public sealed class MainWindow : Window
    {
        private readonly LearningDatabase _db;
        private readonly JdkInfo _jdkInfo;
        private readonly SystemTrayManager _trayManager;

        // Root frame & unified title bar controls
        private readonly Border _rootFrame;
        private readonly Border _titleBarBorder;
        private readonly Button _btnWinMin;
        private readonly Button _btnWinMax;
        private readonly Button _btnWinClose;
        private readonly Button _btnShortcuts;

        // Navigation & learner summary
        private readonly Button _navStudio;
        private readonly Button _navDashboard;
        private readonly Border _dueBadge;
        private readonly TextBlock _dueBadgeText;
        private readonly TextBlock _hdrLevel;
        private readonly TextBlock _hdrStreak;
        private readonly Border _hdrXpBar;
        private readonly TextBlock _hdrXpText;

        // Overlays (Toast + Inline Shortcuts Guide)
        private readonly Border _toastBox;
        private readonly TextBlock _toastText;
        private readonly DispatcherTimer _toastTimer;
        private readonly Border _shortcutsOverlay;

        // Main views & Studio columns for Focus Mode
        private readonly Grid _viewStudio;
        private readonly ColumnDefinition _leftColDef;
        private readonly ColumnDefinition _splitterColDef;
        private readonly Border _leftPanel;
        private readonly GridSplitter _splitter;
        private readonly DashboardView _viewDashboard;

        // Studio Left Pane (Editor)
        private readonly ComboBox _sampleSelect;
        private readonly TextBox _titleInput;
        private readonly Button _btnAnalyze;
        private readonly Button _btnRunJdk;
        private readonly Border _activeLineBanner;
        private readonly TextBlock _activeLineNum;
        private readonly TextBlock _activeLineCode;
        private readonly ScrollViewer _gutterScroll;
        private readonly StackPanel _gutterPanel;
        private readonly TextBox _codeInput;
        private readonly Border _jdkOutputBox;
        private readonly TextBlock _jdkOutputTitle;
        private readonly TextBox _jdkOutputPre;
        private readonly Button _btnFavCurrent;
        private readonly TextBox _noteInput;
        private readonly Button _btnSaveNote;

        // Studio Right Pane (Visualizations)
        private readonly TextBlock _bannerDiff;
        private readonly TextBlock _bannerCategory;
        private readonly TextBlock _bannerLines;
        private readonly WrapPanel _bannerConcepts;
        private readonly TextBlock _bannerOverview;
        private readonly Button _btnToggleOverview;
        private readonly Button _btnFocusMode;
        private readonly Button _tabExplainBtn;
        private readonly Button _tabFlowchartBtn;
        private readonly Button _tabMemoryBtn;
        private readonly Button _tabUmlBtn;
        private readonly Button _tabQuizBtn;
        private readonly ExplanationsView _explainView;
        private readonly FlowchartCanvasView _flowchartView;
        private readonly MemoryAnimatorView _memoryView;
        private readonly UmlDiagramView _umlView;
        private readonly QuizView _quizView;

        // Slim Bottom Status Bar
        private readonly TextBlock _statusCursor;
        private readonly TextBlock _statusMode;

        // State
        private AnalysisResult _currentAnalysis;
        private int? _currentSnippetId;
        private bool _currentFavorite;
        private string _focusConceptId;
        private int _activeLineNo;
        private bool _suppressSampleChange;
        private string _activeVisualTab = "explain";
        private readonly HashSet<string> _recentQuizQuestions = new HashSet<string>();
        private WindowState _lastActiveWindowState = WindowState.Normal;
        private bool _allowRealExit;
        private bool _isHiddenInTray;
        private bool _isFocusMode;
        private bool _isOverviewExpanded = true;
        private double _editorFontSize = 13.0;
        private GridLength _savedLeftColWidth = new GridLength(0.43, GridUnitType.Star);

        // Public testable properties & hooks
        public Button MinimizeButton { get { return _btnWinMin; } }
        public Button MaximizeButton { get { return _btnWinMax; } }
        public Button CloseButton { get { return _btnWinClose; } }
        public SystemTrayManager TrayManager { get { return _trayManager; } }
        public bool IsHiddenInTray { get { return _isHiddenInTray; } }
        public bool IsFocusMode { get { return _isFocusMode; } }
        public bool IsOverviewExpanded { get { return _isOverviewExpanded; } }
        public double EditorFontSize { get { return _editorFontSize; } }
        public bool IsShortcutsOverlayVisible { get { return _shortcutsOverlay.Visibility == Visibility.Visible; } }
        public ExplanationsView ExplanationsPanel { get { return _explainView; } }
        public string StatusCursorText { get { return _statusCursor.Text; } }
        public AnalysisResult CurrentAnalysis { get { return _currentAnalysis; } }
        public int SampleComboItemCount { get { return _sampleSelect.Items.Count; } }

        public List<string> GetSampleComboLabels()
        {
            var list = new List<string>();
            foreach (var obj in _sampleSelect.Items)
            {
                var item = obj as ComboBoxItem;
                if (item != null && item.Content != null) list.Add(item.Content.ToString());
            }
            return list;
        }

        public void SetEditorCodeAndAnalyze(string code, string customTitle = "")
        {
            _focusConceptId = null;
            _codeInput.Text = code ?? "";
            _titleInput.Text = customTitle ?? "";
            ClearActiveLineTracking();
            RenderGutter();
            UpdateCursorStatus();
            SwitchMainView("studio");
            RunAnalysis(null);
        }

        public MainWindow(LearningDatabase db = null, bool enableTrayIcon = true)
        {
            _db = db ?? new LearningDatabase();
            _jdkInfo = AppConfig.DetectLocalJdk();

            Title = AppConfig.AppName + " — Java 21 互動圖視化學習導師";

            // WorkArea-safe responsive sizing so top-right window controls are always 100% visible
            Rect work = SystemParameters.WorkArea;
            double safeW = work.Width > 400 ? Math.Min(1400, Math.Max(980, Math.Floor(work.Width * 0.92))) : 1280;
            double safeH = work.Height > 300 ? Math.Min(880, Math.Max(620, Math.Floor(work.Height * 0.90))) : 800;
            Width = safeW;
            Height = safeH;
            MinWidth = Math.Min(940, safeW);
            MinHeight = Math.Min(600, safeH);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            // Unified Single-Row Dark WindowChrome (52px tall integrated app bar!)
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            Background = Theme.Bg;
            FontFamily = Theme.SansFont;
            Foreground = Theme.Text;

            var chrome = new WindowChrome
            {
                CaptionHeight = 52,
                ResizeBorderThickness = new Thickness(6),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                UseAeroCaptionButtons = false
            };
            WindowChrome.SetWindowChrome(this, chrome);

            Theme.ApplyGlobalDarkResources(Resources);
            TryLoadWindowIcon();

            // System Tray Resident Manager
            _trayManager = new SystemTrayManager(enableTrayIcon);
            _trayManager.RestoreStudioRequested += () => Dispatcher.BeginInvoke(new Action(() => RestoreFromTray("studio")));
            _trayManager.RestoreDashboardRequested += () => Dispatcher.BeginInvoke(new Action(() => RestoreFromTray("dashboard")));
            _trayManager.ExitApplicationRequested += () => Dispatcher.BeginInvoke(new Action(ForceExitApplication));

            var overlayRoot = new Grid();
            _rootFrame = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.BorderHi,
                BorderThickness = new Thickness(1),
                Child = overlayRoot
            };
            Content = _rootFrame;

            var shell = new DockPanel { LastChildFill = true };
            overlayRoot.Children.Add(shell);

            // =========================================================================
            // 0. UNIFIED SINGLE-ROW 52px TOP APP BAR (Brand | Nav | XP & Help | ─ □ ✕)
            // =========================================================================
            var topBarGrid = new Grid { Height = 52 };
            topBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Brand Logo + Clean Title (NO "SE 21 · Pure C# WPF" clutter!)
            var brandPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(14, 0, 10, 0)
            };
            brandPanel.Children.Add(Theme.CreateBrandLogo(28));
            var brandTextStack = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            brandTextStack.Children.Add(new TextBlock
            {
                Text = "Java21 Visual Tutor",
                FontSize = 14.5,
                FontWeight = FontWeights.ExtraBold,
                Foreground = Theme.TextBright
            });
            brandTextStack.Children.Add(new TextBlock
            {
                Text = "Java 21 互動圖視化學習導師",
                FontSize = 10.8,
                Foreground = Theme.TextMuted
            });
            brandPanel.Children.Add(brandTextStack);
            Grid.SetColumn(brandPanel, 0);
            topBarGrid.Children.Add(brandPanel);

            // Center: Segmented Navigation Capsule (Studio | Dashboard)
            var navWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _navStudio = Theme.CreateButton("✨ 視覺化解析室", "tab_active", true);
            _navStudio.Padding = new Thickness(14, 6, 14, 6);
            _navStudio.FontSize = 12.6;
            _navStudio.Margin = new Thickness(0, 0, 4, 0);

            var dashBtnContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            dashBtnContent.Children.Add(new TextBlock { Text = "🧠 智慧學習儀表板", VerticalAlignment = VerticalAlignment.Center });
            _dueBadgeText = new TextBlock { Text = "0", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
            _dueBadge = new Border
            {
                Background = Theme.Rose,
                CornerRadius = new CornerRadius(99),
                Padding = new Thickness(5, 1, 5, 1),
                Margin = new Thickness(6, 0, 0, 0),
                Visibility = Visibility.Collapsed,
                Child = _dueBadgeText
            };
            dashBtnContent.Children.Add(_dueBadge);
            _navDashboard = Theme.CreateButton("", "tab", true);
            _navDashboard.Padding = new Thickness(14, 6, 14, 6);
            _navDashboard.FontSize = 12.6;
            _navDashboard.Content = dashBtnContent;

            WindowChrome.SetIsHitTestVisibleInChrome(_navStudio, true);
            WindowChrome.SetIsHitTestVisibleInChrome(_navDashboard, true);

            navWrap.Children.Add(_navStudio);
            navWrap.Children.Add(_navDashboard);
            var navCapsule = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(3),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = navWrap
            };
            WindowChrome.SetIsHitTestVisibleInChrome(navCapsule, true);
            Grid.SetColumn(navCapsule, 1);
            topBarGrid.Children.Add(navCapsule);

            // Right: Compact Learner XP Pill + '?' Shortcuts Button + Vector Caption Controls (─ □ ✕)
            var topRightPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            // Compact Learner Pill
            var learnerStack = new StackPanel { Width = 152, VerticalAlignment = VerticalAlignment.Center };
            var lRow = new DockPanel();
            _hdrLevel = new TextBlock { Text = "Lv.1", FontSize = 11.5, FontWeight = FontWeights.ExtraBold, Foreground = Theme.Amber };
            _hdrStreak = new TextBlock { Text = "🔥 0天", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Theme.Orange };
            DockPanel.SetDock(_hdrLevel, Dock.Left);
            DockPanel.SetDock(_hdrStreak, Dock.Right);
            lRow.Children.Add(_hdrLevel);
            lRow.Children.Add(_hdrStreak);
            lRow.Children.Add(new Grid());
            learnerStack.Children.Add(lRow);

            var xpTrack = new Grid { Height = 4, Margin = new Thickness(0, 2, 0, 2) };
            xpTrack.Children.Add(new Border { Background = Theme.Bg, CornerRadius = new CornerRadius(2) });
            _hdrXpBar = new Border { Background = Theme.XpFillBg, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            xpTrack.Children.Add(_hdrXpBar);
            learnerStack.Children.Add(xpTrack);

            _hdrXpText = new TextBlock { Text = "0 XP・熟練 0%", FontSize = 10.5, Foreground = Theme.TextMuted };
            learnerStack.Children.Add(_hdrXpText);

            var learnerPill = new Border
            {
                Background = Theme.PanelBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 3, 10, 3),
                Margin = new Thickness(0, 3, 8, 3),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "點擊開啟智慧學習儀表板與 SM-2 複習排程 (Ctrl+D)",
                Child = learnerStack
            };
            WindowChrome.SetIsHitTestVisibleInChrome(learnerPill, true);
            learnerPill.MouseEnter += (s, e) => { learnerPill.BorderBrush = Theme.Primary; };
            learnerPill.MouseLeave += (s, e) => { learnerPill.BorderBrush = Theme.Border; };
            learnerPill.MouseLeftButtonDown += (s, e) => SwitchMainView("dashboard");
            topRightPanel.Children.Add(learnerPill);

            // '?' Quick Shortcuts & Help Guide Button
            _btnShortcuts = Theme.CreateButton("?", "ghost", true);
            _btnShortcuts.Width = 30;
            _btnShortcuts.Height = 30;
            _btnShortcuts.Padding = new Thickness(0);
            _btnShortcuts.FontSize = 13;
            _btnShortcuts.FontWeight = FontWeights.Bold;
            _btnShortcuts.Margin = new Thickness(0, 0, 8, 0);
            _btnShortcuts.VerticalAlignment = VerticalAlignment.Center;
            _btnShortcuts.ToolTip = "快捷鍵與操作指引 (F1)";
            WindowChrome.SetIsHitTestVisibleInChrome(_btnShortcuts, true);
            topRightPanel.Children.Add(_btnShortcuts);

            // Hairline divider before Windows caption controls
            topRightPanel.Children.Add(new Border
            {
                Width = 1,
                Height = 22,
                Background = Theme.Border,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 2, 0)
            });

            // Prominent Pure WPF Vector Caption Controls (Minimize ─, Maximize □/❐, Close ✕)
            _btnWinMin = Theme.CreateCaptionButton("minimize", "縮小至右下角系統匣常駐", false, 52);
            _btnWinMax = Theme.CreateCaptionButton("maximize", "最大化 / 還原視窗", false, 52);
            _btnWinClose = Theme.CreateCaptionButton("close", "關閉視窗並常駐系統匣（系統匣右鍵可完全結束）", true, 52);

            WindowChrome.SetIsHitTestVisibleInChrome(_btnWinMin, true);
            WindowChrome.SetIsHitTestVisibleInChrome(_btnWinMax, true);
            WindowChrome.SetIsHitTestVisibleInChrome(_btnWinClose, true);

            topRightPanel.Children.Add(_btnWinMin);
            topRightPanel.Children.Add(_btnWinMax);
            topRightPanel.Children.Add(_btnWinClose);

            Grid.SetColumn(topRightPanel, 2);
            topBarGrid.Children.Add(topRightPanel);

            _titleBarBorder = new Border
            {
                Background = Theme.TitlebarBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = topBarGrid
            };
            DockPanel.SetDock(_titleBarBorder, Dock.Top);
            shell.Children.Add(_titleBarBorder);

            // =========================================================================
            // 1. SLIM 26px BOTTOM STATUS BAR (Cursor Line:Col | Shortcuts | Tray Status)
            // =========================================================================
            var statusDock = new DockPanel();
            _statusCursor = new TextBlock
            {
                Text = "第 1 行，第 1 欄 · 共 1 行 · 字級 13px",
                FontFamily = Theme.MonoFont,
                FontSize = 11,
                Foreground = Theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_statusCursor, Dock.Left);
            statusDock.Children.Add(_statusCursor);

            var statusRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            statusRight.Children.Add(new TextBlock
            {
                Text = "● ",
                FontSize = 10,
                Foreground = Theme.Green,
                VerticalAlignment = VerticalAlignment.Center
            });
            statusRight.Children.Add(new TextBlock
            {
                Text = "系統匣常駐就緒（縮小／關閉自動最小化至右下角）",
                FontSize = 11,
                Foreground = Theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            });
            DockPanel.SetDock(statusRight, Dock.Right);
            statusDock.Children.Add(statusRight);

            _statusMode = new TextBlock
            {
                Text = "Ctrl+Enter 解析  ·  F5 執行  ·  Ctrl+1~5 切換視圖  ·  Ctrl+B 專注模式  ·  F1 快捷鍵",
                FontSize = 11,
                Foreground = Theme.BrushHex("#64748B"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(12, 0, 12, 0)
            };
            statusDock.Children.Add(_statusMode);

            var statusBarBorder = new Border
            {
                Background = Theme.TitlebarBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(14, 4, 14, 4),
                Height = 26,
                Child = statusDock
            };
            DockPanel.SetDock(statusBarBorder, Dock.Bottom);
            shell.Children.Add(statusBarBorder);

            // =========================================================================
            // 2. MAIN CONTENT CONTAINER
            // =========================================================================
            var contentHost = new Grid();
            shell.Children.Add(contentHost);

            // ---- VIEW 1: STUDIO (2-Pane with Styled Discoverable GridSplitter + Focus Mode) ----
            _viewStudio = new Grid { Margin = new Thickness(10, 10, 10, 8) };
            _leftColDef = new ColumnDefinition { Width = _savedLeftColWidth, MinWidth = 360 };
            _splitterColDef = new ColumnDefinition { Width = new GridLength(10) };
            _viewStudio.ColumnDefinitions.Add(_leftColDef);
            _viewStudio.ColumnDefinitions.Add(_splitterColDef);
            _viewStudio.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.57, GridUnitType.Star), MinWidth = 440 });

            // LEFT PANE: Human-Centered Code Editor Panel
            var leftDock = new DockPanel { LastChildFill = true };

            // Left Header Row 1: Title + JDK Status Pill + Quick Editor Utilities (Open / Copy / A- / A+)
            var leftHeadDock = new DockPanel();
            var leftTitleWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            leftTitleWrap.Children.Add(new TextBlock
            {
                Text = "Java 程式碼編輯區",
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextBright,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });
            var jdkChip = _jdkInfo.Available
                ? Theme.CreateChip("● JDK 就緒" + (!string.IsNullOrEmpty(_jdkInfo.VersionHint) ? " · " + _jdkInfo.VersionHint : ""), Theme.BrushHex("#34D399", 36), Theme.Green, Theme.BrushHex("#34D399", 80), 10.8)
                : Theme.CreateChip("● 離線解析模式", Theme.BrushHex("#38BDF8", 36), Theme.Primary, Theme.BrushHex("#38BDF8", 80), 10.8);
            leftTitleWrap.Children.Add(jdkChip);

            var editorUtils = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var btnOpenJava = Theme.CreateButton("📂 開檔", "ghost", true);
            btnOpenJava.Padding = new Thickness(7, 3, 7, 3);
            btnOpenJava.ToolTip = "開啟本機 .java 檔案 (Ctrl+O)";
            btnOpenJava.Margin = new Thickness(0, 0, 4, 0);

            var btnCopyCode = Theme.CreateButton("📋 複製", "ghost", true);
            btnCopyCode.Padding = new Thickness(7, 3, 7, 3);
            btnCopyCode.ToolTip = "複製全部程式碼至剪貼簿";
            btnCopyCode.Margin = new Thickness(0, 0, 4, 0);

            var btnFontDown = Theme.CreateButton("A-", "ghost", true);
            btnFontDown.Padding = new Thickness(6, 3, 6, 3);
            btnFontDown.ToolTip = "縮小編輯器字體";
            btnFontDown.Margin = new Thickness(0, 0, 3, 0);

            var btnFontUp = Theme.CreateButton("A+", "ghost", true);
            btnFontUp.Padding = new Thickness(6, 3, 6, 3);
            btnFontUp.ToolTip = "放大編輯器字體";

            editorUtils.Children.Add(btnOpenJava);
            editorUtils.Children.Add(btnCopyCode);
            editorUtils.Children.Add(btnFontDown);
            editorUtils.Children.Add(btnFontUp);
            DockPanel.SetDock(editorUtils, Dock.Right);
            leftHeadDock.Children.Add(editorUtils);
            leftHeadDock.Children.Add(leftTitleWrap);

            var leftHeadBorder = new Border
            {
                Background = Theme.PanelHeadBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 8, 10, 8),
                Child = leftHeadDock
            };
            DockPanel.SetDock(leftHeadBorder, Dock.Top);
            leftDock.Children.Add(leftHeadBorder);

            // Left Header Row 2: Generously Wide Sample Picker + Custom Title Input
            var sampleRowGrid = new Grid();
            sampleRowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            sampleRowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            sampleRowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.85, GridUnitType.Star) });

            _sampleSelect = new ComboBox
            {
                Height = 32,
                FontFamily = Theme.SansFont,
                FontSize = 12.2,
                VerticalContentAlignment = VerticalAlignment.Center,
                ToolTip = "選擇內建精選 Java 21 教學範例"
            };
            Theme.ApplyDarkComboBoxTemplate(_sampleSelect);
            PopulateSamplesCombo();

            _titleInput = Theme.CreateTextInput("筆記標題（留空自動偵測類別名）", true);
            _titleInput.MinHeight = 32;
            _titleInput.Padding = new Thickness(9, 4, 9, 4);
            _titleInput.VerticalAlignment = VerticalAlignment.Center;
            _titleInput.ToolTip = "自訂學習筆記標題（留空會自動偵測 Java 類別名稱）";

            Grid.SetColumn(_sampleSelect, 0); sampleRowGrid.Children.Add(_sampleSelect);
            Grid.SetColumn(_titleInput, 2); sampleRowGrid.Children.Add(_titleInput);

            // Left Header Row 3: Clear Primary Action Toolbar
            var actionGrid = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _btnAnalyze = Theme.CreateButton("⚡ 立即解析 (Ctrl+Enter)", "primary", false);
            _btnAnalyze.Padding = new Thickness(12, 7, 12, 7);
            _btnAnalyze.ToolTip = "立即產生逐行詳解、流程圖、Stack/Heap 動畫、UML 2.5 與隨堂測驗 (Ctrl+Enter)";

            _btnRunJdk = Theme.CreateButton("▶ 本機執行 (F5)", "success", false);
            _btnRunJdk.Padding = new Thickness(12, 7, 12, 7);
            _btnRunJdk.ToolTip = "使用本機 JDK 實際編譯並執行程式碼 (F5)";

            var btnClear = Theme.CreateButton("清空", "ghost", false);
            btnClear.Padding = new Thickness(11, 7, 11, 7);
            btnClear.ToolTip = "清空編輯區重新撰寫";

            Grid.SetColumn(_btnAnalyze, 0); actionGrid.Children.Add(_btnAnalyze);
            Grid.SetColumn(_btnRunJdk, 2); actionGrid.Children.Add(_btnRunJdk);
            Grid.SetColumn(btnClear, 4); actionGrid.Children.Add(btnClear);

            var leftToolbarStack = new StackPanel();
            leftToolbarStack.Children.Add(sampleRowGrid);
            leftToolbarStack.Children.Add(actionGrid);

            var actionBorder = new Border
            {
                Background = Theme.BrushHex("#10192B"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 8, 12, 9),
                Child = leftToolbarStack
            };
            DockPanel.SetDock(actionBorder, Dock.Top);
            leftDock.Children.Add(actionBorder);

            // Active Line Sync Banner (with dismiss button)
            var albDock = new DockPanel();
            var albTag = Theme.CreateChip("追蹤中", Theme.PrimaryStrong, Brushes.White, null, 10.2);
            albTag.Margin = new Thickness(0, 0, 8, 0);
            _activeLineNum = new TextBlock { Text = "第 1 行", FontWeight = FontWeights.Bold, Foreground = Theme.TextBright, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            var btnClearTrack = Theme.CreateButton("✕", "ghost", true);
            btnClearTrack.Padding = new Thickness(6, 1, 6, 1);
            btnClearTrack.FontSize = 11;
            btnClearTrack.ToolTip = "取消行號追蹤高亮";
            btnClearTrack.Click += (s, e) => ClearActiveLineTracking();
            _activeLineCode = new TextBlock { Text = "", FontFamily = Theme.MonoFont, FontSize = 11.8, Foreground = Theme.SkyPale, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            DockPanel.SetDock(albTag, Dock.Left);
            DockPanel.SetDock(_activeLineNum, Dock.Left);
            DockPanel.SetDock(btnClearTrack, Dock.Right);
            albDock.Children.Add(albTag);
            albDock.Children.Add(_activeLineNum);
            albDock.Children.Add(btnClearTrack);
            albDock.Children.Add(_activeLineCode);

            _activeLineBanner = new Border
            {
                Background = Theme.BrushHex("#38BDF8", 30),
                BorderBrush = Theme.BrushHex("#38BDF8", 95),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 5, 10, 5),
                Visibility = Visibility.Collapsed,
                Child = albDock
            };
            DockPanel.SetDock(_activeLineBanner, Dock.Top);
            leftDock.Children.Add(_activeLineBanner);

            // Bottom Snippet Favorite + Personal Note Bar
            var noteGrid = new Grid();
            noteGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            noteGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            noteGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _btnFavCurrent = Theme.CreateButton("☆ 收藏", "ghost", true);
            _btnFavCurrent.IsEnabled = false;
            _btnFavCurrent.Margin = new Thickness(0, 0, 7, 0);
            _btnFavCurrent.ToolTip = "將此程式碼加入個人收藏清單";

            _noteInput = Theme.CreateTextInput("寫下你的學習心得或易錯筆記（自動存至本機知識庫）...", true);
            _noteInput.IsEnabled = false;
            _noteInput.ToolTip = "個人學習筆記（儲存至本機 SQLite 知識庫）";
            _noteInput.Margin = new Thickness(0, 0, 7, 0);

            _btnSaveNote = Theme.CreateButton("💾 存筆記", "secondary", true);
            _btnSaveNote.IsEnabled = false;

            Grid.SetColumn(_btnFavCurrent, 0); noteGrid.Children.Add(_btnFavCurrent);
            Grid.SetColumn(_noteInput, 1); noteGrid.Children.Add(_noteInput);
            Grid.SetColumn(_btnSaveNote, 2); noteGrid.Children.Add(_btnSaveNote);

            var noteBorder = new Border
            {
                Background = Theme.PanelHeadBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(12, 8, 12, 8),
                Child = noteGrid
            };
            DockPanel.SetDock(noteBorder, Dock.Bottom);
            leftDock.Children.Add(noteBorder);

            // Collapsible JDK Real Run Output Box
            var jdkOutStack = new DockPanel();
            var jdkHead = new DockPanel();
            _jdkOutputTitle = new TextBlock { Text = "本機 JDK 執行結果", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Theme.Green, VerticalAlignment = VerticalAlignment.Center };
            var btnCloseJdk = Theme.CreateButton("✕", "ghost", true);
            btnCloseJdk.Padding = new Thickness(6, 1, 6, 1);
            btnCloseJdk.Click += (s, e) => { _jdkOutputBox.Visibility = Visibility.Collapsed; };
            DockPanel.SetDock(btnCloseJdk, Dock.Right);
            jdkHead.Children.Add(btnCloseJdk);
            jdkHead.Children.Add(_jdkOutputTitle);

            var jdkHeadBd = new Border
            {
                BorderBrush = Theme.BrushHex("#1E293B"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 4, 10, 4),
                Child = jdkHead
            };
            DockPanel.SetDock(jdkHeadBd, Dock.Top);
            jdkOutStack.Children.Add(jdkHeadBd);

            _jdkOutputPre = new TextBox
            {
                IsReadOnly = true,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Theme.TextSub,
                FontFamily = Theme.MonoFont,
                FontSize = 12,
                Padding = new Thickness(12, 7, 12, 7),
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 132
            };
            jdkOutStack.Children.Add(_jdkOutputPre);

            _jdkOutputBox = new Border
            {
                Background = Theme.BrushHex("#070B14"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Visibility = Visibility.Collapsed,
                Child = jdkOutStack
            };
            DockPanel.SetDock(_jdkOutputBox, Dock.Bottom);
            leftDock.Children.Add(_jdkOutputBox);

            // Code Editor + Interactive Clickable Line Number Gutter
            var editorGrid = new Grid { Background = Theme.EditorBg };
            editorGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            editorGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _gutterPanel = new StackPanel { Margin = new Thickness(0, 10, 6, 10) };
            _gutterScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Background = Theme.GutterBg,
                Content = _gutterPanel
            };
            var gutterBorder = new Border
            {
                Background = Theme.GutterBg,
                BorderBrush = Theme.BrushHex("#1E293B"),
                BorderThickness = new Thickness(0, 0, 1, 0),
                Child = _gutterScroll
            };
            Grid.SetColumn(gutterBorder, 0);
            editorGrid.Children.Add(gutterBorder);

            _codeInput = new TextBox
            {
                AcceptsReturn = true,
                AcceptsTab = true,
                Background = Brushes.Transparent,
                Foreground = Theme.Text,
                CaretBrush = Theme.Primary,
                SelectionBrush = Theme.PrimaryStrong,
                BorderThickness = new Thickness(0),
                FontFamily = Theme.MonoFont,
                FontSize = _editorFontSize,
                Padding = new Thickness(12, 10, 12, 10),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.NoWrap
            };
            ApplyEditorTypography();
            Grid.SetColumn(_codeInput, 1);
            editorGrid.Children.Add(_codeInput);
            leftDock.Children.Add(editorGrid);

            _leftPanel = new Border
            {
                Background = Theme.PanelBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                ClipToBounds = true,
                Child = leftDock
            };
            Grid.SetColumn(_leftPanel, 0);
            _viewStudio.Children.Add(_leftPanel);

            // Styled Discoverable Vertical GridSplitter
            _splitter = Theme.CreateStyledSplitter();
            Grid.SetColumn(_splitter, 1);
            _viewStudio.Children.Add(_splitter);

            // RIGHT PANE: Spacious Visual Learning Canvas
            var rightDock = new DockPanel { LastChildFill = true };

            // Collapsible Overview Banner
            var bannerSt = new StackPanel();
            var bannerHeadDock = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };

            _btnToggleOverview = Theme.CreateButton("收合摘要 ▴", "ghost", true);
            _btnToggleOverview.Padding = new Thickness(8, 2, 8, 2);
            _btnToggleOverview.FontSize = 11;
            _btnToggleOverview.VerticalAlignment = VerticalAlignment.Top;
            _btnToggleOverview.ToolTip = "收合或展開上方摘要，釋放更多圖表檢視空間";
            DockPanel.SetDock(_btnToggleOverview, Dock.Right);
            bannerHeadDock.Children.Add(_btnToggleOverview);

            var bannerTop = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var diffChip = Theme.CreateChip("準備就緒", Theme.BrushHex("#FBBF24", 44), Theme.Amber, Theme.BrushHex("#FBBF24", 90), 11);
            diffChip.Margin = new Thickness(0, 0, 6, 3);
            _bannerDiff = (TextBlock)diffChip.Child;
            bannerTop.Children.Add(diffChip);

            var catChip = Theme.CreateChip("📁 未分類", Theme.BrushHex("#34D399", 36), Theme.Green, Theme.BrushHex("#34D399", 85), 11);
            catChip.Margin = new Thickness(0, 0, 8, 3);
            _bannerCategory = (TextBlock)catChip.Child;
            bannerTop.Children.Add(catChip);

            _bannerLines = new TextBlock { Text = "0 行程式碼", FontSize = 11.4, Foreground = Theme.TextMuted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 3) };
            bannerTop.Children.Add(_bannerLines);

            _bannerConcepts = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            bannerTop.Children.Add(_bannerConcepts);
            bannerHeadDock.Children.Add(bannerTop);
            bannerSt.Children.Add(bannerHeadDock);

            _bannerOverview = new TextBlock
            {
                Text = "請在左側選擇精選範例，或貼上您的 Java 程式碼，按下「⚡ 立即解析」開始互動視覺學習！",
                FontSize = 12.4,
                Foreground = Theme.TextSub,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18.5
            };
            bannerSt.Children.Add(_bannerOverview);

            var bannerBd = new Border
            {
                Background = Theme.BannerBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(14, 9, 12, 9),
                Child = bannerSt
            };
            DockPanel.SetDock(bannerBd, Dock.Top);
            rightDock.Children.Add(bannerBd);

            // Single-Row Visual Tabs Bar + Focus Mode Toggle Button
            var vtabsDock = new DockPanel();
            _btnFocusMode = Theme.CreateButton("⛶ 專注模式", "ghost", true);
            _btnFocusMode.Padding = new Thickness(9, 5, 9, 5);
            _btnFocusMode.FontSize = 11.5;
            _btnFocusMode.ToolTip = "隱藏／還原左側編輯區，讓 UML、流程圖與動畫以全寬視窗呈現 (Ctrl+B)";
            DockPanel.SetDock(_btnFocusMode, Dock.Right);
            vtabsDock.Children.Add(_btnFocusMode);

            var vtabsWrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            _tabExplainBtn = Theme.CreateButton("📖 深度詳解", "tab_active", true);
            _tabFlowchartBtn = Theme.CreateButton("🔀 流程圖", "tab", true);
            _tabMemoryBtn = Theme.CreateButton("🧠 記憶體動畫", "tab", true);
            _tabUmlBtn = Theme.CreateButton("🏛️ UML 2.5", "tab", true);
            _tabQuizBtn = Theme.CreateButton("🎯 隨堂測驗 (0)", "tab", true);
            _tabExplainBtn.ToolTip = "分段架構與逐行白話詳解 (Ctrl+1)";
            _tabFlowchartBtn.ToolTip = "互動執行流程圖 (Ctrl+2)";
            _tabMemoryBtn.ToolTip = "Stack / Heap 步進動畫 (Ctrl+3)";
            _tabUmlBtn.ToolTip = "UML 2.5 類別／使用案例／循序／活動圖 (Ctrl+4)";
            _tabQuizBtn.ToolTip = "觀念鎖定隨堂測驗 (Ctrl+5)";
            foreach (var tb in new[] { _tabExplainBtn, _tabFlowchartBtn, _tabMemoryBtn, _tabUmlBtn, _tabQuizBtn })
            {
                tb.Padding = new Thickness(10, 5, 10, 5);
                tb.Margin = new Thickness(0, 0, 5, 2);
                vtabsWrap.Children.Add(tb);
            }
            vtabsDock.Children.Add(vtabsWrap);

            var vtabsBd = new Border
            {
                Background = Theme.PanelHeadBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 7, 10, 5),
                Child = vtabsDock
            };
            DockPanel.SetDock(vtabsBd, Dock.Top);
            rightDock.Children.Add(vtabsBd);

            // Visual Tab Body Host
            var tabBodyHost = new Grid { Margin = new Thickness(12, 10, 12, 8) };
            _explainView = new ExplanationsView();
            _flowchartView = new FlowchartCanvasView { Visibility = Visibility.Collapsed };
            _memoryView = new MemoryAnimatorView { Visibility = Visibility.Collapsed };
            _umlView = new UmlDiagramView { Visibility = Visibility.Collapsed };
            _quizView = new QuizView { Visibility = Visibility.Collapsed };

            tabBodyHost.Children.Add(_explainView);
            tabBodyHost.Children.Add(_flowchartView);
            tabBodyHost.Children.Add(_memoryView);
            tabBodyHost.Children.Add(_umlView);
            tabBodyHost.Children.Add(_quizView);
            rightDock.Children.Add(tabBodyHost);

            var rightPanel = new Border
            {
                Background = Theme.PanelBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                ClipToBounds = true,
                Child = rightDock
            };
            Grid.SetColumn(rightPanel, 2);
            _viewStudio.Children.Add(rightPanel);

            contentHost.Children.Add(_viewStudio);

            // ---- VIEW 2: DASHBOARD ----
            _viewDashboard = new DashboardView { Visibility = Visibility.Collapsed };
            contentHost.Children.Add(_viewDashboard);

            // =========================================================================
            // 3. OVERLAYS: INLINE SHORTCUTS GUIDE + TOAST NOTIFICATION
            // =========================================================================
            _shortcutsOverlay = BuildShortcutsOverlay();
            overlayRoot.Children.Add(_shortcutsOverlay);

            _toastText = new TextBlock { Text = "", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.TextBright };
            _toastBox = new Border
            {
                Background = Theme.TopbarBg,
                BorderBrush = Theme.Primary,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 8, 14, 8),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 18, 36),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false,
                Child = _toastText
            };
            overlayRoot.Children.Add(_toastBox);

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.8) };
            _toastTimer.Tick += (s, e) => { _toastTimer.Stop(); _toastBox.Visibility = Visibility.Collapsed; };

            // =========================================================================
            // 4. WIRE WINDOW CHROME, GLOBAL SHORTCUTS & TRAY LIFECYCLE
            // =========================================================================
            _btnWinMin.Click += (s, e) => HideToSystemTray("已縮小至右下角系統匣。");
            _btnWinMax.Click += (s, e) => ToggleMaximizeRestore();
            _btnWinClose.Click += (s, e) => HideToSystemTray("視窗已關閉並持續常駐於右下角系統匣。");
            _btnShortcuts.Click += (s, e) => ToggleShortcutsOverlay();

            PreviewKeyDown += OnGlobalPreviewKeyDown;
            StateChanged += OnWindowStateChanged;
            Closing += OnWindowClosing;
            Closed += (s, e) =>
            {
                _memoryView.StopAutoPlay();
                _trayManager.Dispose();
            };

            // =========================================================================
            // 5. WIRE STUDIO & DASHBOARD EVENTS
            // =========================================================================
            _navStudio.Click += (s, e) => SwitchMainView("studio");
            _navDashboard.Click += (s, e) => SwitchMainView("dashboard");
            _viewDashboard.BackToStudioRequested += () => SwitchMainView("studio");

            _tabExplainBtn.Click += (s, e) => SwitchVisualTab("explain");
            _tabFlowchartBtn.Click += (s, e) => SwitchVisualTab("flowchart");
            _tabMemoryBtn.Click += (s, e) => SwitchVisualTab("memory");
            _tabUmlBtn.Click += (s, e) => SwitchVisualTab("uml");
            _tabQuizBtn.Click += (s, e) => SwitchVisualTab("quiz");

            _btnToggleOverview.Click += (s, e) => ToggleOverviewBanner();
            _btnFocusMode.Click += (s, e) => ToggleFocusMode();

            btnOpenJava.Click += (s, e) => OpenJavaFileDialog();
            btnCopyCode.Click += (s, e) =>
            {
                try
                {
                    Clipboard.SetText(_codeInput.Text ?? "");
                    ShowToast("📋 已複製全部程式碼至剪貼簿");
                }
                catch { ShowToast("無法寫入剪貼簿，請再試一次"); }
            };
            btnFontDown.Click += (s, e) => AdjustEditorFontSize(-1.0);
            btnFontUp.Click += (s, e) => AdjustEditorFontSize(1.0);

            _sampleSelect.SelectionChanged += (s, e) =>
            {
                if (_suppressSampleChange) return;
                var item = _sampleSelect.SelectedItem as ComboBoxItem;
                string tag = item != null ? item.Tag as string : null;
                if (string.IsNullOrEmpty(tag)) return;
                if (tag.StartsWith("snippet:"))
                {
                    int sid;
                    if (int.TryParse(tag.Substring("snippet:".Length), out sid))
                    {
                        OpenSavedSnippet(sid);
                    }
                }
                else if (tag.StartsWith("sample:"))
                {
                    LoadSampleById(tag.Substring("sample:".Length), true);
                }
                else
                {
                    LoadSampleById(tag, true);
                }
            };

            _codeInput.TextChanged += (s, e) =>
            {
                _focusConceptId = null;
                RenderGutter();
                UpdateCursorStatus();
            };
            _codeInput.SelectionChanged += (s, e) => UpdateCursorStatus();
            _codeInput.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((s, e) =>
            {
                _gutterScroll.ScrollToVerticalOffset(e.VerticalOffset);
            }));

            _btnAnalyze.Click += (s, e) => RunAnalysis();
            _btnRunJdk.Click += (s, e) => RunLocalJdkAsync();
            btnClear.Click += (s, e) =>
            {
                _focusConceptId = null;
                _codeInput.Text = "";
                _titleInput.Text = "";
                _suppressSampleChange = true;
                _sampleSelect.SelectedIndex = 0;
                _suppressSampleChange = false;
                ClearActiveLineTracking();
                RenderGutter();
                UpdateCursorStatus();
            };

            _btnFavCurrent.Click += (s, e) =>
            {
                if (!_currentSnippetId.HasValue) return;
                var updated = _db.ToggleFavorite(_currentSnippetId.Value);
                if (updated != null)
                {
                    _currentFavorite = updated.IsFavorite;
                    UpdateFavButtonUi();
                    ShowToast(_currentFavorite ? "★ 已加入收藏清單" : "已取消收藏");
                    RefreshHeader();
                }
            };
            _btnSaveNote.Click += (s, e) =>
            {
                if (!_currentSnippetId.HasValue) return;
                _db.UpdateNote(_currentSnippetId.Value, (_noteInput.Text ?? "").Trim());
                ShowToast("💾 學習筆記已儲存至本機知識庫");
            };

            _explainView.LineSelected += HighlightSourceLine;
            _flowchartView.LineSelected += HighlightSourceLine;
            _memoryView.LineSelected += HighlightSourceLine;
            _umlView.LineSelected += HighlightSourceLine;
            _umlView.ToastRequested += ShowToast;

            _quizView.AnswerSubmitted += (q, chosenIdx) =>
            {
                var res = _db.RecordQuizAnswer(_currentSnippetId, q.ConceptId, q.Question, chosenIdx, q.AnswerIndex, q.QuestionId);
                RefreshHeader();
                return res;
            };
            _quizView.RegenerateQuizRequested += RegenerateSmartQuiz;

            _viewDashboard.ConceptPracticeRequested += LoadConceptPractice;
            _viewDashboard.OpenSnippetRequested += OpenSavedSnippet;
            _viewDashboard.ToggleFavoriteSnippetRequested += sid =>
            {
                _db.ToggleFavorite(sid);
                PopulateSamplesCombo(_currentSnippetId, null);
                RefreshDashboard();
            };
            _viewDashboard.DeleteSnippetRequested += sid =>
            {
                _db.DeleteSnippet(sid);
                if (_currentSnippetId.HasValue && _currentSnippetId.Value == sid) _currentSnippetId = null;
                PopulateSamplesCombo(_currentSnippetId, null);
                ShowToast("已刪除程式碼紀錄並同步更新範例庫");
                RefreshDashboard();
            };
            _viewDashboard.SnippetFilterChanged += (q, favOnly, cat) =>
            {
                _viewDashboard.RenderSnippets(_db.ListSnippets(q, favOnly, 80, cat));
            };
            _viewDashboard.ExportMarkdownRequested += () => _db.ExportLearningReportMd();
            _viewDashboard.ToastRequested += ShowToast;

            // Bootstrap flagship sample
            RefreshHeader();
            var defaultSample = Java21Samples.CuratedSamples.FirstOrDefault(x => x.Id == "sample_java21_record_switch") ?? Java21Samples.CuratedSamples[0];
            if (defaultSample != null)
            {
                LoadSampleById(defaultSample.Id, true);
            }
            UpdateCursorStatus();
        }

        // ---------------- Inline Shortcuts & Quick-Start Overlay ----------------

        private Border BuildShortcutsOverlay()
        {
            var cardStack = new StackPanel();

            var hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            var btnClose = Theme.CreateButton("✕", "ghost", true);
            btnClose.Padding = new Thickness(8, 3, 8, 3);
            btnClose.Click += (s, e) => { _shortcutsOverlay.Visibility = Visibility.Collapsed; };
            DockPanel.SetDock(btnClose, Dock.Right);
            hdr.Children.Add(btnClose);
            hdr.Children.Add(new TextBlock
            {
                Text = "⌨️ 快捷鍵與操作指引",
                FontSize = 16,
                FontWeight = FontWeights.ExtraBold,
                Foreground = Theme.TextBright,
                VerticalAlignment = VerticalAlignment.Center
            });
            cardStack.Children.Add(hdr);

            string[,] rows = new string[,]
            {
                { "Ctrl + Enter", "立即進行圖視化解析（詳解、流程圖、記憶體、UML、測驗）" },
                { "F5", "呼叫本機 JDK 實際編譯並執行目前程式碼" },
                { "Ctrl + 1 ~ 5", "快速切換 5 大視覺學習分頁（詳解／流程圖／記憶體／UML／測驗）" },
                { "Ctrl + B", "開啟／關閉「專注模式」（隱藏編輯區，全寬檢視大張 UML 與流程圖）" },
                { "Ctrl + D", "快速切換「視覺化解析室」與「智慧學習儀表板」" },
                { "Ctrl + O", "直接開啟本機 .java 程式碼檔案" },
                { "點擊行號 / 卡片", "雙向同步定位編輯區程式碼與逐行深度詳解" },
                { "縮小 / 關閉視窗", "自動最小化至 Windows 右下角系統匣常駐（右鍵可完全結束程式）" }
            };

            for (int i = 0; i < rows.GetLength(0); i++)
            {
                var rowDock = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
                var keyChip = new Border
                {
                    Background = Theme.TopbarBg,
                    BorderBrush = Theme.BorderHi,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(9, 3, 9, 3),
                    MinWidth = 118,
                    Margin = new Thickness(0, 0, 12, 0),
                    Child = new TextBlock
                    {
                        Text = rows[i, 0],
                        FontFamily = Theme.MonoFont,
                        FontSize = 11.8,
                        FontWeight = FontWeights.Bold,
                        Foreground = Theme.SkyLight,
                        TextAlignment = TextAlignment.Center
                    }
                };
                DockPanel.SetDock(keyChip, Dock.Left);
                rowDock.Children.Add(keyChip);
                rowDock.Children.Add(new TextBlock
                {
                    Text = rows[i, 1],
                    FontSize = 12.5,
                    Foreground = Theme.TextSub,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                });
                cardStack.Children.Add(rowDock);
            }

            var okBtn = Theme.CreateButton("知道了 (Esc)", "primary", false);
            okBtn.HorizontalAlignment = HorizontalAlignment.Right;
            okBtn.Margin = new Thickness(0, 12, 0, 0);
            okBtn.Click += (s, e) => { _shortcutsOverlay.Visibility = Visibility.Collapsed; };
            cardStack.Children.Add(okBtn);

            var dialogCard = new Border
            {
                Width = 630,
                Background = Theme.PanelBg,
                BorderBrush = Theme.Primary,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20, 18, 20, 18),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = cardStack
            };

            var backdrop = new Border
            {
                Background = Theme.BrushHex("#040812", 185),
                Visibility = Visibility.Collapsed,
                Child = dialogCard
            };
            backdrop.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == backdrop) backdrop.Visibility = Visibility.Collapsed;
            };
            return backdrop;
        }

        // ---------------- Global Keyboard Shortcuts & UX Controls ----------------

        private void OnGlobalPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && IsShortcutsOverlayVisible)
            {
                _shortcutsOverlay.Visibility = Visibility.Collapsed;
                e.Handled = true;
                return;
            }
            if (e.Key == Key.F1)
            {
                ToggleShortcutsOverlay();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.F5)
            {
                SwitchMainView("studio");
                RunLocalJdkAsync();
                e.Handled = true;
                return;
            }

            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (e.Key == Key.Enter)
                {
                    SwitchMainView("studio");
                    RunAnalysis();
                    e.Handled = true;
                }
                else if (e.Key == Key.B)
                {
                    SwitchMainView("studio");
                    ToggleFocusMode();
                    e.Handled = true;
                }
                else if (e.Key == Key.D)
                {
                    SwitchMainView(_viewStudio.Visibility == Visibility.Visible ? "dashboard" : "studio");
                    e.Handled = true;
                }
                else if (e.Key == Key.O)
                {
                    OpenJavaFileDialog();
                    e.Handled = true;
                }
                else if (e.Key == Key.D1) { SwitchMainView("studio"); SwitchVisualTab("explain"); e.Handled = true; }
                else if (e.Key == Key.D2) { SwitchMainView("studio"); SwitchVisualTab("flowchart"); e.Handled = true; }
                else if (e.Key == Key.D3) { SwitchMainView("studio"); SwitchVisualTab("memory"); e.Handled = true; }
                else if (e.Key == Key.D4) { SwitchMainView("studio"); SwitchVisualTab("uml"); e.Handled = true; }
                else if (e.Key == Key.D5) { SwitchMainView("studio"); SwitchVisualTab("quiz"); e.Handled = true; }
            }
        }

        public void ToggleShortcutsOverlay()
        {
            _shortcutsOverlay.Visibility = IsShortcutsOverlayVisible ? Visibility.Collapsed : Visibility.Visible;
        }

        public void ToggleFocusMode()
        {
            _isFocusMode = !_isFocusMode;
            if (_isFocusMode)
            {
                if (_leftColDef.Width.Value > 0) _savedLeftColWidth = _leftColDef.Width;
                _leftColDef.MinWidth = 0;
                _leftColDef.Width = new GridLength(0);
                _splitterColDef.Width = new GridLength(0);
                _leftPanel.Visibility = Visibility.Collapsed;
                _splitter.Visibility = Visibility.Collapsed;
                _btnFocusMode.Content = "◧ 顯示編輯區";
                Theme.SetFilterPillState(_btnFocusMode, true);
            }
            else
            {
                _leftPanel.Visibility = Visibility.Visible;
                _splitter.Visibility = Visibility.Visible;
                _leftColDef.MinWidth = 360;
                _leftColDef.Width = _savedLeftColWidth;
                _splitterColDef.Width = new GridLength(10);
                _btnFocusMode.Content = "⛶ 專注模式";
                Theme.SetFilterPillState(_btnFocusMode, false);
            }
        }

        public void ToggleOverviewBanner()
        {
            _isOverviewExpanded = !_isOverviewExpanded;
            _bannerOverview.Visibility = _isOverviewExpanded ? Visibility.Visible : Visibility.Collapsed;
            _btnToggleOverview.Content = _isOverviewExpanded ? "收合摘要 ▴" : "展開摘要 ▾";
        }

        public void AdjustEditorFontSize(double delta)
        {
            double next = Math.Max(11.0, Math.Min(20.0, Math.Round(_editorFontSize + delta, 1)));
            if (Math.Abs(next - _editorFontSize) < 0.01) return;
            _editorFontSize = next;
            ApplyEditorTypography();
            RenderGutter();
            UpdateCursorStatus();
        }

        private void ApplyEditorTypography()
        {
            _codeInput.FontSize = _editorFontSize;
            double lineH = Math.Round(_editorFontSize * 1.6, 1);
            TextBlock.SetLineHeight(_codeInput, lineH);
            TextBlock.SetLineStackingStrategy(_codeInput, LineStackingStrategy.BlockLineHeight);
        }

        private void OpenJavaFileDialog()
        {
            var dlg = new OpenFileDialog
            {
                Title = "開啟 Java 程式碼檔案",
                Filter = "Java 程式碼 (*.java)|*.java|文字檔案 (*.txt)|*.txt|所有檔案 (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    string code = File.ReadAllText(dlg.FileName, Encoding.UTF8);
                    _focusConceptId = null;
                    _suppressSampleChange = true;
                    _sampleSelect.SelectedIndex = 0;
                    _suppressSampleChange = false;
                    _codeInput.Text = code;
                    _titleInput.Text = Path.GetFileNameWithoutExtension(dlg.FileName);
                    ClearActiveLineTracking();
                    RenderGutter();
                    UpdateCursorStatus();
                    SwitchMainView("studio");
                    RunAnalysis(null);
                    ShowToast("📂 已載入檔案：" + Path.GetFileName(dlg.FileName));
                }
                catch (Exception ex)
                {
                    ShowToast("開啟檔案失敗：" + ex.Message);
                }
            }
        }

        private void ClearActiveLineTracking()
        {
            _activeLineNo = 0;
            _activeLineBanner.Visibility = Visibility.Collapsed;
            RenderGutter();
        }

        private void UpdateCursorStatus()
        {
            string text = _codeInput.Text ?? "";
            int totalLines = Math.Max(1, text.Split('\n').Length);
            int caret = Math.Max(0, Math.Min(_codeInput.CaretIndex, text.Length));
            int line = 1;
            int lastNewLine = -1;
            for (int i = 0; i < caret; i++)
            {
                if (text[i] == '\n')
                {
                    line++;
                    lastNewLine = i;
                }
            }
            int col = caret - lastNewLine;
            _statusCursor.Text = string.Format(
                CultureInfo.InvariantCulture,
                "第 {0} 行，第 {1} 欄  ·  共 {2} 行  ·  字級 {3:0}px",
                line, col, totalLines, _editorFontSize);
        }

        /// <summary>
        /// Collects all visible TextBlock strings inside the top bar (for automated UI/UX regression checks).
        /// </summary>
        public string CollectTitleBarVisibleText()
        {
            var sb = new StringBuilder();
            CollectTextRecursive(_titleBarBorder, sb);
            return sb.ToString();
        }

        private static void CollectTextRecursive(DependencyObject obj, StringBuilder sb)
        {
            if (obj == null) return;
            var tb = obj as TextBlock;
            if (tb != null && !string.IsNullOrEmpty(tb.Text))
            {
                sb.Append(tb.Text).Append(" ");
            }
            var fe = obj as FrameworkElement;
            if (fe is ContentControl)
            {
                var cc = (ContentControl)fe;
                if (cc.Content is string) sb.Append((string)cc.Content).Append(" ");
                else if (cc.Content is DependencyObject) CollectTextRecursive((DependencyObject)cc.Content, sb);
            }
            else if (fe is Decorator)
            {
                CollectTextRecursive(((Decorator)fe).Child, sb);
            }
            else if (fe is Panel)
            {
                foreach (UIElement child in ((Panel)fe).Children)
                {
                    CollectTextRecursive(child, sb);
                }
            }
        }

        // ---------------- Window Chrome & System Tray Lifecycle ----------------

        public void ToggleMaximizeRestore()
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
            }
            else
            {
                WindowState = WindowState.Maximized;
            }
            UpdateWindowChromeVisualState();
        }

        private void UpdateWindowChromeVisualState()
        {
            if (WindowState == WindowState.Maximized)
            {
                _rootFrame.Margin = new Thickness(7);
                _rootFrame.BorderThickness = new Thickness(0);
                _btnWinMax.Content = Theme.CreateCaptionIcon("restore");
                _btnWinMax.Tag = "restore";
                _btnWinMax.ToolTip = "還原視窗大小";
            }
            else
            {
                _rootFrame.Margin = new Thickness(0);
                _rootFrame.BorderThickness = new Thickness(1);
                _btnWinMax.Content = Theme.CreateCaptionIcon("maximize");
                _btnWinMax.Tag = "maximize";
                _btnWinMax.ToolTip = "最大化視窗";
            }
        }

        private void OnWindowStateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                HideToSystemTray("已縮小至右下角系統匣。");
                return;
            }
            _lastActiveWindowState = WindowState;
            UpdateWindowChromeVisualState();
        }

        private void OnWindowClosing(object sender, CancelEventArgs e)
        {
            if (!_allowRealExit)
            {
                e.Cancel = true;
                HideToSystemTray("視窗已關閉並持續常駐於右下角系統匣。");
            }
        }

        public void HideToSystemTray(string reason)
        {
            if (WindowState != WindowState.Minimized)
            {
                _lastActiveWindowState = WindowState;
            }
            _memoryView.StopAutoPlay();
            _isHiddenInTray = true;
            ShowInTaskbar = false;
            Hide();
            _trayManager.ShowMinimizedToTrayBalloon(reason ?? "");
        }

        public void RestoreFromTray(string targetView = null)
        {
            _isHiddenInTray = false;
            ShowInTaskbar = true;
            Show();
            if (WindowState == WindowState.Minimized)
            {
                WindowState = (_lastActiveWindowState == WindowState.Maximized) ? WindowState.Maximized : WindowState.Normal;
            }
            UpdateWindowChromeVisualState();
            Activate();
            Topmost = true;
            Topmost = false;
            Focus();
            if (!string.IsNullOrEmpty(targetView))
            {
                SwitchMainView(targetView);
            }
        }

        public void ForceExitApplication()
        {
            _allowRealExit = true;
            _isHiddenInTray = false;
            _memoryView.StopAutoPlay();
            _trayManager.Dispose();
            try { Close(); } catch { }
            if (Application.Current != null)
            {
                Application.Current.Shutdown();
            }
        }

        public void HideToast()
        {
            _toastTimer.Stop();
            _toastBox.Visibility = Visibility.Collapsed;
        }

        private void TryLoadWindowIcon()
        {
            try
            {
                string[] candidates = new[]
                {
                    System.IO.Path.Combine(AppConfig.BaseDirectory, "Assets", "Java21VisualTutor.ico"),
                    System.IO.Path.Combine(AppConfig.BaseDirectory, "Java21VisualTutor.ico")
                };
                foreach (string p in candidates)
                {
                    if (File.Exists(p))
                    {
                        byte[] iconBytes = File.ReadAllBytes(p);
                        using (var ms = new MemoryStream(iconBytes))
                        {
                            Icon = BitmapFrame.Create(ms, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        }
                        break;
                    }
                }
            }
            catch { }
        }

        private void PopulateSamplesCombo(int? selectSnippetId = null, string selectSampleId = null)
        {
            _suppressSampleChange = true;
            _sampleSelect.Items.Clear();
            _sampleSelect.Items.Add(new ComboBoxItem { Content = "📂 選擇內建範例或我的自動分類範例...", Tag = "" });

            // 1. User-Saved Auto-Categorized Examples (grouped by AutoCategory)
            var customExamples = _db.ListCustomExamples(80);
            if (customExamples.Count > 0)
            {
                var grouped = customExamples
                    .GroupBy(x => string.IsNullOrWhiteSpace(x.AutoCategory) ? "基礎語法與流程控制" : x.AutoCategory)
                    .OrderBy(g => Array.IndexOf(Java21Analyzer.AutoCategories, g.Key) >= 0 ? Array.IndexOf(Java21Analyzer.AutoCategories, g.Key) : 99)
                    .ToList();

                foreach (var grp in grouped)
                {
                    _sampleSelect.Items.Add(new ComboBoxItem
                    {
                        Content = string.Format("── 📁 我的範例：{0}（{1}）──", grp.Key, grp.Count()),
                        Tag = "",
                        IsEnabled = false,
                        FontWeight = FontWeights.Bold,
                        Foreground = Theme.SkyLight
                    });
                    foreach (var sn in grp)
                    {
                        string prefix = sn.IsFavorite ? "★ " : "• ";
                        _sampleSelect.Items.Add(new ComboBoxItem
                        {
                            Content = string.Format("{0}{1}（{2}）", prefix, sn.Title, sn.DifficultyLabel),
                            Tag = "snippet:" + sn.Id
                        });
                    }
                }
            }

            // 2. Built-in Curated Java 21 Samples
            _sampleSelect.Items.Add(new ComboBoxItem
            {
                Content = "── 📚 內建精選 Java 21 範例 ──",
                Tag = "",
                IsEnabled = false,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.Amber
            });
            foreach (var s in Java21Samples.CuratedSamples)
            {
                _sampleSelect.Items.Add(new ComboBoxItem { Content = s.Title, Tag = "sample:" + s.Id });
            }

            // Restore selection
            int targetIdx = 0;
            string desiredTag = selectSnippetId.HasValue
                ? ("snippet:" + selectSnippetId.Value)
                : (!string.IsNullOrEmpty(selectSampleId) ? ("sample:" + selectSampleId) : null);

            if (!string.IsNullOrEmpty(desiredTag))
            {
                for (int i = 0; i < _sampleSelect.Items.Count; i++)
                {
                    var item = _sampleSelect.Items[i] as ComboBoxItem;
                    if (item != null && (item.Tag as string) == desiredTag)
                    {
                        targetIdx = i;
                        break;
                    }
                }
            }
            _sampleSelect.SelectedIndex = targetIdx;
            _suppressSampleChange = false;
        }

        public void RegenerateSmartQuiz()
        {
            if (_currentAnalysis == null)
            {
                ShowToast("請先解析一段 Java 程式碼再隨機出題");
                return;
            }
            string code = _codeInput.Text ?? "";
            var fresh = Java21SmartQuizGenerator.GenerateSmartQuiz(code, _currentAnalysis, _focusConceptId, 3, _recentQuizQuestions);
            foreach (var q in fresh) _recentQuizQuestions.Add(q.Question);
            if (_recentQuizQuestions.Count > 36) _recentQuizQuestions.Clear();

            _currentAnalysis.Quiz = fresh;
            _tabQuizBtn.Content = "🎯 隨堂測驗 (" + fresh.Count + ")";
            _quizView.Render(fresh, _currentAnalysis.FocusConcept);
            ShowToast("🎲 已依據目前程式碼與觀念重新隨機智慧生成 " + fresh.Count + " 題測驗！");
        }

        public void ShowToast(string msg)
        {
            _toastText.Text = msg;
            _toastBox.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        public void SwitchMainView(string viewName)
        {
            bool isStudio = viewName == "studio";
            _viewStudio.Visibility = isStudio ? Visibility.Visible : Visibility.Collapsed;
            _viewDashboard.Visibility = isStudio ? Visibility.Collapsed : Visibility.Visible;
            Theme.SetTabButtonState(_navStudio, isStudio);
            Theme.SetTabButtonState(_navDashboard, !isStudio);
            if (!isStudio)
            {
                _memoryView.StopAutoPlay();
                RefreshDashboard();
            }
        }

        public void SwitchVisualTab(string tabName)
        {
            _activeVisualTab = tabName;
            Theme.SetTabButtonState(_tabExplainBtn, tabName == "explain");
            Theme.SetTabButtonState(_tabFlowchartBtn, tabName == "flowchart");
            Theme.SetTabButtonState(_tabMemoryBtn, tabName == "memory");
            Theme.SetTabButtonState(_tabUmlBtn, tabName == "uml");
            Theme.SetTabButtonState(_tabQuizBtn, tabName == "quiz");

            _explainView.Visibility = tabName == "explain" ? Visibility.Visible : Visibility.Collapsed;
            _flowchartView.Visibility = tabName == "flowchart" ? Visibility.Visible : Visibility.Collapsed;
            _memoryView.Visibility = tabName == "memory" ? Visibility.Visible : Visibility.Collapsed;
            _umlView.Visibility = tabName == "uml" ? Visibility.Visible : Visibility.Collapsed;
            _quizView.Visibility = tabName == "quiz" ? Visibility.Visible : Visibility.Collapsed;

            if (tabName != "memory") _memoryView.StopAutoPlay();
        }

        public void SwitchUmlMode(string mode)
        {
            SwitchVisualTab("uml");
            _umlView.SwitchMode(mode);
        }

        public void SelectMemoryStep(int stepIdx)
        {
            SwitchVisualTab("memory");
            _memoryView.RenderStep(stepIdx, true);
        }

        private void RenderGutter()
        {
            string code = _codeInput.Text ?? "";
            int count = Math.Max(1, code.Split('\n').Length);
            double lineH = Math.Round(_editorFontSize * 1.6, 1);
            double numFont = Math.Max(10.5, _editorFontSize - 0.8);

            _gutterPanel.Children.Clear();
            for (int i = 1; i <= count; i++)
            {
                bool active = i == _activeLineNo;
                int capturedLine = i;
                var row = new Border
                {
                    Height = lineH,
                    Background = active ? Theme.BrushHex("#38BDF8", 85) : Brushes.Transparent,
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(0, 0, 5, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = "點擊追蹤第 " + i + " 行",
                    Child = new TextBlock
                    {
                        Text = i.ToString(CultureInfo.InvariantCulture),
                        FontFamily = Theme.MonoFont,
                        FontSize = numFont,
                        FontWeight = active ? FontWeights.Bold : FontWeights.Normal,
                        Foreground = active ? Brushes.White : Theme.BrushHex("#475569"),
                        TextAlignment = TextAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                row.MouseLeftButtonDown += (s, e) => HighlightSourceLine(capturedLine);
                _gutterPanel.Children.Add(row);
            }
        }

        public void HighlightSourceLine(int lineNo)
        {
            if (lineNo < 1) return;
            _activeLineNo = lineNo;
            RenderGutter();

            string[] lines = (_codeInput.Text ?? "").Replace("\r\n", "\n").Split('\n');
            string target = (lineNo <= lines.Length) ? lines[lineNo - 1].Trim() : "";
            _activeLineNum.Text = "第 " + lineNo + " 行";
            _activeLineCode.Text = string.IsNullOrEmpty(target) ? "(空行)" : target;
            _activeLineBanner.Visibility = Visibility.Visible;

            try
            {
                if (lineNo - 1 < _codeInput.LineCount)
                {
                    _codeInput.ScrollToLine(Math.Max(0, lineNo - 3));
                }
            }
            catch { }

            _explainView.HighlightLine(lineNo, false);
        }

        public void LoadSampleById(string sampleId, bool autoAnalyze = true)
        {
            if (!string.IsNullOrEmpty(sampleId) && sampleId.StartsWith("concept:"))
            {
                LoadConceptPractice(sampleId.Substring("concept:".Length), false);
                return;
            }
            var found = Java21Samples.CuratedSamples.FirstOrDefault(s => s.Id == sampleId);
            if (found == null) return;
            _focusConceptId = null;
            _suppressSampleChange = true;
            for (int i = 0; i < _sampleSelect.Items.Count; i++)
            {
                var item = _sampleSelect.Items[i] as ComboBoxItem;
                string tag = item != null ? (item.Tag as string) : null;
                if (tag == found.Id || tag == ("sample:" + found.Id))
                {
                    _sampleSelect.SelectedIndex = i;
                    break;
                }
            }
            _suppressSampleChange = false;

            _codeInput.Text = found.Code;
            _titleInput.Text = found.Title;
            _activeLineNo = 0;
            _activeLineBanner.Visibility = Visibility.Collapsed;
            RenderGutter();
            UpdateCursorStatus();
            SwitchMainView("studio");
            if (autoAnalyze) RunAnalysis(null);
        }

        public void LoadConceptPractice(string conceptId, bool openQuizTab)
        {
            var pack = _db.GetConceptPracticePack(conceptId);
            if (pack == null)
            {
                ShowToast("找不到此觀念的專屬練習教材");
                return;
            }
            _focusConceptId = conceptId;
            _suppressSampleChange = true;
            _sampleSelect.SelectedIndex = 0;
            _suppressSampleChange = false;

            _codeInput.Text = pack.Exercise.Code;
            _titleInput.Text = pack.Exercise.Title;
            _activeLineNo = 0;
            _activeLineBanner.Visibility = Visibility.Collapsed;
            RenderGutter();
            UpdateCursorStatus();
            SwitchMainView("studio");
            RunAnalysis(conceptId);
            SwitchVisualTab(openQuizTab ? "quiz" : "explain");
            int qCnt = _currentAnalysis != null && _currentAnalysis.Quiz != null ? _currentAnalysis.Quiz.Count : 3;
            ShowToast(openQuizTab
                ? string.Format("🎯 已為「{0}」隨機智慧生成 {1} 題專題測驗", pack.Concept.Name, qCnt)
                : string.Format("📖 已載入「{0}」專屬範例與圖視化詳解", pack.Concept.Name));
        }

        private void OpenSavedSnippet(int snippetId)
        {
            var sn = _db.GetSnippet(snippetId);
            if (sn == null) return;
            _focusConceptId = null;
            _codeInput.Text = sn.Code;
            _titleInput.Text = sn.Title;
            _noteInput.Text = sn.PersonalNote ?? "";
            _currentFavorite = sn.IsFavorite;
            RenderGutter();
            UpdateCursorStatus();
            SwitchMainView("studio");
            RunAnalysis(null);
        }

        public void RunAnalysis(string focusConceptOverride = null)
        {
            string code = _codeInput.Text ?? "";
            if (string.IsNullOrWhiteSpace(code))
            {
                ShowToast("請先在左側貼上 Java 程式碼！");
                return;
            }

            string title = (_titleInput.Text ?? "").Trim();
            string effectiveFocus = focusConceptOverride != null ? focusConceptOverride : _focusConceptId;

            try
            {
                var analysis = Java21Analyzer.Analyze(code, title);

                // Always generate a fresh randomized smart quiz dynamically from the code & concepts (NOT hardcoded DB bank!)
                var smartQuiz = Java21SmartQuizGenerator.GenerateSmartQuiz(code, analysis, effectiveFocus, 3, _recentQuizQuestions);
                foreach (var q in smartQuiz) _recentQuizQuestions.Add(q.Question);
                if (_recentQuizQuestions.Count > 36) _recentQuizQuestions.Clear();
                analysis.Quiz = smartQuiz;

                if (!string.IsNullOrEmpty(effectiveFocus))
                {
                    var pack = _db.GetConceptPracticePack(effectiveFocus);
                    if (pack != null)
                    {
                        analysis.FocusConcept = new FocusConceptBanner
                        {
                            Id = effectiveFocus,
                            Name = pack.Concept.Name,
                            FocusPoints = pack.Exercise.FocusPoints
                        };
                    }
                }

                // Auto-save pasted code to SQLite example library with smart AutoCategory classification!
                var rec = _db.RecordAnalysis(code, analysis, title);
                _currentAnalysis = analysis;
                _currentSnippetId = rec.SnippetId;

                var sn = _db.GetSnippet(rec.SnippetId);
                if (sn != null)
                {
                    _currentFavorite = sn.IsFavorite;
                    _noteInput.Text = sn.PersonalNote ?? "";
                }
                _btnFavCurrent.IsEnabled = true;
                _noteInput.IsEnabled = true;
                _btnSaveNote.IsEnabled = true;
                UpdateFavButtonUi();

                // Refresh Example Dropdown so newly pasted & auto-categorized code appears immediately!
                if (rec.IsCustomExample)
                {
                    PopulateSamplesCombo(rec.SnippetId, null);
                }
                else
                {
                    var selItem = _sampleSelect.SelectedItem as ComboBoxItem;
                    string curTag = selItem != null ? (selItem.Tag as string) : null;
                    string curSampleId = (!string.IsNullOrEmpty(curTag) && curTag.StartsWith("sample:")) ? curTag.Substring("sample:".Length) : null;
                    PopulateSamplesCombo(null, curSampleId);
                }

                RefreshHeader();
                RenderAllVisualizations(analysis);

                if (rec.IsCustomExample)
                {
                    ShowToast(string.Format("✅ 解析完成（+{0} XP）！已自動歸類並收錄至範例庫【{1}】", rec.XpGained, rec.AutoCategory));
                }
                else
                {
                    ShowToast(string.Format("✅ 解析完成（+{0} XP）！已隨機智慧生成 {1} 題隨堂測驗", rec.XpGained, analysis.Quiz.Count));
                }
            }
            catch (Exception ex)
            {
                ShowToast("解析失敗：" + ex.Message);
            }
        }

        private void UpdateFavButtonUi()
        {
            _btnFavCurrent.Content = _currentFavorite ? "★ 已收藏" : "☆ 收藏";
        }

        private void RenderAllVisualizations(AnalysisResult analysis)
        {
            _bannerDiff.Text = analysis.DifficultyLabel ?? "基礎";
            _bannerCategory.Text = "📁 " + (string.IsNullOrWhiteSpace(analysis.AutoCategory) ? "基礎語法與流程控制" : analysis.AutoCategory);
            _bannerLines.Text = analysis.LineCount + " 行程式碼";
            _bannerOverview.Text = analysis.PlainOverview ?? "";
            _bannerConcepts.Children.Clear();
            foreach (var c in analysis.Concepts)
            {
                var chip = c.IsJava21
                    ? Theme.CreateChip("★ " + c.Name, Theme.BrushHex("#38BDF8", 48), Theme.SkyLight, Theme.BrushHex("#38BDF8", 120), 10.8)
                    : Theme.CreateChip(c.Name, Theme.BrushHex("#818CF8", 40), Theme.IndigoPale, Theme.BrushHex("#818CF8", 90), 10.8);
                chip.Margin = new Thickness(0, 0, 5, 3);
                _bannerConcepts.Children.Add(chip);
            }

            _tabQuizBtn.Content = "🎯 隨堂測驗 (" + analysis.Quiz.Count + ")";
            _explainView.Render(analysis);
            _flowchartView.Render(analysis.Flowchart, analysis.LineExplanations);
            _memoryView.LoadTrace(analysis.ExecutionTrace);
            _umlView.Render(analysis.Uml, analysis.Title);
            _quizView.Render(analysis.Quiz, analysis.FocusConcept);
        }

        private void RunLocalJdkAsync()
        {
            string code = _codeInput.Text ?? "";
            if (string.IsNullOrWhiteSpace(code))
            {
                ShowToast("請先輸入程式碼再測試本機 JDK");
                return;
            }
            _btnRunJdk.IsEnabled = false;
            _btnRunJdk.Content = "編譯執行中...";

            Task.Factory.StartNew(() => LocalJdkRunner.RunCode(code, _jdkInfo))
                .ContinueWith(t =>
                {
                    Dispatcher.Invoke(new Action(() =>
                    {
                        _btnRunJdk.IsEnabled = true;
                        _btnRunJdk.Content = "▶ 本機執行 (F5)";
                        var res = t.Result;
                        _jdkOutputBox.Visibility = Visibility.Visible;
                        if (!res.Available)
                        {
                            _jdkOutputTitle.Text = "本機 JDK 狀態提醒";
                            _jdkOutputTitle.Foreground = Theme.Amber;
                            _jdkOutputPre.Text = res.Message ?? "未偵測到 javac";
                        }
                        else if (res.Ok)
                        {
                            _jdkOutputTitle.Text = string.Format("✅ 本機 JDK 執行成功（{0} ms）", res.DurationMs);
                            _jdkOutputTitle.Foreground = Theme.Green;
                            _jdkOutputPre.Text = !string.IsNullOrEmpty(res.Stdout) ? res.Stdout : "（程式執行完畢，無主控台輸出）";
                        }
                        else
                        {
                            _jdkOutputTitle.Text = "⚠️ 本機 JDK " + (res.Stage == "compile" ? "編譯錯誤" : "執行錯誤");
                            _jdkOutputTitle.Foreground = Theme.Rose;
                            _jdkOutputPre.Text = (!string.IsNullOrEmpty(res.Stderr) ? res.Stderr : (res.Stdout ?? "執行失敗")).Trim();
                        }
                    }));
                });
        }

        private void RefreshHeader()
        {
            var dash = _db.GetDashboard();
            UpdateHeaderFromDashboard(dash);
        }

        private void RefreshDashboard()
        {
            var dash = _db.GetDashboard();
            UpdateHeaderFromDashboard(dash);
            _viewDashboard.RenderDashboard(dash);
            _viewDashboard.RenderSnippets(_db.ListSnippets());
        }

        private void UpdateHeaderFromDashboard(DashboardData dash)
        {
            if (dash == null || dash.Summary == null) return;
            var s = dash.Summary;
            _hdrLevel.Text = "Lv." + s.Level;
            _hdrStreak.Text = "🔥 " + s.StreakDays + "天";
            _hdrXpBar.Width = Math.Round(152.0 * Math.Max(0, Math.Min(100, s.LevelProgressPct)) / 100.0);
            _hdrXpText.Text = string.Format(CultureInfo.InvariantCulture, "{0} XP・熟練 {1}%", s.TotalXp, s.OverallMasteryPct);

            if (s.DueReviewCount > 0)
            {
                _dueBadgeText.Text = s.DueReviewCount.ToString(CultureInfo.InvariantCulture);
                _dueBadge.Visibility = Visibility.Visible;
            }
            else
            {
                _dueBadge.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// Renders the live WPF content tree offscreen to a PNG file for automated visual UI/UX verification.
        /// </summary>
        public void CaptureContentToPng(string outPath, int width = 1360, int height = 840)
        {
            var root = Content as FrameworkElement;
            if (root == null) return;
            root.Width = width;
            root.Height = height;
            root.Measure(new Size(width, height));
            root.Arrange(new Rect(0, 0, width, height));
            root.UpdateLayout();

            var bgHost = new Border { Width = width, Height = height, Background = Theme.Bg };
            var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bgHost.Measure(new Size(width, height));
            bgHost.Arrange(new Rect(0, 0, width, height));
            rtb.Render(bgHost);
            rtb.Render(root);

            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            string dir = System.IO.Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            using (var fs = File.Create(outPath))
            {
                enc.Save(fs);
            }
        }
    }
}
