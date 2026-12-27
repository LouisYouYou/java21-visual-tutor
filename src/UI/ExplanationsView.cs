using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.UI
{
    /// <summary>
    /// TAB 1: Deep Segment + Line-by-Line Novice Explanations View (100% Pure WPF).
    /// Upgraded UX: Quick view filter pills (All / Overview &amp; Sections / Line-by-Line),
    /// instant keyword/line search box, hover glow feedback, and click-to-sync line highlighting.
    /// </summary>
    public sealed class ExplanationsView : DockPanel
    {
        private readonly Button _fltAll;
        private readonly Button _fltSections;
        private readonly Button _fltLines;
        private readonly TextBox _searchBox;
        private readonly TextBlock _countLabel;
        private readonly ScrollViewer _scroller;
        private readonly StackPanel _root;
        private readonly Dictionary<int, Border> _lineCardMap = new Dictionary<int, Border>();

        private AnalysisResult _currentAnalysis;
        private string _viewMode = "all";
        private string _keyword = "";
        private int _selectedLine = -1;
        private int _visibleCardCount;

        public event Action<int> LineSelected;

        public int VisibleCardCount { get { return _visibleCardCount; } }
        public string ActiveViewMode { get { return _viewMode; } }

        public ExplanationsView()
        {
            LastChildFill = true;

            // Sleek Quick Filter & Search Toolbar
            var toolDock = new DockPanel();
            var pills = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _fltAll = Theme.CreateButton("全部內容", "ghost", true);
            _fltSections = Theme.CreateButton("重點與段落", "ghost", true);
            _fltLines = Theme.CreateButton("逐行詳解", "ghost", true);
            _fltAll.Margin = new Thickness(0, 0, 5, 0);
            _fltSections.Margin = new Thickness(0, 0, 5, 0);
            _fltLines.Margin = new Thickness(0, 0, 8, 0);
            pills.Children.Add(_fltAll);
            pills.Children.Add(_fltSections);
            pills.Children.Add(_fltLines);
            DockPanel.SetDock(pills, Dock.Left);
            toolDock.Children.Add(pills);

            var rightSearch = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _countLabel = new TextBlock
            {
                Text = "",
                FontFamily = Theme.SansFont,
                FontSize = 11.2,
                Foreground = Theme.TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            _searchBox = Theme.CreateTextInput("篩選關鍵字或行號（例：record、Line 6）...", true);
            _searchBox.Width = 235;
            _searchBox.ToolTip = "即時篩選段落與逐行詳解卡片";
            rightSearch.Children.Add(_countLabel);
            rightSearch.Children.Add(_searchBox);
            DockPanel.SetDock(rightSearch, Dock.Right);
            toolDock.Children.Add(rightSearch);

            var toolBarBorder = new Border
            {
                Background = Theme.TopbarBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 10),
                Child = toolDock
            };
            DockPanel.SetDock(toolBarBorder, Dock.Top);
            Children.Add(toolBarBorder);

            _root = new StackPanel { Orientation = Orientation.Vertical };
            _scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 4, 16),
                Content = _root
            };
            Children.Add(_scroller);

            UpdateFilterPillStyles();

            _fltAll.Click += (s, e) => SetViewFilter("all", _keyword);
            _fltSections.Click += (s, e) => SetViewFilter("sections", _keyword);
            _fltLines.Click += (s, e) => SetViewFilter("lines", _keyword);
            _searchBox.TextChanged += (s, e) =>
            {
                _keyword = (_searchBox.Text ?? "").Trim();
                RebuildCards();
            };
        }

        public void SetViewFilter(string mode, string keyword = null)
        {
            _viewMode = string.IsNullOrEmpty(mode) ? "all" : mode;
            if (keyword != null)
            {
                _keyword = keyword.Trim();
                if (_searchBox.Text != _keyword) _searchBox.Text = _keyword;
            }
            UpdateFilterPillStyles();
            RebuildCards();
        }

        private void UpdateFilterPillStyles()
        {
            Theme.SetFilterPillState(_fltAll, _viewMode == "all");
            Theme.SetFilterPillState(_fltSections, _viewMode == "sections");
            Theme.SetFilterPillState(_fltLines, _viewMode == "lines");
        }

        public void Render(AnalysisResult analysis)
        {
            _currentAnalysis = analysis;
            _selectedLine = -1;
            RebuildCards();
            _scroller.ScrollToTop();
        }

        private bool MatchesKeyword(params string[] fields)
        {
            if (string.IsNullOrEmpty(_keyword)) return true;
            string q = _keyword.ToLowerInvariant();
            for (int i = 0; i < fields.Length; i++)
            {
                if (!string.IsNullOrEmpty(fields[i]) && fields[i].ToLowerInvariant().Contains(q))
                {
                    return true;
                }
            }
            return false;
        }

        private void RebuildCards()
        {
            _root.Children.Clear();
            _lineCardMap.Clear();
            _visibleCardCount = 0;

            var analysis = _currentAnalysis;
            if (analysis == null)
            {
                _countLabel.Text = "";
                _root.Children.Add(new TextBlock
                {
                    Text = "請在左側選擇範例或貼上 Java 程式碼，點擊「⚡ 立即解析」開始互動學習。",
                    Foreground = Theme.TextMuted,
                    FontFamily = Theme.SansFont,
                    FontSize = 13,
                    Margin = new Thickness(12, 28, 12, 12),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                return;
            }

            bool showOverview = (_viewMode == "all" || _viewMode == "sections");
            bool showLines = (_viewMode == "all" || _viewMode == "lines");

            // 1. Java 21 Modern Highlights
            if (showOverview && analysis.Java21Highlights != null)
            {
                foreach (var h in analysis.Java21Highlights)
                {
                    if (!MatchesKeyword(h.Title, h.Detail, "java 21", "亮點")) continue;
                    _root.Children.Add(BuildCalloutCard(
                        "✨ Java 21 現代語法亮點：" + h.Title,
                        h.Detail,
                        Theme.Primary,
                        Theme.BrushHex("#38BDF8", 22),
                        Theme.SkyLight));
                    _visibleCardCount++;
                }
            }

            // 2. Beginner Pitfalls
            if (showOverview && analysis.Pitfalls != null)
            {
                foreach (var p in analysis.Pitfalls)
                {
                    if (!MatchesKeyword(p.Title, p.Detail, "地雷", "注意")) continue;
                    _root.Children.Add(BuildCalloutCard(
                        "⚠️ 新手常見地雷偵測：" + p.Title,
                        p.Detail,
                        Theme.Rose,
                        Theme.BrushHex("#FB7185", 24),
                        Theme.RosePale));
                    _visibleCardCount++;
                }
            }

            // 3. Logical Code Sections
            if (showOverview && analysis.CodeSections != null && analysis.CodeSections.Count > 0)
            {
                var matchedSections = new List<CodeSection>();
                foreach (var sec in analysis.CodeSections)
                {
                    string lnTag = "line " + sec.StartLine + " 第 " + sec.StartLine + " 行";
                    if (MatchesKeyword(sec.Badge, sec.Title, sec.Purpose, sec.DeepAnalysis, sec.DesignWhy, lnTag))
                    {
                        matchedSections.Add(sec);
                    }
                }
                if (matchedSections.Count > 0)
                {
                    _root.Children.Add(BuildGroupHeader(string.Format("🧩 分段深度架構解析（{0} 段）", matchedSections.Count)));
                    foreach (var sec in matchedSections)
                    {
                        _root.Children.Add(BuildSectionCard(sec));
                        _visibleCardCount++;
                    }
                }
            }

            // 4. Line-by-Line Explanations
            if (showLines && analysis.LineExplanations != null && analysis.LineExplanations.Count > 0)
            {
                var matchedLines = new List<LineExplanation>();
                foreach (var le in analysis.LineExplanations)
                {
                    string lnTag = "line " + le.LineNo + " 第 " + le.LineNo + " 行 " + le.LineNo.ToString(CultureInfo.InvariantCulture);
                    if (MatchesKeyword(le.Code, le.BeginnerExplain, le.UnderTheHood, le.Analogy, le.Category, Theme.GetCategoryLabel(le.Category), lnTag))
                    {
                        matchedLines.Add(le);
                    }
                }
                if (matchedLines.Count > 0)
                {
                    _root.Children.Add(BuildGroupHeader(string.Format("🔍 逐行超白話詳解（{0} 行・點擊卡片即可同步定位左側程式碼）", matchedLines.Count)));
                    foreach (var le in matchedLines)
                    {
                        var card = BuildLineCard(le);
                        _lineCardMap[le.LineNo] = card;
                        _root.Children.Add(card);
                        _visibleCardCount++;
                    }
                }
            }

            if (_visibleCardCount == 0)
            {
                _root.Children.Add(new TextBlock
                {
                    Text = string.Format("找不到符合「{0}」的解析卡片，請清除搜尋字詞或切換檢視模式。", _keyword),
                    Foreground = Theme.TextMuted,
                    FontFamily = Theme.SansFont,
                    FontSize = 13,
                    Margin = new Thickness(12, 28, 12, 12),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
            }

            _countLabel.Text = string.Format("顯示 {0} 張卡片", _visibleCardCount);
            if (_selectedLine > 0) HighlightLine(_selectedLine, false);
        }

        public void HighlightLine(int lineNo, bool bringIntoView = false)
        {
            Border prev;
            if (_selectedLine > 0 && _lineCardMap.TryGetValue(_selectedLine, out prev))
            {
                prev.BorderBrush = Theme.Border;
                prev.Background = Theme.PanelAltBg;
            }
            _selectedLine = lineNo;
            Border cur;
            if (_lineCardMap.TryGetValue(lineNo, out cur))
            {
                cur.BorderBrush = Theme.Primary;
                cur.Background = Theme.BrushHex("#172C49");
                if (bringIntoView) cur.BringIntoView();
            }
        }

        private UIElement BuildGroupHeader(string text)
        {
            return new Border
            {
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(0, 10, 0, 6),
                Margin = new Thickness(0, 2, 0, 10),
                Child = new TextBlock
                {
                    Text = text,
                    FontFamily = Theme.SansFont,
                    FontSize = 13.5,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = Theme.BrushHex("#E0F2FE")
                }
            };
        }

        private UIElement BuildCalloutCard(string title, string detail, Brush accent, Brush bg, Brush titleFg)
        {
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = Theme.SansFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = titleFg,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4)
            });
            stack.Children.Add(Theme.CreateRichText(detail, 12.5, Theme.TextSub));

            return new Border
            {
                Background = bg,
                BorderBrush = accent,
                BorderThickness = new Thickness(4, 1, 1, 1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(13, 10, 13, 10),
                Margin = new Thickness(0, 0, 0, 9),
                Child = stack
            };
        }

        private UIElement BuildSectionCard(CodeSection sec)
        {
            var stack = new StackPanel();

            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var badge = Theme.CreateChip(sec.Badge, Theme.BrushHex("#818CF8", 56), Theme.IndigoPale, null, 11);
            DockPanel.SetDock(badge, Dock.Left);
            head.Children.Add(badge);

            var range = new Border
            {
                Background = Theme.BrushHex("#38BDF8", 34),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2, 8, 2),
                HorizontalAlignment = HorizontalAlignment.Right,
                Child = new TextBlock
                {
                    Text = string.Format("第 {0} ~ {1} 行（共 {2} 條核心敘述）", sec.StartLine, sec.EndLine, sec.LineNos.Count),
                    FontFamily = Theme.MonoFont,
                    FontSize = 11,
                    Foreground = Theme.Primary
                }
            };
            DockPanel.SetDock(range, Dock.Right);
            head.Children.Add(range);
            stack.Children.Add(head);

            stack.Children.Add(new TextBlock
            {
                Text = sec.Title,
                FontFamily = Theme.SansFont,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextBright,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });

            stack.Children.Add(Theme.CreateRichText("**🎯 本段目的：**" + sec.Purpose, 12.6, Theme.TextSub));

            var deepTb = Theme.CreateRichText("**🔬 深入運作分析：**" + sec.DeepAnalysis, 12.6, Theme.TextSub);
            deepTb.Margin = new Thickness(0, 5, 0, 0);
            stack.Children.Add(deepTb);

            var whyBox = new Border
            {
                Background = Theme.BrushHex("#34D399", 24),
                BorderBrush = Theme.BrushHex("#34D399", 68),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 8, 0, 0),
                Child = Theme.CreateRichText("💎 **設計思維與重點 (Why)：**" + sec.DesignWhy, 12.2, Theme.GreenPale)
            };
            stack.Children.Add(whyBox);

            var card = new Border
            {
                Background = Theme.CreateGradient("#1B263D", "#121B2E"),
                BorderBrush = Theme.Indigo,
                BorderThickness = new Thickness(4, 1, 1, 1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = Cursors.Hand,
                ToolTip = "點擊可跳轉至第 " + sec.StartLine + " 行並同步高亮程式碼",
                Child = stack
            };
            card.MouseEnter += (s, e) => { card.BorderBrush = Theme.Primary; };
            card.MouseLeave += (s, e) => { card.BorderBrush = Theme.Indigo; };
            int startLine = sec.StartLine;
            card.MouseLeftButtonDown += (s, e) =>
            {
                HighlightLine(startLine, true);
                if (LineSelected != null) LineSelected(startLine);
            };
            return card;
        }

        private Border BuildLineCard(LineExplanation item)
        {
            var stack = new StackPanel();

            // Header: Line badge + Code + Category pill
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var lnBadge = new Border
            {
                Background = Theme.TopbarBg,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = "Line " + item.LineNo,
                    FontFamily = Theme.MonoFont,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = Theme.Primary
                }
            };
            DockPanel.SetDock(lnBadge, Dock.Left);
            head.Children.Add(lnBadge);

            var catPill = Theme.CreateChip(Theme.GetCategoryLabel(item.Category), Theme.BrushHex("#A78BFA", 44), Theme.PurplePale, null, 10.5);
            catPill.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(catPill, Dock.Right);
            head.Children.Add(catPill);

            head.Children.Add(new TextBlock
            {
                Text = item.Code.Trim(),
                FontFamily = Theme.MonoFont,
                FontSize = 12.5,
                Foreground = Theme.TextBright,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            });
            stack.Children.Add(head);

            // Beginner Explanation
            var expTb = Theme.CreateRichText(item.BeginnerExplain, 13, Theme.Text);
            expTb.Margin = new Thickness(0, 2, 0, 6);
            stack.Children.Add(expTb);

            // Syntax Breakdown
            if (item.SyntaxBreakdown != null && item.SyntaxBreakdown.Count > 0)
            {
                var synStack = new StackPanel();
                synStack.Children.Add(new TextBlock
                {
                    Text = "🧱 語法積木逐一拆解",
                    FontFamily = Theme.SansFont,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = Theme.BrushHex("#93C5FD"),
                    Margin = new Thickness(0, 0, 0, 5)
                });
                foreach (var tok in item.SyntaxBreakdown)
                {
                    var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
                    row.Children.Add(new Border
                    {
                        Background = Theme.BrushHex("#38BDF8", 32),
                        CornerRadius = new CornerRadius(5),
                        Padding = new Thickness(6, 1, 6, 1),
                        Margin = new Thickness(0, 0, 6, 2),
                        Child = new TextBlock { Text = tok.Token, FontFamily = Theme.MonoFont, FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = Theme.Primary }
                    });
                    row.Children.Add(new Border
                    {
                        Background = Theme.BrushHex("#FBBF24", 32),
                        CornerRadius = new CornerRadius(5),
                        Padding = new Thickness(6, 1, 6, 1),
                        Margin = new Thickness(0, 0, 6, 2),
                        Child = new TextBlock { Text = tok.Role, FontFamily = Theme.SansFont, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Theme.AmberPale }
                    });
                    var detTb = Theme.CreateRichText(tok.Detail, 12, Theme.TextSub);
                    detTb.VerticalAlignment = VerticalAlignment.Center;
                    row.Children.Add(detTb);
                    synStack.Children.Add(row);
                }

                stack.Children.Add(new Border
                {
                    Background = Theme.BrushHex("#0A0F1D", 205),
                    BorderBrush = Theme.BrushHex("#334155"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 7, 10, 5),
                    Margin = new Thickness(0, 2, 0, 6),
                    Child = synStack
                });
            }

            // Under the Hood
            if (!string.IsNullOrWhiteSpace(item.UnderTheHood))
            {
                stack.Children.Add(new Border
                {
                    Background = Theme.BrushHex("#0EA5E9", 24),
                    BorderBrush = Theme.Primary,
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 2, 0, 6),
                    Child = Theme.CreateRichText("⚙️ **JVM / 記憶體底層觀點：**" + item.UnderTheHood, 12.2, Theme.SkyPale)
                });
            }

            // Analogy
            if (!string.IsNullOrWhiteSpace(item.Analogy))
            {
                stack.Children.Add(new Border
                {
                    Background = Theme.BrushHex("#FBBF24", 22),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 2, 0, 0),
                    Child = Theme.CreateRichText("💡 **生活比喻：**" + item.Analogy, 12.2, Theme.AmberPale)
                });
            }

            int ln = item.LineNo;
            var card = new Border
            {
                Background = Theme.PanelAltBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = Cursors.Hand,
                ToolTip = "點擊即可同步追蹤左側第 " + ln + " 行程式碼",
                Child = stack
            };
            card.MouseEnter += (s, e) =>
            {
                if (_selectedLine != ln) card.BorderBrush = Theme.BorderHi;
            };
            card.MouseLeave += (s, e) =>
            {
                if (_selectedLine != ln) card.BorderBrush = Theme.Border;
            };
            card.MouseLeftButtonDown += (s, e) =>
            {
                HighlightLine(ln, false);
                if (LineSelected != null) LineSelected(ln);
            };
            return card;
        }
    }
}
