using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Java21VisualTutorWpf.Engine;
using Java21VisualTutorWpf.Models;
using Microsoft.Win32;

namespace Java21VisualTutorWpf.UI
{
    /// <summary>
    /// VIEW 2: Intelligent Learning Dashboard &amp; Personal Snippet Knowledge Base (100% Pure WPF).
    /// Uses clean vertical block-flow inside a ScrollViewer (zero overlap!), featuring:
    ///   - 4 Top KPI Cards
    ///   - AI Smart Recommendations (1-click Exclusive Exercise / Topic Quiz)
    ///   - 18-Concept Mastery Matrix with 4 Filter Pills
    ///   - Personal Snippet Knowledge Base with Search, Favorites toggle, Open / Favorite / Delete
    ///   - 1-Click Markdown Growth Report Export (SaveFileDialog)
    /// </summary>
    public sealed class DashboardView : ScrollViewer
    {
        private readonly TextBlock _kpiLevel;
        private readonly TextBlock _kpiLevelSub;
        private readonly TextBlock _kpiOverall;
        private readonly TextBlock _kpiJ21;
        private readonly TextBlock _kpiAccuracy;
        private readonly TextBlock _kpiQuizzesSub;
        private readonly TextBlock _kpiDue;
        private readonly TextBlock _kpiStreakSub;

        private readonly UniformGrid _recGrid;
        private readonly Button _fltAll;
        private readonly Button _fltJ21;
        private readonly Button _fltWeak;
        private readonly Button _fltMastered;
        private readonly UniformGrid _conceptsGrid;

        private readonly TextBlock _snippetsCountText;
        private readonly ComboBox _snippetCategoryFilter;
        private readonly TextBox _snippetSearch;
        private readonly CheckBox _snippetFavOnly;
        private readonly StackPanel _snippetsList;

        private DashboardData _dashboard;
        private string _conceptFilter = "all";

        public event Action BackToStudioRequested;
        public event Action<string, bool> ConceptPracticeRequested;
        public event Action<int> OpenSnippetRequested;
        public event Action<int> ToggleFavoriteSnippetRequested;
        public event Action<int> DeleteSnippetRequested;
        public event Action<string, bool, string> SnippetFilterChanged;
        public event Func<string> ExportMarkdownRequested;
        public event Action<string> ToastRequested;

        public DashboardView()
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            Padding = new Thickness(20, 18, 20, 36);

            var root = new StackPanel { Orientation = Orientation.Vertical };
            Content = root;

            // 0. Clean Welcome Action Header
            var welcomeDock = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            var btnBackStudio = Theme.CreateButton("← 回到視覺化解析室", "primary", true);
            btnBackStudio.Click += (s, e) => { if (BackToStudioRequested != null) BackToStudioRequested(); };
            DockPanel.SetDock(btnBackStudio, Dock.Right);
            welcomeDock.Children.Add(btnBackStudio);
            var wLeft = new StackPanel();
            wLeft.Children.Add(new TextBlock { Text = "智慧學習儀表板與 SM-2 知識庫", FontFamily = Theme.SansFont, FontSize = 17, FontWeight = FontWeights.ExtraBold, Foreground = Theme.TextBright });
            wLeft.Children.Add(new TextBlock { Text = "追蹤 18 大 Java 21 核心觀念熟練度、自動規劃複習排程並管理個人程式碼筆記", FontFamily = Theme.SansFont, FontSize = 12, Foreground = Theme.TextMuted, Margin = new Thickness(0, 2, 0, 0) });
            welcomeDock.Children.Add(wLeft);
            root.Children.Add(welcomeDock);

