using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Java21VisualTutorWpf.Engine;
using Java21VisualTutorWpf.Models;
using Microsoft.Win32;

namespace Java21VisualTutorWpf.UI
{
    /// <summary>
    /// TAB 4: Complete Native WPF UML 2.5 Modeling Suite (Class / Use Case / Sequence / Activity).
    /// Renders crisp vector diagrams on WPF Canvas, supports ScaleTransform LayoutTransform zoom,
    /// interactive member/node line synchronization, structured specification tables, and SVG export.
    /// </summary>
    public sealed class UmlDiagramView : ScrollViewer
    {
        private readonly Button _btnClass;
        private readonly Button _btnUseCase;
        private readonly Button _btnSequence;
        private readonly Button _btnActivity;
        private readonly Button _btnToggleLegend;
        private readonly TextBlock _zoomLabel;
        private readonly Border _legendContainer;
        private readonly WrapPanel _legendBar;
        private readonly Border _detailBar;
        private readonly TextBlock _detailText;
        private readonly Canvas _canvas;
        private readonly ScaleTransform _zoomTransform;
        private readonly StackPanel _reportPanel;

        private UmlSuite _uml;
        private string _analysisTitle = "Java21";
        private string _activeMode = "class";
        private double _zoom = 1.0;
        private bool _showLegend = true;

        public event Action<int> LineSelected;
        public event Action<string> ToastRequested;

        public string ActiveMode { get { return _activeMode; } }

        public UmlDiagramView()
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            Padding = new Thickness(0, 0, 4, 16);

            var root = new StackPanel { Orientation = Orientation.Vertical };
            Content = root;

            // Compact Single-Row Toolbar (fits all 4 UML modes + Zoom + Legend toggle + Export SVG cleanly!)
            var toolGrid = new DockPanel();
            var subTabs = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            _btnClass = Theme.CreateButton("📦 類別圖", "tab_active", true);
            _btnUseCase = Theme.CreateButton("👤 使用案例", "tab", true);
            _btnSequence = Theme.CreateButton("⏱️ 循序圖", "tab", true);
            _btnActivity = Theme.CreateButton("🔀 活動圖", "tab", true);
            foreach (var b in new[] { _btnClass, _btnUseCase, _btnSequence, _btnActivity })
            {
                b.Padding = new Thickness(9, 4, 9, 4);
                b.Margin = new Thickness(0, 0, 5, 2);
                subTabs.Children.Add(b);
            }

            var rightTools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var btnZoomOut = Theme.CreateButton("－", "ghost", true);
            btnZoomOut.Padding = new Thickness(7, 4, 7, 4);
            _zoomLabel = new TextBlock
            {
                Text = "100%",
                FontFamily = Theme.MonoFont,
                FontSize = 11.2,
                Foreground = Theme.Primary,
                MinWidth = 40,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "點擊還原 100% 縮放"
            };
            _zoomLabel.MouseLeftButtonDown += (s, e) => { _zoom = 1.0; ApplyZoom(); };
            var btnZoomIn = Theme.CreateButton("＋", "ghost", true);
            btnZoomIn.Padding = new Thickness(7, 4, 7, 4);
            _btnToggleLegend = Theme.CreateButton("圖例 ▴", "ghost", true);
            _btnToggleLegend.Padding = new Thickness(8, 4, 8, 4);
            _btnToggleLegend.Margin = new Thickness(5, 0, 5, 0);
            _btnToggleLegend.ToolTip = "展開或收合 UML 圖例說明列，釋放更多繪圖視窗空間";
            var btnExport = Theme.CreateButton("⬇ SVG", "secondary", true);
            btnExport.Padding = new Thickness(9, 4, 9, 4);
            btnExport.ToolTip = "匯出高解析度標準向量 SVG 檔案";

            rightTools.Children.Add(btnZoomOut);
            rightTools.Children.Add(_zoomLabel);
            rightTools.Children.Add(btnZoomIn);
            rightTools.Children.Add(_btnToggleLegend);
            rightTools.Children.Add(btnExport);
            DockPanel.SetDock(rightTools, Dock.Right);
            toolGrid.Children.Add(rightTools);
            toolGrid.Children.Add(subTabs);

            root.Children.Add(new Border
            {
                Background = Theme.TopbarBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(9, 6, 9, 4),
                Margin = new Thickness(0, 0, 0, 8),
                Child = toolGrid
            });

            // Collapsible Legend Bar
            _legendBar = new WrapPanel();
            _legendContainer = new Border
            {
                Background = Theme.BrushHex("#0F172A", 190),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 5, 10, 1),
                Margin = new Thickness(0, 0, 0, 8),
                Child = _legendBar
            };
            root.Children.Add(_legendContainer);

