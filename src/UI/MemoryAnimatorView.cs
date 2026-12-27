using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Java21VisualTutorWpf.Models;

namespace Java21VisualTutorWpf.UI
{
    /// <summary>
    /// TAB 3: Interactive Stack/Heap Step-by-Step Memory Visualizer (100% Pure WPF).
    /// Supports First / Prev / Auto-Play (DispatcherTimer) / Next / Timeline Slider,
    /// live Stack frame variables, Heap object cards with highlight pulse, and simulated System.out console.
    /// </summary>
    public sealed class MemoryAnimatorView : ScrollViewer
    {
        private readonly Button _btnFirst;
        private readonly Button _btnPrev;
        private readonly Button _btnPlay;
        private readonly Button _btnNext;
        private readonly Button _btnLast;
        private readonly Button _btnSpeed;
        private readonly Slider _slider;
        private readonly TextBlock _stepLabel;
        private readonly TextBlock _actionTitle;
        private readonly TextBlock _actionCode;
        private readonly StackPanel _stackBody;
        private readonly StackPanel _heapBody;
        private readonly TextBlock _consoleBody;
        private readonly DispatcherTimer _timer;

        private readonly double[] _speedOptions = new[] { 1.0, 1.5, 2.0, 0.5 };
        private int _speedIdx;
        private List<ExecutionTraceStep> _trace = new List<ExecutionTraceStep>();
        private int _stepIdx;
        private bool _updatingSlider;

        public event Action<int> LineSelected;

        public MemoryAnimatorView()
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            Padding = new Thickness(0, 0, 4, 16);

            var root = new StackPanel { Orientation = Orientation.Vertical };
            Content = root;

            // Control Bar
            var ctrlGrid = new Grid();
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _btnFirst = Theme.CreateButton("⏮", "ghost", true);
            _btnFirst.ToolTip = "回到第一步";
            _btnPrev = Theme.CreateButton("◀ 上一步", "secondary", true);
            _btnPlay = Theme.CreateButton("▶ 自動播放", "primary", true);
            _btnNext = Theme.CreateButton("下一步 ▶", "secondary", true);
            _btnLast = Theme.CreateButton("⏭", "ghost", true);
            _btnLast.ToolTip = "跳至最後一步";
            _btnSpeed = Theme.CreateButton("1.0x", "ghost", true);
            _btnSpeed.ToolTip = "切換自動播放速度（0.5x / 1.0x / 1.5x / 2.0x）";

            _btnFirst.Margin = new Thickness(0, 0, 5, 0);
            _btnPrev.Margin = new Thickness(0, 0, 5, 0);
            _btnPlay.Margin = new Thickness(0, 0, 5, 0);
            _btnNext.Margin = new Thickness(0, 0, 5, 0);
            _btnLast.Margin = new Thickness(0, 0, 5, 0);
            _btnSpeed.Margin = new Thickness(0, 0, 10, 0);

            _slider = new Slider
            {
                Minimum = 0,
                Maximum = 0,
                Value = 0,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };

            _stepLabel = new TextBlock
            {
                Text = "第 0 / 0 步",
                Foreground = Theme.Primary,
                FontFamily = Theme.SansFont,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 82,
                TextAlignment = TextAlignment.Right
            };

            Grid.SetColumn(_btnFirst, 0); ctrlGrid.Children.Add(_btnFirst);
            Grid.SetColumn(_btnPrev, 1); ctrlGrid.Children.Add(_btnPrev);
            Grid.SetColumn(_btnPlay, 2); ctrlGrid.Children.Add(_btnPlay);
            Grid.SetColumn(_btnNext, 3); ctrlGrid.Children.Add(_btnNext);
            Grid.SetColumn(_btnLast, 4); ctrlGrid.Children.Add(_btnLast);
            Grid.SetColumn(_btnSpeed, 5); ctrlGrid.Children.Add(_btnSpeed);
            Grid.SetColumn(_slider, 6); ctrlGrid.Children.Add(_slider);
            Grid.SetColumn(_stepLabel, 7); ctrlGrid.Children.Add(_stepLabel);

