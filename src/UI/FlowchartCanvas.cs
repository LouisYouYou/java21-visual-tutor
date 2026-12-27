using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.UI
{
    /// <summary>
    /// TAB 2: Pure Native WPF Vector Interactive Execution Flowchart Canvas.
    /// Draws nodes, directional edges, loop-back Bézier arcs, and syncs clicks with source code &amp; explanations.
    /// </summary>
    public sealed class FlowchartCanvasView : DockPanel
    {
        private readonly Border _detailBar;
        private readonly TextBlock _detailText;
        private readonly ScrollViewer _scroller;
        private readonly Canvas _canvas;
        private readonly ScaleTransform _zoomTransform;
        private readonly TextBlock _zoomLabel;
        private double _zoom = 1.0;

        public event Action<int> LineSelected;

        public FlowchartCanvasView()
        {
            LastChildFill = true;

            var topDock = new DockPanel();
            var zoomPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var btnOut = Theme.CreateButton("－", "ghost", true);
            btnOut.ToolTip = "縮小流程圖";
            _zoomLabel = new TextBlock
            {
                Text = "100%",
                FontFamily = Theme.MonoFont,
                FontSize = 11.5,
                Foreground = Theme.Primary,
                MinWidth = 44,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var btnIn = Theme.CreateButton("＋", "ghost", true);
            btnIn.ToolTip = "放大流程圖";
            var btnReset = Theme.CreateButton("重設", "ghost", true);
            btnReset.Margin = new Thickness(5, 0, 0, 0);
            zoomPanel.Children.Add(btnOut);
            zoomPanel.Children.Add(_zoomLabel);
            zoomPanel.Children.Add(btnIn);
            zoomPanel.Children.Add(btnReset);
            DockPanel.SetDock(zoomPanel, Dock.Right);
            topDock.Children.Add(zoomPanel);

            var tip = new TextBlock
            {
                Text = "💡 點擊流程圖任一節點，即可立即定位左側程式碼並顯示該步驟白話說明。",
                Foreground = Theme.TextMuted,
                FontFamily = Theme.SansFont,
                FontSize = 12.2,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            topDock.Children.Add(tip);

            var topBar = new Border
            {
                Background = Theme.TopbarBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 8),
                Child = topDock
            };
            DockPanel.SetDock(topBar, Dock.Top);
            Children.Add(topBar);

            _detailText = Theme.CreateRichText("", 12.8, Theme.Text);
            _detailBar = new Border
            {
                Background = Theme.BrushHex("#38BDF8", 32),
                BorderBrush = Theme.BrushHex("#38BDF8", 110),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed,
                Child = _detailText
            };
            DockPanel.SetDock(_detailBar, Dock.Top);
            Children.Add(_detailBar);

            _zoomTransform = new ScaleTransform(1.0, 1.0);
            _canvas = new Canvas { Background = Theme.StageBg, HorizontalAlignment = HorizontalAlignment.Center, LayoutTransform = _zoomTransform };
            _scroller = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Theme.StageBg,
                Content = new Border
                {
                    Padding = new Thickness(14),
                    Child = _canvas
                }
            };

            var stageFrame = new Border
            {
                Background = Theme.StageBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Child = _scroller
            };
            Children.Add(stageFrame);

            btnOut.Click += (s, e) => { _zoom = Math.Max(0.6, Math.Round(_zoom - 0.15, 2)); ApplyZoom(); };
            btnIn.Click += (s, e) => { _zoom = Math.Min(1.75, Math.Round(_zoom + 0.15, 2)); ApplyZoom(); };
            btnReset.Click += (s, e) => { _zoom = 1.0; ApplyZoom(); };
        }

        private void ApplyZoom()
        {
            _zoomTransform.ScaleX = _zoom;
            _zoomTransform.ScaleY = _zoom;
            _zoomLabel.Text = Math.Round(_zoom * 100) + "%";
        }

        public void Render(FlowchartData fc, List<LineExplanation> lineExplanations)
        {
            _canvas.Children.Clear();
            _detailBar.Visibility = Visibility.Collapsed;

            if (fc == null || fc.Nodes.Count == 0)
            {
                _canvas.Width = 520;
                _canvas.Height = 200;
                var empty = new TextBlock { Text = "無法產生流程圖", Foreground = Theme.TextMuted, FontSize = 13 };
                Canvas.SetLeft(empty, 200);
                Canvas.SetTop(empty, 85);
                _canvas.Children.Add(empty);
                return;
            }

            var expByLine = new Dictionary<int, LineExplanation>();
            if (lineExplanations != null)
            {
                foreach (var e in lineExplanations) expByLine[e.LineNo] = e;
            }

            var nodeById = fc.Nodes.ToDictionary(n => n.Id, n => n);
            double width = 560;
            double height = Math.Max(360, fc.Height);
            _canvas.Width = width;
            _canvas.Height = height;

            // Draw Edges
            foreach (var e in fc.Edges)
            {
                FlowchartNode a, b;
                if (!nodeById.TryGetValue(e.From, out a) || !nodeById.TryGetValue(e.To, out b)) continue;

                if (e.Kind == "loop" && a.Id == b.Id)
                {
                    double rx = a.X + 150;
                    var fig = new PathFigure { StartPoint = new Point(rx, a.Y - 12) };
                    fig.Segments.Add(new BezierSegment(new Point(rx + 62, a.Y - 28), new Point(rx + 62, a.Y + 28), new Point(rx + 2, a.Y + 12), true));
                    var geo = new PathGeometry();
                    geo.Figures.Add(fig);

                    _canvas.Children.Add(new Path
                    {
                        Data = geo,
                        Stroke = Theme.Amber,
                        StrokeThickness = 2,
                        StrokeDashArray = new DoubleCollection { 5, 3 }
                    });
                    DrawArrowHead(_canvas, new Point(rx + 14, a.Y + 15), new Point(rx + 1, a.Y + 12), Theme.Amber);

                    var lbl = new TextBlock
                    {
                        Text = string.IsNullOrEmpty(e.Label) ? "重複" : e.Label,
                        Foreground = Theme.AmberPale,
                        FontFamily = Theme.SansFont,
                        FontSize = 11,
                        FontWeight = FontWeights.Bold
                    };
                    Canvas.SetLeft(lbl, rx + 50);
                    Canvas.SetTop(lbl, a.Y - 8);
                    _canvas.Children.Add(lbl);
                }
                else
                {
                    double y1 = a.Y + 28;
                    double y2 = b.Y - 28;
                    _canvas.Children.Add(new Line
                    {
                        X1 = a.X, Y1 = y1, X2 = b.X, Y2 = y2 - 6,
                        Stroke = Theme.BrushHex("#64748B"),
                        StrokeThickness = 2
                    });
                    DrawArrowHead(_canvas, new Point(a.X, y1), new Point(b.X, y2), Theme.BrushHex("#64748B"));

                    if (!string.IsNullOrEmpty(e.Label))
                    {
                        var lbl = new TextBlock
                        {
                            Text = e.Label,
                            Foreground = Theme.TextMuted,
                            FontFamily = Theme.SansFont,
                            FontSize = 11
                        };
                        Canvas.SetLeft(lbl, a.X + 12);
                        Canvas.SetTop(lbl, (y1 + y2) / 2 - 8);
                        _canvas.Children.Add(lbl);
                    }
                }
            }

            // Draw Nodes
            foreach (var nd in fc.Nodes)
            {
                Brush fill, stroke;
                GetNodeColors(nd.Kind, out fill, out stroke);
                double w = 300;
                double h = 54;
                double radius = (nd.Kind == "start" || nd.Kind == "end") ? 27 : 10;
                string icon = nd.Kind == "decision" ? "◆ " : (nd.Kind == "io" ? "▸ " : (nd.Kind == "start" ? "● " : (nd.Kind == "end" ? "■ " : "")));

                var stack = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                stack.Children.Add(new TextBlock
                {
                    Text = icon + nd.Label,
                    Foreground = Theme.TextBright,
                    FontFamily = Theme.SansFont,
                    FontSize = 12.8,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = w - 20
                });
                stack.Children.Add(new TextBlock
                {
                    Text = !string.IsNullOrEmpty(nd.Sublabel) ? nd.Sublabel : ("Line " + nd.LineNo),
                    Foreground = Theme.TextSub,
                    FontFamily = Theme.SansFont,
                    FontSize = 11,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = w - 20,
                    Margin = new Thickness(0, 2, 0, 0)
                });

                var box = new Border
                {
                    Width = w,
                    Height = h,
                    Background = fill,
                    BorderBrush = stroke,
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(radius),
                    Cursor = Cursors.Hand,
                    Child = stack
                };
                Canvas.SetLeft(box, nd.X - w / 2.0);
                Canvas.SetTop(box, nd.Y - h / 2.0);

                var capturedNode = nd;
                box.MouseEnter += (s, ev) => { box.BorderBrush = Theme.TextBright; };
                box.MouseLeave += (s, ev) => { box.BorderBrush = stroke; };
                box.MouseLeftButtonDown += (s, ev) =>
                {
                    if (LineSelected != null) LineSelected(capturedNode.LineNo);
                    LineExplanation exp;
                    if (expByLine.TryGetValue(capturedNode.LineNo, out exp))
                    {
                        string msg = string.Format("**第 {0} 行深度說明：**{1}", capturedNode.LineNo, exp.BeginnerExplain);
                        if (!string.IsNullOrEmpty(exp.UnderTheHood)) msg += "\n⚙️ " + exp.UnderTheHood;
                        if (!string.IsNullOrEmpty(exp.Analogy)) msg += "\n💡 " + exp.Analogy;
                        Theme.SetRichText(_detailText, msg, Theme.Text);
                    }
                    else
                    {
                        Theme.SetRichText(_detailText, string.Format("**對應程式碼第 {0} 行：**{1}", capturedNode.LineNo, capturedNode.Label), Theme.Text);
                    }
                    _detailBar.Visibility = Visibility.Visible;
                };

                _canvas.Children.Add(box);
            }
        }

        private static void GetNodeColors(string kind, out Brush fill, out Brush stroke)
        {
            if (kind == "start") { fill = Theme.BrushHex("#065F46"); stroke = Theme.Green; }
            else if (kind == "end") { fill = Theme.BrushHex("#312E81"); stroke = Theme.Indigo; }
            else if (kind == "decision") { fill = Theme.BrushHex("#78350F"); stroke = Theme.Amber; }
            else if (kind == "io") { fill = Theme.BrushHex("#164E63"); stroke = Theme.Primary; }
            else if (kind == "method") { fill = Theme.BrushHex("#4C1D95"); stroke = Theme.Purple; }
            else if (kind == "type") { fill = Theme.BrushHex("#1E3A8A"); stroke = Theme.BrushHex("#60A5FA"); }
            else { fill = Theme.BrushHex("#1E293B"); stroke = Theme.BrushHex("#64748B"); }
        }

        public static void DrawArrowHead(Canvas canvas, Point from, Point to, Brush fill, double size = 8.5)
        {
            double angle = Math.Atan2(to.Y - from.Y, to.X - from.X);
            Point p1 = to;
            Point p2 = new Point(to.X - size * Math.Cos(angle - Math.PI / 6), to.Y - size * Math.Sin(angle - Math.PI / 6));
            Point p3 = new Point(to.X - size * Math.Cos(angle + Math.PI / 6), to.Y - size * Math.Sin(angle + Math.PI / 6));
            canvas.Children.Add(new Polygon
            {
                Points = new PointCollection { p1, p2, p3 },
                Fill = fill
            });
        }
    }
}