            // Detail Bar
            _detailText = Theme.CreateRichText("", 12.6, Theme.Text);
            _detailBar = new Border
            {
                Background = Theme.BrushHex("#38BDF8", 32),
                BorderBrush = Theme.BrushHex("#38BDF8", 110),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 8),
                Visibility = Visibility.Collapsed,
                Child = _detailText
            };
            root.Children.Add(_detailBar);

            // Vector Canvas Stage with LayoutTransform Zoom (no clipping or overlap!)
            _zoomTransform = new ScaleTransform(1.0, 1.0);
            _canvas = new Canvas { Background = Theme.StageBg, LayoutTransform = _zoomTransform };
            var stageScroller = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MinHeight = 380,
                MaxHeight = 560,
                Background = Theme.StageBg,
                Content = new Border { Padding = new Thickness(10), Child = _canvas }
            };
            root.Children.Add(new Border
            {
                Background = Theme.StageBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 0, 0, 14),
                Child = stageScroller
            });

            // Insights & Structured Spec Tables Report
            _reportPanel = new StackPanel { Orientation = Orientation.Vertical };
            root.Children.Add(_reportPanel);

            // Events
            _btnClass.Click += (s, e) => SwitchMode("class");
            _btnUseCase.Click += (s, e) => SwitchMode("usecase");
            _btnSequence.Click += (s, e) => SwitchMode("sequence");
            _btnActivity.Click += (s, e) => SwitchMode("activity");
            btnZoomIn.Click += (s, e) => { _zoom = Math.Min(1.8, Math.Round(_zoom + 0.15, 2)); ApplyZoom(); };
            btnZoomOut.Click += (s, e) => { _zoom = Math.Max(0.55, Math.Round(_zoom - 0.15, 2)); ApplyZoom(); };
            _btnToggleLegend.Click += (s, e) =>
            {
                _showLegend = !_showLegend;
                _legendContainer.Visibility = _showLegend ? Visibility.Visible : Visibility.Collapsed;
                _btnToggleLegend.Content = _showLegend ? "圖例 ▴" : "圖例 ▾";
            };
            btnExport.Click += (s, e) => ExportSvgInteractive();
        }

        public void Render(UmlSuite uml, string title = "Java21")
        {
            _uml = uml;
            _analysisTitle = string.IsNullOrWhiteSpace(title) ? "Java21" : title;
            RenderCurrentMode();
        }

        public void SwitchMode(string mode)
        {
            _activeMode = mode;
            _zoom = 1.0;
            ApplyZoom();
            RenderCurrentMode();
        }

        private void ApplyZoom()
        {
            _zoomTransform.ScaleX = _zoom;
            _zoomTransform.ScaleY = _zoom;
            _zoomLabel.Text = Math.Round(_zoom * 100) + "%";
        }

        private void ShowDetail(int? lineNo, string title, string body)
        {
            if (lineNo.HasValue && lineNo.Value > 0 && LineSelected != null)
            {
                LineSelected(lineNo.Value);
            }
            string lnStr = (lineNo.HasValue && lineNo.Value > 0) ? ("（對應第 " + lineNo.Value + " 行）") : "";
            Theme.SetRichText(_detailText, "**" + title + "**" + lnStr + "：" + body, Theme.Text);
            _detailBar.Visibility = Visibility.Visible;
        }

        private void SetLegend(params string[] items)
        {
            _legendBar.Children.Clear();
            foreach (string it in items)
            {
                _legendBar.Children.Add(new Border
                {
                    Background = Theme.BrushHex("#1E293B", 220),
                    BorderBrush = Theme.BrushHex("#334155"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 2, 8, 2),
                    Margin = new Thickness(0, 0, 7, 4),
                    Child = new TextBlock { Text = it, FontFamily = Theme.SansFont, FontSize = 11.5, Foreground = Theme.TextSub }
                });
            }
        }

        private void RenderCurrentMode()
        {
            Theme.SetTabButtonState(_btnClass, _activeMode == "class");
            Theme.SetTabButtonState(_btnUseCase, _activeMode == "usecase");
            Theme.SetTabButtonState(_btnSequence, _activeMode == "sequence");
            Theme.SetTabButtonState(_btnActivity, _activeMode == "activity");

            _canvas.Children.Clear();
            _reportPanel.Children.Clear();
            _detailBar.Visibility = Visibility.Collapsed;

            if (_uml == null)
            {
                _canvas.Width = 600;
                _canvas.Height = 200;
                var msg = new TextBlock { Text = "請先解析一段 Java 程式碼以產生 UML 2.5 四大建模圖表。", Foreground = Theme.TextMuted, FontSize = 13 };
                Canvas.SetLeft(msg, 120);
                Canvas.SetTop(msg, 85);
                _canvas.Children.Add(msg);
                return;
            }

            if (_activeMode == "class") RenderClassDiagram(_uml.ClassDiagram);
            else if (_activeMode == "usecase") RenderUseCaseDiagram(_uml.UseCaseDiagram);
            else if (_activeMode == "sequence") RenderSequenceDiagram(_uml.SequenceDiagram);
            else if (_activeMode == "activity") RenderActivityDiagram(_uml.ActivityDiagram);
        }

        private void ExportSvgInteractive()
        {
            if (_uml == null)
            {
                if (ToastRequested != null) ToastRequested("目前沒有可匯出的 UML 圖檔");
                return;
            }
            string safeTitle = Regex.Replace(_analysisTitle, @"[^\w\u4e00-\u9fff-]+", "_");
            var dlg = new SaveFileDialog
            {
                Title = "匯出 UML 2.5 向量 SVG 圖檔",
                Filter = "SVG 向量圖檔 (*.svg)|*.svg",
                FileName = safeTitle + "_UML_" + _activeMode + ".svg"
            };
            if (dlg.ShowDialog() == true)
            {
                string svg = UmlSvgExporter.ExportSvg(_uml, _activeMode);
                File.WriteAllText(dlg.FileName, svg, new UTF8Encoding(false));
                if (ToastRequested != null) ToastRequested("✅ 已匯出 UML " + _activeMode + " 向量圖檔：" + System.IO.Path.GetFileName(dlg.FileName));
            }
        }

        // ---------------- 4A. UML Class Diagram ----------------

        private sealed class BoxPos { public double X, Y, W, H; public UmlClassInfo Cls; }

        private static Tuple<Point, Point> BoxAnchor(BoxPos a, BoxPos b)
        {
            double cx1 = a.X + a.W / 2.0, cy1 = a.Y + a.H / 2.0;
            double cx2 = b.X + b.W / 2.0, cy2 = b.Y + b.H / 2.0;
            double dx = cx2 - cx1, dy = cy2 - cy1;

            Func<BoxPos, double, double, Point> edge = (box, vx, vy) =>
            {
                double cx = box.X + box.W / 2.0, cy = box.Y + box.H / 2.0;
                if (Math.Abs(vx) < 0.01 && Math.Abs(vy) < 0.01) return new Point(cx, cy);
                double sx = Math.Abs(vx) > 0.01 ? (box.W / 2.0) / Math.Abs(vx) : 1e9;
                double sy = Math.Abs(vy) > 0.01 ? (box.H / 2.0) / Math.Abs(vy) : 1e9;
                double t = Math.Min(sx, sy);
                return new Point(cx + vx * t, cy + vy * t);
            };
            return Tuple.Create(edge(a, dx, dy), edge(b, -dx, -dy));
        }

        private void RenderClassDiagram(UmlClassDiagram data)
        {
            SetLegend("+ Public", "- Private", "# Protected", "~ Package", "/ Derived 推導屬性", "底線 Static 靜態", "斜體 Abstract 抽象", "──▷ 繼承", "- -▷ 實作", "◆── 組合", "◇── 聚合", "──> 關聯", "- - -> 依賴");
            if (data == null || data.Classes.Count == 0)
            {
                _canvas.Width = 560; _canvas.Height = 160;
                var t = new TextBlock { Text = "此程式碼片段未包含類別／介面／Record 宣告。", Foreground = Theme.TextMuted };
                Canvas.SetLeft(t, 140); Canvas.SetTop(t, 70);
                _canvas.Children.Add(t);
                return;
            }

            var declared = data.Classes.Where(c => !c.IsExternal).ToList();
            var external = data.Classes.Where(c => c.IsExternal).ToList();
            var ordered = declared.Concat(external).ToList();

            bool isSingle = ordered.Count == 1;
            int cols = isSingle ? 1 : Math.Min(3, Math.Max(2, (int)Math.Ceiling(Math.Sqrt(ordered.Count))));
            double gapX = 56;
            var positions = new Dictionary<string, BoxPos>();

            double curY = 20, maxTotalW = 640;
            for (int rStart = 0; rStart < ordered.Count; rStart += cols)
            {
                var rowItems = ordered.Skip(rStart).Take(cols).ToList();
                double curX = isSingle ? 14 : 24;
                double maxRowH = 120;
                foreach (var cls in rowItems)
                {
                    double w;
                    if (cls.IsExternal) w = 250;
                    else
                    {
                        int maxLen = Math.Max(24, cls.Name.Length);
                        foreach (var a in cls.Attributes) maxLen = Math.Max(maxLen, a.Length);
                        foreach (var o in cls.Operations) maxLen = Math.Max(maxLen, o.Length);
                        double minW = isSingle ? 500 : 285;
                        double maxW = isSingle ? 625 : 410;
                        w = Math.Max(minW, Math.Min(maxW, Math.Round(maxLen * 6.8 + 36)));
                    }
                    int attrCnt = Math.Max(1, cls.AttributeItems.Count);
                    int opCnt = Math.Max(1, cls.OperationItems.Count);
                    double h = cls.IsExternal ? 92 : (56 + 22 + attrCnt * 20 + 26 + opCnt * 20 + 18);
                    positions[cls.Name] = new BoxPos { X = curX, Y = curY, W = w, H = h, Cls = cls };
                    curX += w + gapX;
                    maxRowH = Math.Max(maxRowH, h);
                }
                maxTotalW = Math.Max(maxTotalW, curX - gapX + 44);
                curY += maxRowH + 64;
            }

            _canvas.Width = maxTotalW;
            _canvas.Height = Math.Max(360, curY + 18);

            // Relations
            for (int idx = 0; idx < data.Relations.Count; idx++)
            {
                var r = data.Relations[idx];
                BoxPos a, b;
                if (!positions.TryGetValue(r.From, out a) || !positions.TryGetValue(r.To, out b)) continue;
                var pts = BoxAnchor(a, b);
                Point p1 = pts.Item1, p2 = pts.Item2;
                double mx = (p1.X + p2.X) / 2.0, my = (p1.Y + p2.Y) / 2.0;
                double off = ((idx % 3) - 1) * 18;
                Point ctrl = new Point(mx + off, my - 12 + off * 0.4);

                Brush stroke = Theme.Primary;
                DoubleCollection dash = null;
                if (r.Kind == "generalization") { stroke = Theme.BrushHex("#60A5FA"); }
                else if (r.Kind == "realization") { stroke = Theme.Green; dash = new DoubleCollection { 6, 4 }; }
                else if (r.Kind == "permits") { stroke = Theme.Amber; dash = new DoubleCollection { 6, 4 }; }
                else if (r.Kind == "composition") { stroke = Theme.Cyan; }
                else if (r.Kind == "aggregation") { stroke = Theme.Purple; }
                else if (r.Kind == "dependency") { stroke = Theme.TextMuted; dash = new DoubleCollection { 5, 4 }; }

                var fig = new PathFigure { StartPoint = p1 };
                fig.Segments.Add(new QuadraticBezierSegment(ctrl, p2, true));
                var geo = new PathGeometry();
                geo.Figures.Add(fig);
                var path = new System.Windows.Shapes.Path { Data = geo, Stroke = stroke, StrokeThickness = 2 };
                if (dash != null) path.StrokeDashArray = dash;
                _canvas.Children.Add(path);

                // End marker
                if (r.Kind == "generalization" || r.Kind == "realization")
                    DrawHollowTriangle(_canvas, ctrl, p2, stroke);
                else
                    DrawOpenArrow(_canvas, ctrl, p2, stroke);

                // Start diamond marker for composition/aggregation
                if (r.Kind == "composition") DrawDiamond(_canvas, ctrl, p1, stroke, stroke);
                else if (r.Kind == "aggregation") DrawDiamond(_canvas, ctrl, p1, Theme.StageBg, stroke);

                // Relation label pill
                var lblBd = new Border
                {
                    Background = Theme.BrushHex("#0A1020", 230),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 1, 5, 1),
                    Child = new TextBlock
                    {
                        Text = string.IsNullOrEmpty(r.Label) ? r.Kind : r.Label,
                        Foreground = stroke,
                        FontFamily = Theme.SansFont,
                        FontSize = 10.5,
                        FontWeight = FontWeights.Bold
                    }
                };
                Canvas.SetLeft(lblBd, ctrl.X - 38);
                Canvas.SetTop(lblBd, ctrl.Y - 10);
                _canvas.Children.Add(lblBd);
            }

            // Class Boxes (3-Compartment Standard UML)
            foreach (var pos in positions.Values)
            {
                var cls = pos.Cls;
                bool isExt = cls.IsExternal;
                bool isRec = cls.Kind == "record";
                bool isSealed = cls.Kind.Contains("sealed");
                Brush hdrFill = isExt ? Theme.BrushHex("#1E293B") : (isRec ? Theme.BrushHex("#0E7490") : (isSealed ? Theme.BrushHex("#6D28D9") : Theme.BrushHex("#1D4ED8")));
                Brush borderCol = isExt ? Theme.BrushHex("#64748B") : (isRec ? Theme.Cyan : (isSealed ? Theme.BrushHex("#C084FC") : Theme.BrushHex("#60A5FA")));

                var boxStack = new StackPanel();
                string pkgLine = !string.IsNullOrEmpty(cls.Package) ? ("package " + cls.Package + " · ") : "";

                // Header compartment
                var hdrStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                hdrStack.Children.Add(new TextBlock
                {
                    Text = pkgLine + "«" + cls.Stereotype + "»",
                    Foreground = Theme.BrushHex("#E0F2FE"),
                    FontFamily = Theme.SansFont,
                    FontSize = 10.5,
                    TextAlignment = TextAlignment.Center
                });
                hdrStack.Children.Add(new TextBlock
                {
                    Text = cls.Name,
                    Foreground = Brushes.White,
                    FontFamily = Theme.SansFont,
                    FontSize = 15,
                    FontWeight = FontWeights.ExtraBold,
                    FontStyle = cls.IsAbstract ? FontStyles.Italic : FontStyles.Normal,
                    TextAlignment = TextAlignment.Center
                });
                var hdrBorder = new Border
                {
                    Background = hdrFill,
                    CornerRadius = new CornerRadius(7, 7, 0, 0),
                    Padding = new Thickness(8, 6, 8, 6),
                    Cursor = Cursors.Hand,
                    Child = hdrStack
                };
                var capturedCls = cls;
                hdrBorder.MouseLeftButtonDown += (s, e) =>
                {
                    ShowDetail(capturedCls.IsExternal ? (int?)null : capturedCls.LineNo,
                        "UML 類別 «" + capturedCls.Stereotype + "» " + capturedCls.Name,
                        capturedCls.Summary + "｜屬性 " + capturedCls.Attributes.Count + " 個、建構子與方法 " + capturedCls.Operations.Count + " 個");
                };
                boxStack.Children.Add(hdrBorder);

                if (isExt)
                {
                    boxStack.Children.Add(new TextBlock
                    {
                        Text = Java21DeepExplainer.Trunc(cls.Summary, 34),
                        Foreground = Theme.TextMuted,
                        FontFamily = Theme.SansFont,
                        FontSize = 11,
                        TextAlignment = TextAlignment.Center,
                        Margin = new Thickness(8, 10, 8, 10)
                    });
                }
                else
                {
                    // Compartment 2: Attributes
                    var attrStack = new StackPanel { Margin = new Thickness(10, 4, 10, 6) };
                    attrStack.Children.Add(new TextBlock
                    {
                        Text = "Attributes 屬性 (" + cls.AttributeItems.Count + ")",
                        Foreground = Theme.BrushHex("#64748B"),
                        FontSize = 9.5,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                    if (cls.AttributeItems.Count == 0)
                    {
                        attrStack.Children.Add(new TextBlock { Text = "(無成員屬性)", FontFamily = Theme.MonoFont, FontSize = 11, Foreground = Theme.BrushHex("#64748B") });
                    }
                    else
                    {
                        foreach (var a in cls.AttributeItems)
                        {
                            var aTb = new TextBlock
                            {
                                Text = a.Display,
                                FontFamily = Theme.MonoFont,
                                FontSize = 11.5,
                                Foreground = a.IsDerived ? Theme.Primary : Theme.Text,
                                TextDecorations = a.IsStatic ? TextDecorations.Underline : null,
                                TextTrimming = TextTrimming.CharacterEllipsis,
                                Cursor = Cursors.Hand,
                                Margin = new Thickness(0, 1, 0, 1)
                            };
                            var capA = a;
                            aTb.MouseLeftButtonDown += (s, ev) =>
                            {
                                ev.Handled = true;
                                ShowDetail(capA.LineNo, "UML 屬性成員", "`" + capA.Display + "`" + (capA.IsDerived ? "（`/` 衍生推導屬性）" : ""));
                            };
                            attrStack.Children.Add(aTb);
                        }
                    }
                    boxStack.Children.Add(attrStack);

                    // Divider
                    boxStack.Children.Add(new Border { Height = 1.2, Background = Theme.BorderHi, Margin = new Thickness(6, 0, 6, 0) });

                    // Compartment 3: Operations
                    var opStack = new StackPanel { Margin = new Thickness(10, 4, 10, 8) };
                    opStack.Children.Add(new TextBlock
                    {
                        Text = "Methods 建構子與方法 (" + cls.OperationItems.Count + ")",
                        Foreground = Theme.BrushHex("#64748B"),
                        FontSize = 9.5,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                    if (cls.OperationItems.Count == 0)
                    {
                        opStack.Children.Add(new TextBlock { Text = "(無方法)", FontFamily = Theme.MonoFont, FontSize = 11, Foreground = Theme.BrushHex("#64748B") });
                    }
                    else
                    {
                        foreach (var o in cls.OperationItems)
                        {
                            Brush col = o.Kind == "constructor" ? Theme.AmberPale : (o.Vis == "-" ? Theme.RosePale : Theme.BrushHex("#93C5FD"));
                            var oTb = new TextBlock
                            {
                                Text = o.Display,
                                FontFamily = Theme.MonoFont,
                                FontSize = 11.5,
                                Foreground = col,
                                TextDecorations = o.IsStatic ? TextDecorations.Underline : null,
                                FontStyle = o.IsAbstract ? FontStyles.Italic : FontStyles.Normal,
                                TextTrimming = TextTrimming.CharacterEllipsis,
                                Cursor = Cursors.Hand,
                                Margin = new Thickness(0, 1, 0, 1)
                            };
                            var capO = o;
                            oTb.MouseLeftButtonDown += (s, ev) =>
                            {
                                ev.Handled = true;
                                ShowDetail(capO.LineNo, "UML 方法／建構子成員", "`" + capO.Display + "`");
                            };
                            opStack.Children.Add(oTb);
                        }
                    }
                    boxStack.Children.Add(opStack);
                }

                var card = new Border
                {
                    Width = pos.W,
                    MinHeight = pos.H,
                    Background = Theme.BrushHex("#131C31"),
                    BorderBrush = borderCol,
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(9),
                    Child = boxStack
                };
                Canvas.SetLeft(card, pos.X);
                Canvas.SetTop(card, pos.Y);
                _canvas.Children.Add(card);
            }

            // Insights & Tables
            AddInsightsBlock(data.Insights);
            if (data.Relations.Count > 0)
            {
                var relRows = data.Relations.Select(r => Tuple.Create<int?, string[]>(null, new[]
                {
                    r.From, r.Kind, r.To, (string.IsNullOrEmpty(r.Label) ? "—" : r.Label) + (!string.IsNullOrEmpty(r.MultTo) ? "（多重性 " + r.MultTo + "）" : "")
                })).ToList();
                AddSpecTable("UML 類別關係總覽", new[] { "來源類別", "UML 關係種類", "目標類別", "角色 / 多重性" }, relRows);
            }
            foreach (var c in declared)
            {
                var rows = new List<Tuple<int?, string[]>>();
                foreach (var a in c.AttributeItems)
                {
                    rows.Add(Tuple.Create<int?, string[]>(a.LineNo, new[]
                    {
                        "欄位",
                        a.Vis + (a.IsDerived ? " / Derived" : "") + (a.IsStatic ? " static" : ""),
                        a.Display,
                        (a.IsDerived ? "推導計算屬性（由類別內部運算方法自動計算產生，外部唯讀）" : "核心輸入狀態欄位（封裝於物件內部）") + " · Line " + a.LineNo
                    }));
                }
                foreach (var o in c.OperationItems.Where(x => x.Kind == "constructor"))
                {
                    rows.Add(Tuple.Create<int?, string[]>(o.LineNo, new[]
                    {
                        "建構子", o.Vis + " «constructor»", o.Display, "物件實體化入口（初始化核心狀態並啟動計算） · Line " + o.LineNo
                    }));
                }
                foreach (var o in c.OperationItems.Where(x => x.Kind != "constructor"))
                {
                    string role = o.Kind == "getter" ? "唯讀取值器 (Getter)" : (o.Kind == "setter" ? "條件驗證設值器 (Setter)" : (o.Vis == "-" ? "私有內部輔助方法 (Private Helper)" : "公開核心業務／報表方法"));
                    rows.Add(Tuple.Create<int?, string[]>(o.LineNo, new[]
                    {
                        "方法", o.Vis + (o.IsStatic ? " static" : ""), o.Display, role + " · Line " + o.LineNo
                    }));
                }
                string fullName = (!string.IsNullOrEmpty(c.Package) ? c.Package + "." : "") + c.Name;
                int ctorCnt = c.OperationItems.Count(x => x.Kind == "constructor");
                int mCnt = c.OperationItems.Count(x => x.Kind != "constructor");
                AddSpecTable("📋 " + fullName + " — 欄位 (" + c.AttributeItems.Count + ")・建構子 (" + ctorCnt + ")・方法 (" + mCnt + ") 完整清冊",
                    new[] { "分類", "可見性 / 修飾", "UML 標準簽章", "設計角色說明" }, rows);
            }
        }

        // ---------------- 4B. UML Use Case Diagram ----------------

        private void RenderUseCaseDiagram(UmlUseCaseDiagram data)
        {
            SetLegend("🧍 參與者 (Actor)", "⬜ 系統邊界 (System Boundary)", "⬭ 使用案例 (Use Case)", "- - -> «include» 必定包含", "- - -> «extend» 條件／例外擴充");
            if (data == null || data.UseCases.Count == 0) return;

            double totalW = 740, boundaryX = 165, boundaryW = 410, ucRowH = 74;
            double totalH = Math.Max(340, 96 + data.UseCases.Count * ucRowH);
            _canvas.Width = totalW;
            _canvas.Height = totalH;

            // System Boundary Box
            var boundary = new Border
            {
                Width = boundaryW,
                Height = totalH - 36,
                Background = Theme.TopbarBg,
                BorderBrush = Theme.BorderHi,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(14),
                Child = new TextBlock
                {
                    Text = data.SystemName,
                    Foreground = Theme.Primary,
                    FontFamily = Theme.SansFont,
                    FontSize = 13.5,
                    FontWeight = FontWeights.ExtraBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 10, 0, 0)
                }
            };
            Canvas.SetLeft(boundary, boundaryX);
            Canvas.SetTop(boundary, 18);
            _canvas.Children.Add(boundary);

            var posMap = new Dictionary<string, Tuple<double, double, bool, string>>();
            var leftActors = data.Actors.Where(a => a.Side == "left").ToList();
            var rightActors = data.Actors.Where(a => a.Side != "left").ToList();
            for (int i = 0; i < leftActors.Count; i++)
                posMap[leftActors[i].Id] = Tuple.Create(74.0, (totalH / (leftActors.Count + 1)) * (i + 1), true, "left");
            for (int i = 0; i < rightActors.Count; i++)
                posMap[rightActors[i].Id] = Tuple.Create(totalW - 74.0, (totalH / (rightActors.Count + 1)) * (i + 1), true, "right");
            for (int i = 0; i < data.UseCases.Count; i++)
                posMap[data.UseCases[i].Id] = Tuple.Create(boundaryX + boundaryW / 2 - 12, 78.0 + i * ucRowH, false, "");

            // Links
            for (int idx = 0; idx < data.Links.Count; idx++)
            {
                var lk = data.Links[idx];
                Tuple<double, double, bool, string> a, b;
                if (!posMap.TryGetValue(lk.From, out a) || !posMap.TryGetValue(lk.To, out b)) continue;
                if (lk.Kind == "association")
                {
                    double x1 = a.Item3 ? (a.Item4 == "left" ? a.Item1 + 18 : a.Item1 - 18) : (b.Item4 == "right" ? a.Item1 + 148 : a.Item1 - 148);
                    double x2 = b.Item3 ? (b.Item4 == "left" ? b.Item1 + 18 : b.Item1 - 18) : (a.Item4 == "left" ? b.Item1 - 148 : b.Item1 + 148);
                    _canvas.Children.Add(new Line { X1 = x1, Y1 = a.Item2, X2 = x2, Y2 = b.Item2, Stroke = Theme.TextMuted, StrokeThickness = 1.8 });
                }
                else
                {
                    Brush col = lk.Kind == "extend" ? Theme.Rose : Theme.Green;
                    double x1 = a.Item1 + 134, x2 = b.Item1 + 134;
                    double bendX = boundaryX + boundaryW - 14 - (idx % 2) * 14;
                    var fig = new PathFigure { StartPoint = new Point(x1, a.Item2) };
                    fig.Segments.Add(new BezierSegment(new Point(bendX, a.Item2), new Point(bendX, b.Item2), new Point(x2, b.Item2), true));
                    var geo = new PathGeometry();
                    geo.Figures.Add(fig);
                    _canvas.Children.Add(new System.Windows.Shapes.Path { Data = geo, Stroke = col, StrokeThickness = 1.8, StrokeDashArray = new DoubleCollection { 5, 4 } });
                    DrawOpenArrow(_canvas, new Point(bendX, b.Item2), new Point(x2, b.Item2), col);
                    var lbl = new TextBlock { Text = lk.Label, Foreground = col, FontSize = 10.5, FontWeight = FontWeights.Bold };
                    Canvas.SetLeft(lbl, bendX - 58);
                    Canvas.SetTop(lbl, (a.Item2 + b.Item2) / 2 - 7);
                    _canvas.Children.Add(lbl);
                }
            }

            // Actors (Vector Stick Figures)
            foreach (var a in data.Actors)
            {
                var p = posMap[a.Id];
                double x = p.Item1, y = p.Item2;
                var head = new Ellipse { Width = 22, Height = 22, Fill = Theme.TopbarBg, Stroke = Theme.Primary, StrokeThickness = 2.2 };
                Canvas.SetLeft(head, x - 11); Canvas.SetTop(head, y - 37);
                _canvas.Children.Add(head);
                _canvas.Children.Add(new Line { X1 = x, Y1 = y - 15, X2 = x, Y2 = y + 12, Stroke = Theme.Primary, StrokeThickness = 2.2 });
                _canvas.Children.Add(new Line { X1 = x - 16, Y1 = y - 4, X2 = x + 16, Y2 = y - 4, Stroke = Theme.Primary, StrokeThickness = 2.2 });
                _canvas.Children.Add(new Line { X1 = x, Y1 = y + 12, X2 = x - 13, Y2 = y + 30, Stroke = Theme.Primary, StrokeThickness = 2.2 });
                _canvas.Children.Add(new Line { X1 = x, Y1 = y + 12, X2 = x + 13, Y2 = y + 30, Stroke = Theme.Primary, StrokeThickness = 2.2 });
                var nameTb = new TextBlock
                {
                    Text = a.Name, Foreground = Theme.Text, FontFamily = Theme.SansFont, FontSize = 11.2,
                    FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, Width = 126
                };
                Canvas.SetLeft(nameTb, x - 63); Canvas.SetTop(nameTb, y + 34);
                _canvas.Children.Add(nameTb);
            }

            // Use Case Ellipses
            foreach (var uc in data.UseCases)
            {
                var p = posMap[uc.Id];
                var oval = new Border
                {
                    Width = 296, Height = 50,
                    Background = Theme.BrushHex("#172554"),
                    BorderBrush = Theme.BrushHex("#60A5FA"),
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(25),
                    Cursor = Cursors.Hand,
                    Child = new TextBlock
                    {
                        Text = Java21DeepExplainer.Trunc(uc.Name, 26),
                        Foreground = Theme.TextBright,
                        FontFamily = Theme.SansFont,
                        FontSize = 12,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Canvas.SetLeft(oval, p.Item1 - 148);
                Canvas.SetTop(oval, p.Item2 - 25);
                var capUc = uc;
                oval.MouseLeftButtonDown += (s, e) =>
                {
                    var sp = data.Specifications.FirstOrDefault(x => x.Id == capUc.Id);
                    if (sp != null) ShowDetail(sp.LineNo, "使用案例：" + sp.Name, sp.MainFlow);
                };
                _canvas.Children.Add(oval);
            }

            AddInsightsBlock(data.Insights);
            var specRows = data.Specifications.Select(sp => Tuple.Create<int?, string[]>(sp.LineNo, new[]
            {
                sp.Name + " (Line " + sp.LineNo + ")", sp.Actor, sp.Precondition, sp.MainFlow, sp.ExceptionFlow
            })).ToList();
            AddSpecTable("📋 使用案例結構化規格表", new[] { "使用案例", "參與者", "前置條件", "主要執行流程", "例外 / 擴充流程" }, specRows);
        }

        // ---------------- 4C. UML Sequence Diagram ----------------

        private void RenderSequenceDiagram(UmlSequenceDiagram data)
        {
            SetLegend("──▶ 同步呼叫 (Sync)", "──> 非同步排程 (Async / EDT / VT)", "- -▶ «create» 建立物件", "- -> 回傳回覆 (Reply)", "▭ loop / alt / opt 組合片段");
            if (data == null || data.Lifelines.Count == 0) return;

            double colW = 208, topY = 22, msgStartY = 104, rowH = 44;
            double totalW = Math.Max(700, 44 + data.Lifelines.Count * colW);
            double totalH = Math.Max(360, msgStartY + data.Messages.Count * rowH + 64);
            _canvas.Width = totalW;
            _canvas.Height = totalH;

            var xById = new Dictionary<string, double>();
            for (int i = 0; i < data.Lifelines.Count; i++) xById[data.Lifelines[i].Id] = 30 + i * colW + colW / 2;

            // Combined Fragments
            foreach (var f in data.Fragments)
            {
                double y1 = msgStartY + f.StartIdx * rowH - 22;
                double y2 = msgStartY + f.EndIdx * rowH + 20;
                Brush col = f.Kind == "loop" ? Theme.Amber : (f.Kind == "alt" ? Theme.Purple : Theme.Green);
                Brush fill = f.Kind == "loop" ? Theme.BrushHex("#FBBF24", 18) : (f.Kind == "alt" ? Theme.BrushHex("#A78BFA", 18) : Theme.BrushHex("#34D399", 18));

                var rect = new Rectangle { Width = totalW - 40, Height = Math.Max(38, y2 - y1), RadiusX = 6, RadiusY = 6, Fill = fill, Stroke = col, StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 5, 3 } };
                Canvas.SetLeft(rect, 20); Canvas.SetTop(rect, y1);
                _canvas.Children.Add(rect);

                _canvas.Children.Add(new Polygon
                {
                    Points = new PointCollection { new Point(20, y1), new Point(82, y1), new Point(92, y1 + 11), new Point(82, y1 + 21), new Point(20, y1 + 21) },
                    Fill = col
                });
                var kindTb = new TextBlock { Text = f.Kind, Foreground = Theme.Bg, FontSize = 11, FontWeight = FontWeights.ExtraBold, Width = 62, TextAlignment = TextAlignment.Center };
                Canvas.SetLeft(kindTb, 20); Canvas.SetTop(kindTb, y1 + 3);
                _canvas.Children.Add(kindTb);

                var gTb = new TextBlock { Text = "[" + f.Guard + "]", Foreground = col, FontSize = 11, FontWeight = FontWeights.Bold };
                Canvas.SetLeft(gTb, 100); Canvas.SetTop(gTb, y1 + 3);
                _canvas.Children.Add(gTb);
            }

            // Lifelines
            foreach (var ll in data.Lifelines)
            {
                double x = xById[ll.Id];
                bool isActor = ll.Stereotype.Contains("actor");
                _canvas.Children.Add(new Line { X1 = x, Y1 = topY + 46, X2 = x, Y2 = totalH - 22, Stroke = Theme.BrushHex("#475569"), StrokeThickness = 1.6, StrokeDashArray = new DoubleCollection { 6, 5 } });

                var hdrStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                hdrStack.Children.Add(new TextBlock { Text = ll.Stereotype, Foreground = Theme.SkyPale, FontSize = 10, TextAlignment = TextAlignment.Center });
                hdrStack.Children.Add(new TextBlock { Text = Java21DeepExplainer.Trunc(ll.Label, 22), Foreground = Brushes.White, FontSize = 11.8, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center });

                var box = new Border
                {
                    Width = 172, Height = 46,
                    Background = isActor ? Theme.BrushHex("#065F46") : Theme.BrushHex("#1E3A8A"),
                    BorderBrush = isActor ? Theme.Green : Theme.BrushHex("#60A5FA"),
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(8),
                    Child = hdrStack
                };
                Canvas.SetLeft(box, x - 86); Canvas.SetTop(box, topY);
                _canvas.Children.Add(box);
            }

            // Messages
            for (int i = 0; i < data.Messages.Count; i++)
            {
                var m = data.Messages[i];
                double x1, x2;
                if (!xById.TryGetValue(m.From, out x1) || !xById.TryGetValue(m.To, out x2)) continue;
                double y = msgStartY + i * rowH;
                string labelTxt = m.Seq + ": " + m.Label;
                var capM = m;

                if (m.Kind == "self" || m.From == m.To)
                {
                    var actBar = new Rectangle { Width = 10, Height = 24, RadiusX = 2, RadiusY = 2, Fill = Theme.BrushHex("#38BDF8", 180) };
                    Canvas.SetLeft(actBar, x1 - 5); Canvas.SetTop(actBar, y - 6);
                    _canvas.Children.Add(actBar);

                    var poly = new Polyline
                    {
                        Points = new PointCollection { new Point(x1 + 5, y), new Point(x1 + 48, y), new Point(x1 + 48, y + 18), new Point(x1 + 7, y + 18) },
                        Stroke = Theme.BrushHex("#C084FC"), StrokeThickness = 1.8
                    };
                    _canvas.Children.Add(poly);
                    FlowchartCanvasView.DrawArrowHead(_canvas, new Point(x1 + 48, y + 18), new Point(x1 + 6, y + 18), Theme.BrushHex("#C084FC"), 7);

                    var tb = new TextBlock { Text = Java21DeepExplainer.Trunc(labelTxt, 34), Foreground = Theme.BrushHex("#E9D5FF"), FontSize = 11, FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand };
                    Canvas.SetLeft(tb, x1 + 54); Canvas.SetTop(tb, y + 2);
                    tb.MouseLeftButtonDown += (s, e) => ShowDetail(capM.LineNo, "時序步驟 #" + capM.Seq + " (" + capM.Kind + ")", capM.Detail);
                    _canvas.Children.Add(tb);
                }
                else
                {
                    bool isReply = m.Kind == "reply", isCreate = m.Kind == "create", isAsync = m.Kind == "async";
                    Brush col = isReply ? Theme.TextMuted : (isCreate ? Theme.Green : (isAsync ? Theme.Amber : Theme.Primary));
                    double dir = x2 > x1 ? 1 : -1;

                    var actBar = new Rectangle { Width = 10, Height = 20, RadiusX = 2, RadiusY = 2, Fill = col, Opacity = 0.45 };
                    Canvas.SetLeft(actBar, x2 - 5); Canvas.SetTop(actBar, y - 4);
                    _canvas.Children.Add(actBar);

                    var ln = new Line { X1 = x1 + dir * 5, Y1 = y, X2 = x2 - dir * 7, Y2 = y, Stroke = col, StrokeThickness = 2 };
                    if (isReply || isCreate) ln.StrokeDashArray = new DoubleCollection { 5, 4 };
                    _canvas.Children.Add(ln);

                    if (isReply || isAsync) DrawOpenArrow(_canvas, new Point(x1, y), new Point(x2 - dir * 6, y), col);
                    else FlowchartCanvasView.DrawArrowHead(_canvas, new Point(x1, y), new Point(x2 - dir * 5, y), col, 8);

                    var tb = new TextBlock
                    {
                        Text = labelTxt, Foreground = col, FontSize = 11, FontWeight = FontWeights.Bold,
                        Cursor = Cursors.Hand, TextAlignment = TextAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Width = Math.Max(192, Math.Abs(x2 - x1) - 8)
                    };
                    Canvas.SetLeft(tb, Math.Min(x1, x2) + 4);
                    Canvas.SetTop(tb, y - 18);
                    tb.MouseLeftButtonDown += (s, e) => ShowDetail(capM.LineNo, "時序步驟 #" + capM.Seq + " (" + capM.Kind + ")", capM.Detail);
                    _canvas.Children.Add(tb);
                }
            }

            AddInsightsBlock(data.Insights);
            var llName = data.Lifelines.ToDictionary(l => l.Id, l => l.Label);
            var msgRows = data.Messages.Select(m => Tuple.Create<int?, string[]>(m.LineNo, new[]
            {
                m.Seq.ToString(),
                (llName.ContainsKey(m.From) ? llName[m.From] : m.From) + " → " + (llName.ContainsKey(m.To) ? llName[m.To] : m.To),
                m.Label + " (" + m.Kind + " · Line " + m.LineNo + ")",
                m.Detail
            })).ToList();
            AddSpecTable("⏱️ 循序圖互動步驟清冊", new[] { "#", "發送端 → 接收端", "訊息與型態", "深度時序說明" }, msgRows);
        }

        // ---------------- 4D. UML Activity Diagram ----------------

        private void RenderActivityDiagram(UmlActivityDiagram data)
        {
            SetLegend("● 活動起點 (Initial)", "◉ 活動終點 (Final)", "▭ 動作節點 (Action)", "◇ 決策與守衛 [Guard]", "▬ 分岔／匯合 (Fork/Join)");
            if (data == null || data.Nodes.Count == 0) return;

            double laneW = 242, stepH = 78;
            double totalW = Math.Max(740, data.Swimlanes.Count * laneW + 20);
            double totalH = Math.Max(380, 90 + data.Nodes.Count * stepH);
            _canvas.Width = totalW;
            _canvas.Height = totalH;

            // Swimlanes
            for (int idx = 0; idx < data.Swimlanes.Count; idx++)
            {
                double lx = 10 + idx * laneW;
                var laneBg = new Rectangle { Width = laneW, Height = totalH - 24, Fill = idx % 2 == 0 ? Theme.BrushHex("#0D1528") : Theme.BrushHex("#101A30"), Stroke = Theme.Border, StrokeThickness = 1.5 };
                Canvas.SetLeft(laneBg, lx); Canvas.SetTop(laneBg, 12);
                _canvas.Children.Add(laneBg);

                var laneHdr = new Border
                {
                    Width = laneW, Height = 34, Background = Theme.BrushHex("#172544"), BorderBrush = Theme.BorderHi, BorderThickness = new Thickness(1.2),
                    Child = new TextBlock { Text = data.Swimlanes[idx].Title, Foreground = Theme.SkyLight, FontFamily = Theme.SansFont, FontSize = 12.5, FontWeight = FontWeights.ExtraBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                Canvas.SetLeft(laneHdr, lx); Canvas.SetTop(laneHdr, 12);
                _canvas.Children.Add(laneHdr);
            }

            var nPos = new Dictionary<string, Tuple<double, double, UmlActivityNode>>();
            for (int idx = 0; idx < data.Nodes.Count; idx++)
            {
                var nd = data.Nodes[idx];
                int li = Math.Max(0, Math.Min(data.Swimlanes.Count - 1, nd.Lane));
                nPos[nd.Id] = Tuple.Create(10 + li * laneW + laneW / 2, 76 + idx * stepH, nd);
            }

            // Edges
            foreach (var e in data.Edges)
            {
                Tuple<double, double, UmlActivityNode> a, b;
                if (!nPos.TryGetValue(e.From, out a) || !nPos.TryGetValue(e.To, out b)) continue;
                if (e.Kind == "loop" && e.From == e.To)
                {
                    var fig = new PathFigure { StartPoint = new Point(a.Item1 + 36, a.Item2 - 6) };
                    fig.Segments.Add(new BezierSegment(new Point(a.Item1 + 104, a.Item2 - 26), new Point(a.Item1 + 104, a.Item2 + 26), new Point(a.Item1 + 36, a.Item2 + 6), true));
                    var geo = new PathGeometry(); geo.Figures.Add(fig);
                    _canvas.Children.Add(new System.Windows.Shapes.Path { Data = geo, Stroke = Theme.Amber, StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 5, 3 } });
                    FlowchartCanvasView.DrawArrowHead(_canvas, new Point(a.Item1 + 52, a.Item2 + 10), new Point(a.Item1 + 36, a.Item2 + 6), Theme.Amber, 7);
                    var gLbl = new TextBlock { Text = string.IsNullOrEmpty(e.Guard) ? "[重複]" : e.Guard, Foreground = Theme.AmberPale, FontSize = 10, FontWeight = FontWeights.Bold };
                    Canvas.SetLeft(gLbl, a.Item1 + 88); Canvas.SetTop(gLbl, a.Item2 - 8);
                    _canvas.Children.Add(gLbl);
                }
                else
                {
                    double y1 = a.Item2 + (a.Item3.Kind == "initial" ? 13 : ((a.Item3.Kind == "fork" || a.Item3.Kind == "join") ? 8 : 24));
                    double y2 = b.Item2 - (b.Item3.Kind == "final" ? 16 : ((b.Item3.Kind == "fork" || b.Item3.Kind == "join") ? 8 : 24));
                    double midY = (y1 + y2) / 2;
                    Brush col = e.Kind == "exception" ? Theme.Rose : Theme.BrushHex("#64748B");
                    var fig = new PathFigure { StartPoint = new Point(a.Item1, y1) };
                    fig.Segments.Add(new BezierSegment(new Point(a.Item1, midY), new Point(b.Item1, midY), new Point(b.Item1, y2), true));
                    var geo = new PathGeometry(); geo.Figures.Add(fig);
                    var p = new System.Windows.Shapes.Path { Data = geo, Stroke = col, StrokeThickness = 2 };
                    if (e.Kind == "exception") p.StrokeDashArray = new DoubleCollection { 5, 4 };
                    _canvas.Children.Add(p);
                    FlowchartCanvasView.DrawArrowHead(_canvas, new Point(b.Item1, midY), new Point(b.Item1, y2), col, 7.5);
                    if (!string.IsNullOrEmpty(e.Guard))
                    {
                        var gLbl = new TextBlock { Text = e.Guard, Foreground = Theme.AmberPale, FontSize = 10.5, FontWeight = FontWeights.Bold };
                        Canvas.SetLeft(gLbl, (a.Item1 + b.Item1) / 2 + 8); Canvas.SetTop(gLbl, midY - 8);
                        _canvas.Children.Add(gLbl);
                    }
                }
            }

            // Nodes
            foreach (var p in nPos.Values)
            {
                double x = p.Item1, y = p.Item2;
                var nd = p.Item3;
                var capNd = nd;
                string laneTitle = (nd.Lane >= 0 && nd.Lane < data.Swimlanes.Count) ? data.Swimlanes[nd.Lane].Title : "主泳道";

                Action onClick = () => ShowDetail(capNd.LineNo, "活動節點 [" + laneTitle + "] " + capNd.Label,
                    !string.IsNullOrEmpty(capNd.Sublabel) ? capNd.Sublabel : (!string.IsNullOrEmpty(capNd.GuardHint) ? capNd.GuardHint : "執行此活動步驟"));

                if (nd.Kind == "initial")
                {
                    var c = new Ellipse { Width = 24, Height = 24, Fill = Theme.Green, Stroke = Theme.BrushHex("#ECFDF5"), StrokeThickness = 2, Cursor = Cursors.Hand };
                    Canvas.SetLeft(c, x - 12); Canvas.SetTop(c, y - 12);
                    c.MouseLeftButtonDown += (s, e) => onClick();
                    _canvas.Children.Add(c);
                    var t = new TextBlock { Text = nd.Label, Foreground = Theme.GreenPale, FontSize = 11, FontWeight = FontWeights.Bold };
                    Canvas.SetLeft(t, x + 18); Canvas.SetTop(t, y - 7);
                    _canvas.Children.Add(t);
                }
                else if (nd.Kind == "final")
                {
                    var outer = new Ellipse { Width = 28, Height = 28, Stroke = Theme.Indigo, StrokeThickness = 2.5, Fill = Brushes.Transparent, Cursor = Cursors.Hand };
                    Canvas.SetLeft(outer, x - 14); Canvas.SetTop(outer, y - 14);
                    outer.MouseLeftButtonDown += (s, e) => onClick();
                    _canvas.Children.Add(outer);
                    var inner = new Ellipse { Width = 16, Height = 16, Fill = Theme.Indigo };
                    Canvas.SetLeft(inner, x - 8); Canvas.SetTop(inner, y - 8);
                    _canvas.Children.Add(inner);
                    var t = new TextBlock { Text = nd.Label, Foreground = Theme.IndigoPale, FontSize = 11, FontWeight = FontWeights.Bold };
                    Canvas.SetLeft(t, x + 20); Canvas.SetTop(t, y - 7);
                    _canvas.Children.Add(t);
                }
                else if (nd.Kind == "decision")
                {
                    var diam = new Polygon
                    {
                        Points = new PointCollection { new Point(x, y - 24), new Point(x + 38, y), new Point(x, y + 24), new Point(x - 38, y) },
                        Fill = Theme.BrushHex("#78350F"), Stroke = Theme.Amber, StrokeThickness = 2, Cursor = Cursors.Hand
                    };
                    diam.MouseLeftButtonDown += (s, e) => onClick();
                    _canvas.Children.Add(diam);
                    var dt = new TextBlock { Text = "◇ 決策", Foreground = Theme.BrushHex("#FEF3C7"), FontSize = 10.5, FontWeight = FontWeights.Bold, Width = 68, TextAlignment = TextAlignment.Center, IsHitTestVisible = false };
                    Canvas.SetLeft(dt, x - 34); Canvas.SetTop(dt, y - 7);
                    _canvas.Children.Add(dt);
                    var sub = new TextBlock { Text = Java21DeepExplainer.Trunc(nd.Sublabel, 16), Foreground = Theme.AmberPale, FontSize = 10, Width = 80, TextAlignment = TextAlignment.Right };
                    Canvas.SetLeft(sub, x - 122); Canvas.SetTop(sub, y - 7);
                    _canvas.Children.Add(sub);
                }
                else if (nd.Kind == "fork" || nd.Kind == "join")
                {
                    var bar = new Rectangle { Width = 172, Height = 12, RadiusX = 4, RadiusY = 4, Fill = Theme.Primary, Stroke = Theme.BrushHex("#E0F2FE"), StrokeThickness = 1.5, Cursor = Cursors.Hand };
                    Canvas.SetLeft(bar, x - 86); Canvas.SetTop(bar, y - 6);
                    bar.MouseLeftButtonDown += (s, e) => onClick();
                    _canvas.Children.Add(bar);
                    var t = new TextBlock { Text = nd.Label, Foreground = Theme.SkyLight, FontSize = 11, FontWeight = FontWeights.Bold, Width = 220, TextAlignment = TextAlignment.Center };
                    Canvas.SetLeft(t, x - 110); Canvas.SetTop(t, y - 24);
                    _canvas.Children.Add(t);
                }
                else
                {
                    var st = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                    st.Children.Add(new TextBlock { Text = nd.Label, Foreground = Theme.TextBright, FontSize = 11.5, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 194 });
                    st.Children.Add(new TextBlock { Text = Java21DeepExplainer.Trunc(nd.Sublabel, 26), Foreground = Theme.TextMuted, FontSize = 10, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 194 });
                    var actBox = new Border
                    {
                        Width = 212, Height = 44, Background = Theme.BrushHex("#1E293B"), BorderBrush = Theme.BrushHex("#60A5FA"),
                        BorderThickness = new Thickness(1.8), CornerRadius = new CornerRadius(18), Cursor = Cursors.Hand, Child = st
                    };
                    Canvas.SetLeft(actBox, x - 106); Canvas.SetTop(actBox, y - 22);
                    actBox.MouseLeftButtonDown += (s, e) => onClick();
                    _canvas.Children.Add(actBox);
                }
            }

            AddInsightsBlock(data.Insights);
            var actRows = data.Nodes.Where(n => n.Kind != "initial" && n.Kind != "final").Select(n => Tuple.Create<int?, string[]>(n.LineNo, new[]
            {
                (n.Lane >= 0 && n.Lane < data.Swimlanes.Count) ? data.Swimlanes[n.Lane].Title : "",
                n.Kind,
                n.Label + " — " + n.Sublabel,
                "Line " + n.LineNo
            })).ToList();
            AddSpecTable("🔀 活動圖泳道步驟清冊", new[] { "泳道責任區", "節點種類", "活動步驟 / 守衛條件", "對應行號" }, actRows);
        }

        // ---------------- Shared Geometry & Spec Table Helpers ----------------

        private static void DrawHollowTriangle(Canvas canvas, Point from, Point to, Brush stroke)
        {
            double angle = Math.Atan2(to.Y - from.Y, to.X - from.X);
            double size = 12;
            Point p1 = to;
            Point p2 = new Point(to.X - size * Math.Cos(angle - 0.45), to.Y - size * Math.Sin(angle - 0.45));
            Point p3 = new Point(to.X - size * Math.Cos(angle + 0.45), to.Y - size * Math.Sin(angle + 0.45));
            canvas.Children.Add(new Polygon { Points = new PointCollection { p1, p2, p3 }, Fill = Theme.StageBg, Stroke = stroke, StrokeThickness = 1.8 });
        }

        private static void DrawOpenArrow(Canvas canvas, Point from, Point to, Brush stroke)
        {
            double angle = Math.Atan2(to.Y - from.Y, to.X - from.X);
            double size = 9;
            Point p2 = new Point(to.X - size * Math.Cos(angle - 0.5), to.Y - size * Math.Sin(angle - 0.5));
            Point p3 = new Point(to.X - size * Math.Cos(angle + 0.5), to.Y - size * Math.Sin(angle + 0.5));
            canvas.Children.Add(new Polyline { Points = new PointCollection { p2, to, p3 }, Stroke = stroke, StrokeThickness = 1.8 });
        }

        private static void DrawDiamond(Canvas canvas, Point towards, Point anchor, Brush fill, Brush stroke)
        {
            double angle = Math.Atan2(towards.Y - anchor.Y, towards.X - anchor.X);
            double len = 14, halfW = 6;
            Point p0 = anchor;
            Point pMid = new Point(anchor.X + (len / 2) * Math.Cos(angle), anchor.Y + (len / 2) * Math.Sin(angle));
            Point pEnd = new Point(anchor.X + len * Math.Cos(angle), anchor.Y + len * Math.Sin(angle));
            Point pL = new Point(pMid.X - halfW * Math.Sin(angle), pMid.Y + halfW * Math.Cos(angle));
            Point pR = new Point(pMid.X + halfW * Math.Sin(angle), pMid.Y - halfW * Math.Cos(angle));
            canvas.Children.Add(new Polygon { Points = new PointCollection { p0, pL, pEnd, pR }, Fill = fill, Stroke = stroke, StrokeThickness = 1.5 });
        }

        private void AddInsightsBlock(List<UmlInsight> insights)
        {
            if (insights == null || insights.Count == 0) return;
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            int cols = Math.Min(2, insights.Count);
            for (int c = 0; c < cols; c++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            int rows = (int)Math.Ceiling((double)insights.Count / cols);
            for (int r = 0; r < rows; r++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int i = 0; i < insights.Count; i++)
            {
                var ins = insights[i];
                var st = new StackPanel();
                st.Children.Add(new TextBlock { Text = "📘 " + ins.Title, FontFamily = Theme.SansFont, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Theme.SkyLight, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
                st.Children.Add(Theme.CreateRichText(ins.Detail, 12.2, Theme.TextSub));
                var card = new Border
                {
                    Background = Theme.PanelAltBg,
                    BorderBrush = Theme.Primary,
                    BorderThickness = new Thickness(3, 1, 1, 1),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(i % cols == 0 ? 0 : 6, 0, i % cols == cols - 1 ? 0 : 6, 8),
                    Child = st
                };
                Grid.SetRow(card, i / cols);
                Grid.SetColumn(card, i % cols);
                grid.Children.Add(card);
            }
            _reportPanel.Children.Add(grid);
        }

        private void AddSpecTable(string title, string[] headers, List<Tuple<int?, string[]>> rows)
        {
            if (rows == null || rows.Count == 0) return;
            var outer = new StackPanel();

            outer.Children.Add(new Border
            {
                Background = Theme.BrushHex("#131F38"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(10, 8, 10, 8),
                Child = new TextBlock { Text = title, FontFamily = Theme.SansFont, FontSize = 12.5, FontWeight = FontWeights.Bold, Foreground = Theme.BrushHex("#93C5FD") }
            });

            var grid = new Grid();
            for (int c = 0; c < headers.Length; c++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = (c == headers.Length - 1) ? new GridLength(2.2, GridUnitType.Star) : new GridLength(1, GridUnitType.Star)
                });
            }

            // Header Row
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int c = 0; c < headers.Length; c++)
            {
                var hCell = new Border
                {
                    Background = Theme.BrushHex("#152340"),
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(8, 6, 8, 6),
                    Child = new TextBlock { Text = headers[c], FontFamily = Theme.SansFont, FontSize = 11.5, FontWeight = FontWeights.Bold, Foreground = Theme.SkyLight }
                };
                Grid.SetRow(hCell, 0); Grid.SetColumn(hCell, c);
                grid.Children.Add(hCell);
            }

            // Data Rows
            for (int r = 0; r < rows.Count; r++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var item = rows[r];
                int? jumpLine = item.Item1;
                string[] vals = item.Item2;
                Brush rowBg = (r % 2 == 0) ? Theme.BrushHex("#0D1426") : Theme.BrushHex("#111A2E");

                for (int c = 0; c < headers.Length; c++)
                {
                    string txt = c < vals.Length ? vals[c] : "";
                    var cell = new Border
                    {
                        Background = rowBg,
                        BorderBrush = Theme.BrushHex("#26344F", 150),
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Padding = new Thickness(8, 6, 8, 6),
                        Cursor = jumpLine.HasValue ? Cursors.Hand : Cursors.Arrow,
                        Child = new TextBlock
                        {
                            Text = txt,
                            FontFamily = (c == 1 || c == 2) ? Theme.MonoFont : Theme.SansFont,
                            FontSize = 11.5,
                            Foreground = (c == 0) ? Theme.TextBright : Theme.TextSub,
                            TextWrapping = TextWrapping.Wrap
                        }
                    };
                    if (jumpLine.HasValue)
                    {
                        int ln = jumpLine.Value;
                        cell.MouseLeftButtonDown += (s, ev) => { if (LineSelected != null) LineSelected(ln); };
                    }
                    Grid.SetRow(cell, r + 1); Grid.SetColumn(cell, c);
                    grid.Children.Add(cell);
                }
            }

            outer.Children.Add(grid);
            _reportPanel.Children.Add(new Border
            {
                Background = Theme.BrushHex("#0D1426"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Margin = new Thickness(0, 0, 0, 10),
                ClipToBounds = true,
                Child = outer
            });
        }
    }
}