            // 1. Top KPI Grid (4 Equal Columns with Semantic Top Accent Bars)
            var kpiGrid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 16) };
            kpiGrid.Children.Add(BuildKpiCard("學習等級與經驗值", Theme.Amber, out _kpiLevel, out _kpiLevelSub, new Thickness(0, 0, 10, 0)));
            kpiGrid.Children.Add(BuildKpiCard("總體觀念熟練度", Theme.Primary, out _kpiOverall, out _kpiJ21, new Thickness(0, 0, 10, 0)));
            kpiGrid.Children.Add(BuildKpiCard("隨堂測驗精準度", Theme.Green, out _kpiAccuracy, out _kpiQuizzesSub, new Thickness(0, 0, 10, 0)));
            kpiGrid.Children.Add(BuildKpiCard("SM-2 記憶排程", Theme.Purple, out _kpiDue, out _kpiStreakSub, new Thickness(0)));
            root.Children.Add(kpiGrid);

            // 2. Smart Adaptive Recommendations Section
            var btnExportMd = Theme.CreateButton("📥 匯出 Markdown 學習報告", "secondary", true);
            btnExportMd.Click += (s, e) => ExportReportDialog();
            _recGrid = new UniformGrid { Columns = 3, Margin = new Thickness(12, 12, 12, 12) };
            root.Children.Add(BuildDashSection("🎯 AI 智慧學習推薦與弱點補強", "依據 SQLite 學習軌跡與 SM-2 間隔重複演算法動態計算", btnExportMd, _recGrid));

            // 3. 18 Core Java SE 21 Concepts Mastery Matrix
            var filterPanel = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            _fltAll = Theme.CreateButton("全部 (18)", "ghost", true);
            _fltJ21 = Theme.CreateButton("Java 21 新特性", "ghost", true);
            _fltWeak = Theme.CreateButton("待複習 / 補強", "ghost", true);
            _fltMastered = Theme.CreateButton("已精熟", "ghost", true);
            foreach (var b in new[] { _fltAll, _fltJ21, _fltWeak, _fltMastered })
            {
                b.Margin = new Thickness(6, 0, 0, 0);
                filterPanel.Children.Add(b);
            }
            UpdateFilterPillStyles();

            _conceptsGrid = new UniformGrid { Columns = 4, Margin = new Thickness(12, 12, 2, 4) };
            root.Children.Add(BuildDashSection("📊 Java SE 21 核心觀念熟練度矩陣（18 大技能點）", null, filterPanel, _conceptsGrid));
            SizeChanged += (s, e) =>
            {
                double w = e.NewSize.Width;
                _conceptsGrid.Columns = w >= 1180 ? 4 : (w >= 860 ? 3 : 2);
            };

            // 4. Saved Snippets Library (with AutoCategory filter!)
            var snipFilterRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _snippetCategoryFilter = new ComboBox
            {
                Width = 178,
                Height = 30,
                FontFamily = Theme.SansFont,
                FontSize = 12,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                ToolTip = "依系統自動分類篩選已收錄程式碼範例"
            };
            Theme.ApplyDarkComboBoxTemplate(_snippetCategoryFilter);
            _snippetCategoryFilter.Items.Add(new ComboBoxItem { Content = "📁 全部自動分類", Tag = "" });
            foreach (string cat in Java21Analyzer.AutoCategories)
            {
                _snippetCategoryFilter.Items.Add(new ComboBoxItem { Content = "📁 " + cat, Tag = cat });
            }
            _snippetCategoryFilter.SelectedIndex = 0;

            _snippetSearch = Theme.CreateTextInput("搜尋標題、程式碼或筆記...", true);
            _snippetSearch.Width = 200;
            _snippetSearch.ToolTip = "搜尋標題、程式碼或筆記";
            _snippetSearch.Margin = new Thickness(0, 0, 10, 0);

            _snippetFavOnly = new CheckBox
            {
                Content = "僅看收藏 ★",
                Foreground = Theme.TextSub,
                FontFamily = Theme.SansFont,
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            snipFilterRow.Children.Add(_snippetCategoryFilter);
            snipFilterRow.Children.Add(_snippetSearch);
            snipFilterRow.Children.Add(_snippetFavOnly);

            _snippetsList = new StackPanel { Margin = new Thickness(14, 12, 14, 12) };
            var snipHeaderLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            snipHeaderLeft.Children.Add(new TextBlock { Text = "📚 個人 Java 21 程式碼知識庫", FontFamily = Theme.SansFont, FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = Theme.TextBright, Margin = new Thickness(0, 0, 10, 0) });
            var snipChip = Theme.CreateChip("0 筆紀錄", Theme.BrushHex("#94A3B8", 36), Theme.TextMuted, null, 11);
            _snippetsCountText = (TextBlock)snipChip.Child;
            snipHeaderLeft.Children.Add(snipChip);

            root.Children.Add(BuildDashSectionCustomHeader(snipHeaderLeft, snipFilterRow, _snippetsList));

            // Events
            _fltAll.Click += (s, e) => SetConceptFilter("all");
            _fltJ21.Click += (s, e) => SetConceptFilter("java21");
            _fltWeak.Click += (s, e) => SetConceptFilter("weak");
            _fltMastered.Click += (s, e) => SetConceptFilter("mastered");

            _snippetCategoryFilter.SelectionChanged += (s, e) => FireSnippetFilter();
            _snippetSearch.TextChanged += (s, e) => FireSnippetFilter();
            _snippetFavOnly.Checked += (s, e) => FireSnippetFilter();
            _snippetFavOnly.Unchecked += (s, e) => FireSnippetFilter();
        }

        private void FireSnippetFilter()
        {
            if (SnippetFilterChanged != null)
            {
                var item = _snippetCategoryFilter.SelectedItem as ComboBoxItem;
                string cat = item != null ? (item.Tag as string ?? "") : "";
                SnippetFilterChanged(_snippetSearch.Text ?? "", _snippetFavOnly.IsChecked == true, cat);
            }
        }

        private void SetConceptFilter(string flt)
        {
            _conceptFilter = flt;
            UpdateFilterPillStyles();
            if (_dashboard != null) RenderConcepts(_dashboard.Concepts);
        }

        private void UpdateFilterPillStyles()
        {
            Theme.SetFilterPillState(_fltAll, _conceptFilter == "all");
            Theme.SetFilterPillState(_fltJ21, _conceptFilter == "java21");
            Theme.SetFilterPillState(_fltWeak, _conceptFilter == "weak");
            Theme.SetFilterPillState(_fltMastered, _conceptFilter == "mastered");
        }

        private Border BuildKpiCard(string label, Brush accent, out TextBlock valueTb, out TextBlock subTb, Thickness margin)
        {
            var st = new StackPanel();
            st.Children.Add(new TextBlock { Text = label, FontFamily = Theme.SansFont, FontSize = 12, Foreground = Theme.TextMuted });
            valueTb = new TextBlock { Text = "—", FontFamily = Theme.SansFont, FontSize = 24, FontWeight = FontWeights.ExtraBold, Foreground = accent, Margin = new Thickness(0, 4, 0, 4) };
            subTb = new TextBlock { Text = "", FontFamily = Theme.SansFont, FontSize = 12, Foreground = Theme.TextSub, TextWrapping = TextWrapping.Wrap };
            st.Children.Add(valueTb);
            st.Children.Add(subTb);
            return new Border
            {
                Background = Theme.PanelBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 13, 16, 13),
                Margin = margin,
                Child = st
            }.WithTopBorderAccent(accent);
        }

        private Border BuildDashSection(string title, string chipText, UIElement rightControl, UIElement body)
        {
            var left = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock { Text = title, FontFamily = Theme.SansFont, FontSize = 14.5, FontWeight = FontWeights.Bold, Foreground = Theme.TextBright, Margin = new Thickness(0, 0, 10, 0) });
            if (!string.IsNullOrEmpty(chipText))
            {
                left.Children.Add(Theme.CreateChip(chipText, Theme.BrushHex("#38BDF8", 40), Theme.Primary, null, 11));
            }
            return BuildDashSectionCustomHeader(left, rightControl, body);
        }

        private Border BuildDashSectionCustomHeader(UIElement leftHeader, UIElement rightHeader, UIElement body)
        {
            var st = new StackPanel();
            var headDock = new DockPanel();
            if (rightHeader != null)
            {
                DockPanel.SetDock(rightHeader, Dock.Right);
                headDock.Children.Add(rightHeader);
            }
            headDock.Children.Add(leftHeader);

            st.Children.Add(new Border
            {
                Background = Theme.PanelHeadBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(14, 11, 14, 11),
                Child = headDock
            });
            st.Children.Add(body);

            return new Border
            {
                Background = Theme.PanelBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 0, 0, 18),
                ClipToBounds = true,
                Child = st
            };
        }

        public void RenderDashboard(DashboardData dash)
        {
            _dashboard = dash;
            if (dash == null || dash.Summary == null) return;
            var s = dash.Summary;

            _kpiLevel.Text = "Lv." + s.Level;
            _kpiLevelSub.Text = string.Format("{0}・累計 {1} XP", s.LevelTitle, s.TotalXp);
            _kpiOverall.Text = s.OverallMasteryPct.ToString("0.#", CultureInfo.InvariantCulture) + "%";
            _kpiJ21.Text = "Java 21 新特性熟練度：" + s.Java21MasteryPct.ToString("0.#", CultureInfo.InvariantCulture) + "%";
            _kpiAccuracy.Text = s.QuizAccuracyPct.ToString("0.#", CultureInfo.InvariantCulture) + "%";
            _kpiQuizzesSub.Text = string.Format("累積作答 {0} 題・解析 {1} 次", s.TotalQuizzes, s.TotalAnalyses);
            _kpiDue.Text = s.DueReviewCount + " 項待複習";
            _kpiStreakSub.Text = string.Format("連續學習 {0} 天・已精熟 {1} / 18 觀念", s.StreakDays, s.MasteredCount);

            // Recommendations
            _recGrid.Children.Clear();
            if (dash.Recommendations.Count == 0)
            {
                _recGrid.Columns = 1;
                _recGrid.Children.Add(new TextBlock { Text = "開始解析程式後將自動產生專屬推薦！", Foreground = Theme.TextMuted, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 16, 0, 16) });
            }
            else
            {
                _recGrid.Columns = Math.Min(3, dash.Recommendations.Count);
                for (int i = 0; i < dash.Recommendations.Count; i++)
                {
                    var rec = dash.Recommendations[i];
                    Brush topCol = rec.Tone == "urgent" ? Theme.Rose : (rec.Tone == "warn" ? Theme.Amber : (rec.Tone == "java21" ? Theme.Purple : Theme.Primary));

                    var contentDock = new DockPanel();
                    var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
                    var bStudy = Theme.CreateButton("📖 專屬範例解析", "primary", true);
                    var bQuiz = Theme.CreateButton("🎯 進入專題測驗", "secondary", true);
                    bStudy.Margin = new Thickness(0, 0, 6, 4);
                    string cid = rec.ConceptId;
                    bStudy.Click += (s2, e2) => { if (ConceptPracticeRequested != null) ConceptPracticeRequested(cid, false); };
                    bQuiz.Click += (s2, e2) => { if (ConceptPracticeRequested != null) ConceptPracticeRequested(cid, true); };
                    actions.Children.Add(bStudy);
                    actions.Children.Add(bQuiz);
                    DockPanel.SetDock(actions, Dock.Bottom);
                    contentDock.Children.Add(actions);

                    var topSt = new StackPanel();
                    topSt.Children.Add(new TextBlock { Text = rec.Badge, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Theme.Amber });
                    topSt.Children.Add(new TextBlock { Text = rec.Title, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Theme.TextBright, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) });
                    topSt.Children.Add(new TextBlock { Text = rec.Reason, FontSize = 12.2, Foreground = Theme.TextMuted, TextWrapping = TextWrapping.Wrap, LineHeight = 19 });
                    contentDock.Children.Add(topSt);

                    _recGrid.Children.Add(new Border
                    {
                        Background = Theme.PanelAltBg,
                        BorderBrush = Theme.Border,
                        BorderThickness = new Thickness(1, 3, 1, 1),
                        CornerRadius = new CornerRadius(10),
                        Padding = new Thickness(13),
                        Margin = new Thickness(i == 0 ? 0 : 6, 0, i == dash.Recommendations.Count - 1 ? 0 : 6, 0),
                        Child = contentDock
                    }.WithTopBorderAccent(topCol));
                }
            }

            RenderConcepts(dash.Concepts);
        }

        private void RenderConcepts(List<ConceptMasteryItem> concepts)
        {
            _conceptsGrid.Children.Clear();
            var filtered = concepts.Where(c =>
            {
                if (_conceptFilter == "java21") return c.IsJava21;
                if (_conceptFilter == "weak") return c.Status == "review_due" || (c.ExposureCount > 0 && c.MasteryScore < 75.0);
                if (_conceptFilter == "mastered") return c.Status == "mastered";
                return true;
            }).ToList();

            if (filtered.Count == 0)
            {
                _conceptsGrid.Columns = 1;
                _conceptsGrid.Children.Add(new TextBlock { Text = "此篩選條件目前沒有對應觀念。", Foreground = Theme.TextMuted, Margin = new Thickness(16) });
                return;
            }
            double w = ActualWidth > 200 ? ActualWidth : 1320;
            _conceptsGrid.Columns = w >= 1180 ? 4 : (w >= 860 ? 3 : 2);

            foreach (var c in filtered)
            {
                string nextRev = !string.IsNullOrEmpty(c.NextReviewAt) && c.NextReviewAt.Length >= 10 ? c.NextReviewAt.Substring(0, 10) : "尚未排程";
                string exTitle = (c.PracticeTitle ?? c.Name).Replace("【專題練習】", "");

                Brush stBg, stFg;
                if (c.Status == "mastered") { stBg = Theme.BrushHex("#34D399", 50); stFg = Theme.BrushHex("#6EE7B7"); }
                else if (c.Status == "review_due") { stBg = Theme.BrushHex("#FB7185", 50); stFg = Theme.RosePale; }
                else if (c.Status == "learning") { stBg = Theme.BrushHex("#38BDF8", 46); stFg = Theme.SkyLight; }
                else { stBg = Theme.BrushHex("#94A3B8", 40); stFg = Theme.TextMuted; }

                var st = new StackPanel();
                var topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
                var stPill = Theme.CreateChip(c.StatusLabel, stBg, stFg, null, 10.5);
                DockPanel.SetDock(stPill, Dock.Right);
                topRow.Children.Add(stPill);
                topRow.Children.Add(new TextBlock { Text = c.Category + "・Lv." + c.Level, FontSize = 11, Foreground = Theme.TextMuted, VerticalAlignment = VerticalAlignment.Center });
                st.Children.Add(topRow);

                st.Children.Add(new TextBlock { Text = c.Name, FontSize = 13.8, FontWeight = FontWeights.Bold, Foreground = Theme.TextBright, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
                st.Children.Add(new TextBlock { Text = "📌 專屬範例：" + exTitle, FontSize = 11.4, Foreground = Theme.BrushHex("#93C5FD"), TextWrapping = TextWrapping.Wrap, MinHeight = 32, Margin = new Thickness(0, 0, 0, 6) });

                // Responsive Proportional Progress Track (scales cleanly to any card width!)
                var track = new Grid { Height = 7, Margin = new Thickness(0, 0, 0, 6) };
                double pct = Math.Max(0, Math.Min(100, c.MasteryScore));
                track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(pct, GridUnitType.Star) });
                track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.01, 100.0 - pct), GridUnitType.Star) });
                var trackBg = new Border { Background = Theme.TopbarBg, CornerRadius = new CornerRadius(4) };
                Grid.SetColumnSpan(trackBg, 2);
                track.Children.Add(trackBg);
                var fillBd = new Border { Background = Theme.MasteryFillBg, CornerRadius = new CornerRadius(4) };
                Grid.SetColumn(fillBd, 0);
                track.Children.Add(fillBd);
                st.Children.Add(track);

                var foot1 = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
                var qCntTb = new TextBlock { Text = "題庫 " + Math.Max(3, c.QuestionCount) + " 題", FontSize = 11.2, Foreground = Theme.TextMuted };
                DockPanel.SetDock(qCntTb, Dock.Right);
                foot1.Children.Add(qCntTb);
                foot1.Children.Add(Theme.CreateRichText(string.Format(CultureInfo.InvariantCulture, "熟練度 **{0}%**・答對 {1}/{2}", c.MasteryScore, c.QuizCorrect, c.QuizTotal), 11.2, Theme.TextMuted, false));
                st.Children.Add(foot1);

                var foot2 = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                var revTb = new TextBlock { Text = "SM-2 複習：" + nextRev, FontSize = 11.2, Foreground = Theme.TextMuted };
                DockPanel.SetDock(revTb, Dock.Right);
                foot2.Children.Add(revTb);
                foot2.Children.Add(new TextBlock { Text = "接觸 " + c.ExposureCount + " 次", FontSize = 11.2, Foreground = Theme.TextMuted });
                st.Children.Add(foot2);

                var btns = new UniformGrid { Columns = 2 };
                var bStudy = Theme.CreateButton("📖 範例解析", "secondary", true);
                var bQuiz = Theme.CreateButton("🎯 專題測驗", "primary", true);
                bStudy.Margin = new Thickness(0, 0, 4, 0);
                bQuiz.Margin = new Thickness(4, 0, 0, 0);
                string cid = c.Id;
                bStudy.Click += (s2, e2) => { if (ConceptPracticeRequested != null) ConceptPracticeRequested(cid, false); };
                bQuiz.Click += (s2, e2) => { if (ConceptPracticeRequested != null) ConceptPracticeRequested(cid, true); };
                btns.Children.Add(bStudy);
                btns.Children.Add(bQuiz);
                st.Children.Add(btns);

                _conceptsGrid.Children.Add(new Border
                {
                    Background = Theme.PanelAltBg,
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(13, 11, 13, 11),
                    Margin = new Thickness(0, 0, 10, 10),
                    Child = st
                });
            }
        }

        public void RenderSnippets(List<SnippetItem> snippets)
        {
            _snippetsList.Children.Clear();
            int cnt = snippets != null ? snippets.Count : 0;
            _snippetsCountText.Text = cnt + " 筆紀錄";

            if (cnt == 0)
            {
                _snippetsList.Children.Add(new TextBlock
                {
                    Text = "尚未儲存符合條件的程式碼紀錄，回到解析室貼上 Java 21 程式碼即可自動收錄！",
                    Foreground = Theme.TextMuted,
                    FontSize = 12.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 16, 0, 16)
                });
                return;
            }

            foreach (var sn in snippets)
            {
                var rowDock = new DockPanel();
                var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                var bOpen = Theme.CreateButton("開啟解析", "primary", true);
                var bFav = Theme.CreateButton(sn.IsFavorite ? "取消收藏" : "收藏", "ghost", true);
                var bDel = Theme.CreateButton("刪除", "ghost", true);
                bOpen.Margin = new Thickness(0, 0, 6, 0);
                bFav.Margin = new Thickness(0, 0, 6, 0);
                int sid = sn.Id;
                bOpen.Click += (s, e) => { if (OpenSnippetRequested != null) OpenSnippetRequested(sid); };
                bFav.Click += (s, e) => { if (ToggleFavoriteSnippetRequested != null) ToggleFavoriteSnippetRequested(sid); };
                bDel.Click += (s, e) => { if (DeleteSnippetRequested != null) DeleteSnippetRequested(sid); };
                actions.Children.Add(bOpen);
                actions.Children.Add(bFav);
                actions.Children.Add(bDel);
                DockPanel.SetDock(actions, Dock.Right);
                rowDock.Children.Add(actions);

                var mainSt = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
                var titleRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 3) };
                titleRow.Children.Add(new TextBlock { Text = (sn.IsFavorite ? "★ " : "☆ ") + sn.Title, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Theme.TextBright, Margin = new Thickness(0, 0, 8, 0) });
                var catChip = Theme.CreateChip("📁 " + (string.IsNullOrEmpty(sn.AutoCategory) ? "基礎語法與流程控制" : sn.AutoCategory), Theme.BrushHex("#38BDF8", 40), Theme.SkyLight, Theme.BrushHex("#38BDF8", 95), 10.8);
                catChip.Margin = new Thickness(0, 0, 6, 0);
                titleRow.Children.Add(catChip);
                if (sn.IsCustomExample)
                {
                    var exChip = Theme.CreateChip("已收錄範例庫", Theme.BrushHex("#34D399", 36), Theme.Green, Theme.BrushHex("#34D399", 85), 10.5);
                    exChip.Margin = new Thickness(0, 0, 6, 0);
                    titleRow.Children.Add(exChip);
                }
                titleRow.Children.Add(Theme.CreateChip(sn.DifficultyLabel, Theme.BrushHex("#FBBF24", 46), Theme.Amber, Theme.BrushHex("#FBBF24", 90), 11));
                mainSt.Children.Add(titleRow);

                string tags = sn.ConceptNames.Count > 0 ? string.Join(" · ", sn.ConceptNames.Take(4).ToArray()) : "Java SE 21";
                string upd = !string.IsNullOrEmpty(sn.UpdatedAt) && sn.UpdatedAt.Length >= 10 ? sn.UpdatedAt.Substring(0, 10) : "";
                mainSt.Children.Add(new TextBlock { Text = string.Format("觀念：{0}｜查看 {1} 次｜更新 {2}", tags, sn.ViewCount, upd), FontSize = 12, Foreground = Theme.TextMuted });

                if (!string.IsNullOrWhiteSpace(sn.PersonalNote))
                {
                    mainSt.Children.Add(new TextBlock { Text = "📝 筆記：" + sn.PersonalNote, FontSize = 12, Foreground = Theme.AmberPale, Margin = new Thickness(0, 3, 0, 0), TextWrapping = TextWrapping.Wrap });
                }

                rowDock.Children.Add(mainSt);
                _snippetsList.Children.Add(new Border
                {
                    Background = Theme.PanelAltBg,
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(13, 11, 13, 11),
                    Margin = new Thickness(0, 0, 0, 9),
                    Child = rowDock
                });
            }
        }

        private void ExportReportDialog()
        {
            if (ExportMarkdownRequested == null) return;
            var dlg = new SaveFileDialog
            {
                Title = "匯出 Java SE 21 智慧視覺學習成長報告",
                Filter = "Markdown 文件 (*.md)|*.md",
                FileName = "Java21_Learning_Report.md"
            };
            if (dlg.ShowDialog() == true)
            {
                string md = ExportMarkdownRequested();
                File.WriteAllText(dlg.FileName, md, new UTF8Encoding(false));
                if (ToastRequested != null) ToastRequested("✅ 已匯出學習報告：" + System.IO.Path.GetFileName(dlg.FileName));
            }
        }
    }

    internal static class BorderAccentExtensions
    {
        public static Border WithTopBorderAccent(this Border bd, Brush topAccent)
        {
            var outer = new Border
            {
                Background = topAccent,
                CornerRadius = bd.CornerRadius,
                Padding = new Thickness(0, 3, 0, 0),
                Margin = bd.Margin
            };
            bd.Margin = new Thickness(0);
            bd.BorderThickness = new Thickness(1, 0, 1, 1);
            outer.Child = bd;
            return outer;
        }
    }
}