            root.Children.Add(new Border
            {
                Background = Theme.TopbarBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 10),
                Child = ctrlGrid
            });

            // Action Banner
            var actStack = new StackPanel();
            _actionTitle = Theme.CreateRichText("尚未產生步進追蹤，請先解析一段 Java 程式碼。", 13, Theme.Text);
            _actionCode = new TextBlock
            {
                FontFamily = Theme.MonoFont,
                FontSize = 12,
                Foreground = Theme.SkyPale,
                Margin = new Thickness(0, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            actStack.Children.Add(_actionTitle);
            actStack.Children.Add(_actionCode);

            root.Children.Add(new Border
            {
                Background = Theme.CreateGradient("#102B2C", "#112438"),
                BorderBrush = Theme.BrushHex("#34D399", 95),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(13, 10, 13, 10),
                Margin = new Thickness(0, 0, 0, 12),
                Child = actStack
            });

            // 2-column JVM Stack & Heap Grid
            var jvmGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            jvmGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            jvmGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            jvmGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _stackBody = new StackPanel { Margin = new Thickness(10) };
            _heapBody = new StackPanel { Margin = new Thickness(10) };

            var stackZone = BuildZone("📚 Stack 堆疊區", "存放區域變數與 Heap 門牌參考", _stackBody, 200);
            var heapZone = BuildZone("📦 Heap 堆積區", "存放 new 物件、Record 與集合實體", _heapBody, 200);
            Grid.SetColumn(stackZone, 0); jvmGrid.Children.Add(stackZone);
            Grid.SetColumn(heapZone, 2); jvmGrid.Children.Add(heapZone);
            root.Children.Add(jvmGrid);

            // Simulated Console Output
            _consoleBody = new TextBlock
            {
                Text = "（尚無輸出）",
                FontFamily = Theme.MonoFont,
                FontSize = 12.5,
                Foreground = Theme.BrushHex("#86EFAC"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(12, 10, 12, 10),
                MinHeight = 64
            };
            root.Children.Add(BuildZone("💻 模擬主控台輸出 (System.out)", "隨步進即時更新", _consoleBody, 80));

            // Timer & Events
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1150) };
            _timer.Tick += (s, e) =>
            {
                if (_stepIdx >= _trace.Count - 1)
                {
                    StopAutoPlay();
                    return;
                }
                RenderStep(_stepIdx + 1, true);
            };

            _btnFirst.Click += (s, e) => { StopAutoPlay(); RenderStep(0, true); };
            _btnPrev.Click += (s, e) => { StopAutoPlay(); RenderStep(_stepIdx - 1, true); };
            _btnNext.Click += (s, e) => { StopAutoPlay(); RenderStep(_stepIdx + 1, true); };
            _btnLast.Click += (s, e) => { StopAutoPlay(); RenderStep(Math.Max(0, _trace.Count - 1), true); };
            _btnSpeed.Click += (s, e) =>
            {
                _speedIdx = (_speedIdx + 1) % _speedOptions.Length;
                double mult = _speedOptions[_speedIdx];
                _btnSpeed.Content = mult.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "x";
                _timer.Interval = TimeSpan.FromMilliseconds(Math.Round(1150.0 / mult));
            };
            _slider.ValueChanged += (s, e) =>
            {
                if (_updatingSlider) return;
                StopAutoPlay();
                RenderStep((int)Math.Round(_slider.Value), true);
            };
            _btnPlay.Click += (s, e) =>
            {
                if (_timer.IsEnabled)
                {
                    StopAutoPlay();
                    return;
                }
                if (_trace.Count == 0) return;
                if (_stepIdx >= _trace.Count - 1) _stepIdx = 0;
                _btnPlay.Content = "⏸ 暫停";
                RenderStep(_stepIdx, true);
                _timer.Start();
            };
        }

        private Border BuildZone(string title, string subtitle, UIElement body, double minHeight)
        {
            var stack = new StackPanel();
            var hdr = new DockPanel();
            hdr.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = Theme.SansFont,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = Theme.TextBright
            });
            var sub = new TextBlock
            {
                Text = subtitle,
                FontFamily = Theme.SansFont,
                FontSize = 11,
                Foreground = Theme.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(sub, Dock.Right);
            hdr.Children.Add(sub);

            stack.Children.Add(new Border
            {
                Background = Theme.BrushHex("#131F38"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 8, 12, 8),
                Child = hdr
            });
            stack.Children.Add(new Border { MinHeight = minHeight, Child = body });

            return new Border
            {
                Background = Theme.BrushHex("#0C1324"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                ClipToBounds = true,
                Child = stack
            };
        }

        public void StopAutoPlay()
        {
            if (_timer.IsEnabled)
            {
                _timer.Stop();
                _btnPlay.Content = "▶ 自動播放";
            }
        }

        public void LoadTrace(List<ExecutionTraceStep> trace)
        {
            StopAutoPlay();
            _trace = trace ?? new List<ExecutionTraceStep>();
            _stepIdx = 0;
            _updatingSlider = true;
            _slider.Minimum = 0;
            _slider.Maximum = Math.Max(0, _trace.Count - 1);
            _slider.Value = 0;
            _updatingSlider = false;
            RenderStep(0, false);
        }

        public void RenderStep(int idx, bool notifyLine)
        {
            _stackBody.Children.Clear();
            _heapBody.Children.Clear();

            if (_trace.Count == 0)
            {
                _stepLabel.Text = "第 0 / 0 步";
                Theme.SetRichText(_actionTitle, "無可模擬的執行步驟。", Theme.Text);
                _actionCode.Text = "";
                _stackBody.Children.Add(new TextBlock { Text = "空", Foreground = Theme.TextMuted, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 20, 0, 0) });
                _heapBody.Children.Add(new TextBlock { Text = "空", Foreground = Theme.TextMuted, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 20, 0, 0) });
                _consoleBody.Text = "（尚無輸出）";
                return;
            }

            _stepIdx = Math.Max(0, Math.Min(_trace.Count - 1, idx));
            _updatingSlider = true;
            _slider.Value = _stepIdx;
            _updatingSlider = false;

            var st = _trace[_stepIdx];
            _stepLabel.Text = string.Format("第 {0} / {1} 步", _stepIdx + 1, _trace.Count);
            Theme.SetRichText(_actionTitle, string.Format("**Step {0}（第 {1} 行）：**{2}", st.Step, st.LineNo, st.Action), Theme.Text);
            _actionCode.Text = st.Code;

            if (notifyLine && LineSelected != null)
            {
                LineSelected(st.LineNo);
            }

            // Stack Frames
            foreach (var fr in st.StackFrames)
            {
                _stackBody.Children.Add(new TextBlock
                {
                    Text = "Frame: " + fr.Name,
                    FontFamily = Theme.MonoFont,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = Theme.Indigo,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                if (fr.Vars.Count == 0)
                {
                    _stackBody.Children.Add(new TextBlock
                    {
                        Text = "此步驟尚未建立區域變數",
                        Foreground = Theme.TextMuted,
                        FontSize = 12,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 16, 0, 0)
                    });
                }
                else
                {
                    foreach (var v in fr.Vars)
                    {
                        var row = new DockPanel();
                        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                        left.Children.Add(new Border
                        {
                            Background = Theme.BrushHex("#3B82F6", 48),
                            CornerRadius = new CornerRadius(5),
                            Padding = new Thickness(6, 1, 6, 1),
                            Margin = new Thickness(0, 0, 6, 0),
                            Child = new TextBlock { Text = v.Type, FontFamily = Theme.MonoFont, FontSize = 10.5, Foreground = Theme.BrushHex("#93C5FD") }
                        });
                        left.Children.Add(new TextBlock
                        {
                            Text = v.Name,
                            FontFamily = Theme.MonoFont,
                            FontSize = 12.5,
                            FontWeight = FontWeights.Bold,
                            Foreground = Theme.TextBright,
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        row.Children.Add(left);

                        var valPill = new Border
                        {
                            Background = v.IsRef ? Theme.BrushHex("#FBBF24", 40) : Brushes.Transparent,
                            CornerRadius = new CornerRadius(6),
                            Padding = v.IsRef ? new Thickness(7, 2, 7, 2) : new Thickness(2, 0, 2, 0),
                            HorizontalAlignment = HorizontalAlignment.Right,
                            Child = new TextBlock
                            {
                                Text = v.Value,
                                FontFamily = Theme.MonoFont,
                                FontSize = 12.5,
                                FontWeight = FontWeights.Bold,
                                Foreground = v.IsRef ? Theme.Amber : Theme.Green
                            }
                        };
                        DockPanel.SetDock(valPill, Dock.Right);
                        row.Children.Add(valPill);

                        _stackBody.Children.Add(new Border
                        {
                            Background = Theme.PanelAltBg,
                            BorderBrush = Theme.Border,
                            BorderThickness = new Thickness(1),
                            CornerRadius = new CornerRadius(8),
                            Padding = new Thickness(10, 7, 10, 7),
                            Margin = new Thickness(0, 0, 0, 7),
                            Child = row
                        });
                    }
                }
            }

            // Heap Objects
            if (st.HeapObjects.Count == 0)
            {
                _heapBody.Children.Add(new TextBlock
                {
                    Text = "尚未透過 new / List.of 配置 Heap 物件",
                    Foreground = Theme.TextMuted,
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0)
                });
            }
            else
            {
                foreach (var h in st.HeapObjects)
                {
                    var hStack = new StackPanel();
                    var hHead = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                    hHead.Children.Add(new TextBlock { Text = h.Id, FontFamily = Theme.MonoFont, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Theme.Amber });
                    var typeTb = new TextBlock { Text = h.TypeName, FontFamily = Theme.MonoFont, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Theme.Primary, HorizontalAlignment = HorizontalAlignment.Right };
                    DockPanel.SetDock(typeTb, Dock.Right);
                    hHead.Children.Add(typeTb);
                    hStack.Children.Add(hHead);

                    hStack.Children.Add(new TextBlock { Text = h.Summary, FontSize = 11.5, Foreground = Theme.TextMuted, Margin = new Thickness(0, 0, 0, 4) });

                    foreach (var kv in h.Fields)
                    {
                        hStack.Children.Add(Theme.CreateRichText(kv.Key + " = **" + kv.Value + "**", 12, Theme.TextSub));
                    }

                    if (h.Items != null)
                    {
                        var wrap = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
                        if (h.Items.Count == 0)
                        {
                            wrap.Children.Add(CreateItemChip("(空集合)"));
                        }
                        else
                        {
                            for (int i = 0; i < h.Items.Count; i++)
                            {
                                wrap.Children.Add(CreateItemChip("[" + i + "] " + h.Items[i]));
                            }
                        }
                        hStack.Children.Add(wrap);
                    }

                    _heapBody.Children.Add(new Border
                    {
                        Background = Theme.PanelAltBg,
                        BorderBrush = h.Highlight ? Theme.Amber : Theme.BorderHi,
                        BorderThickness = new Thickness(h.Highlight ? 2 : 1),
                        CornerRadius = new CornerRadius(9),
                        Padding = new Thickness(11, 9, 11, 9),
                        Margin = new Thickness(0, 0, 0, 8),
                        Child = hStack
                    });
                }
            }

            // Console Output
            _consoleBody.Text = st.ConsoleOutput.Count > 0 ? string.Join("\n", st.ConsoleOutput.ToArray()) : "（此步驟尚未印出內容）";
        }

        private static Border CreateItemChip(string txt)
        {
            return new Border
            {
                Background = Theme.TopbarBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(0, 0, 5, 5),
                Child = new TextBlock { Text = txt, FontFamily = Theme.MonoFont, FontSize = 11.5, Foreground = Theme.GreenPale }
            };
        }
    }
}
