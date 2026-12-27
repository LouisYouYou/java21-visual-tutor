using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Java21VisualTutorWpf.UI
{
    public static class Theme
    {
        public static readonly FontFamily SansFont = new FontFamily("Segoe UI, Microsoft JhengHei UI, Microsoft JhengHei");
        public static readonly FontFamily MonoFont = new FontFamily("Cascadia Code, Consolas, Courier New");

        public static readonly SolidColorBrush Bg = BrushHex("#0A101E");
        public static readonly SolidColorBrush BgElev = BrushHex("#101726");
        public static readonly SolidColorBrush TopbarBg = BrushHex("#0D1526");
        public static readonly SolidColorBrush TitlebarBg = BrushHex("#0C1324");
        public static readonly SolidColorBrush PanelBg = BrushHex("#131C30");
        public static readonly SolidColorBrush PanelAltBg = BrushHex("#19243B");
        public static readonly SolidColorBrush PanelHeadBg = BrushHex("#101829");
        public static readonly SolidColorBrush StageBg = BrushHex("#090F1D");
        public static readonly SolidColorBrush InputBg = BrushHex("#0D1526");
        public static readonly SolidColorBrush EditorBg = BrushHex("#090E1A");
        public static readonly SolidColorBrush GutterBg = BrushHex("#0C1322");

        public static readonly SolidColorBrush Border = BrushHex("#24334E");
        public static readonly SolidColorBrush BorderHi = BrushHex("#3B5280");

        public static readonly SolidColorBrush Text = BrushHex("#E2E8F0");
        public static readonly SolidColorBrush TextBright = BrushHex("#F8FAFC");
        public static readonly SolidColorBrush TextMuted = BrushHex("#94A3B8");
        public static readonly SolidColorBrush TextSub = BrushHex("#CBD5E1");

        public static readonly SolidColorBrush Primary = BrushHex("#38BDF8");
        public static readonly SolidColorBrush PrimaryStrong = BrushHex("#0EA5E9");
        public static readonly SolidColorBrush SkyLight = BrushHex("#7DD3FC");
        public static readonly SolidColorBrush SkyPale = BrushHex("#BAE6FD");
        public static readonly SolidColorBrush Indigo = BrushHex("#818CF8");
        public static readonly SolidColorBrush IndigoPale = BrushHex("#C7D2FE");
        public static readonly SolidColorBrush Purple = BrushHex("#A78BFA");
        public static readonly SolidColorBrush PurplePale = BrushHex("#DDD6FE");
        public static readonly SolidColorBrush Green = BrushHex("#34D399");
        public static readonly SolidColorBrush GreenPale = BrushHex("#A7F3D0");
        public static readonly SolidColorBrush Amber = BrushHex("#FBBF24");
        public static readonly SolidColorBrush AmberPale = BrushHex("#FDE68A");
        public static readonly SolidColorBrush Rose = BrushHex("#FB7185");
        public static readonly SolidColorBrush RosePale = BrushHex("#FDA4AF");
        public static readonly SolidColorBrush CloseHoverRed = BrushHex("#E11D48");
        public static readonly SolidColorBrush Cyan = BrushHex("#22D3EE");
        public static readonly SolidColorBrush Orange = BrushHex("#FB923C");

        public static readonly LinearGradientBrush PrimaryButtonBg = CreateGradient("#0284C7", "#4F46E5");
        public static readonly LinearGradientBrush SuccessButtonBg = CreateGradient("#059669", "#0D9488");
        public static readonly LinearGradientBrush BrandLogoBg = CreateGradient("#38BDF8", "#6366F1");
        public static readonly LinearGradientBrush ActiveTabBg = CreateGradient("#1A3557", "#2A2B5E");
        public static readonly LinearGradientBrush XpFillBg = CreateGradient("#38BDF8", "#FBBF24");
        public static readonly LinearGradientBrush MasteryFillBg = CreateGradient("#38BDF8", "#34D399");
        public static readonly LinearGradientBrush BannerBg = CreateGradient("#12243B", "#1A2242");

        public static readonly Dictionary<string, string> CategoryLabels = new Dictionary<string, string>
        {
            { "package", "套件宣告" },
            { "import", "匯入函式庫" },
            { "annotation", "編譯標註" },
            { "record", "Java 21 Record" },
            { "class", "類別藍圖" },
            { "field", "成員欄位" },
            { "constructor", "建構子" },
            { "method", "方法宣告" },
            { "method_call", "方法呼叫" },
            { "ui_config", "視窗 / UI 設定" },
            { "variable", "變數操作" },
            { "collection", "集合操作" },
            { "loop", "迴圈控制" },
            { "decision", "條件／模式分流" },
            { "exception", "例外保護" },
            { "io", "輸出入 I/O" },
            { "return", "方法回傳" },
            { "stream", "Stream 管線" },
            { "thread", "虛擬執行緒" },
            { "statement", "程式敘述" }
        };

        public static Color ColorHex(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static SolidColorBrush BrushHex(string hex, byte alpha = 255)
        {
            Color c = ColorHex(hex);
            if (alpha < 255) c.A = alpha;
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static LinearGradientBrush CreateGradient(string hex1, string hex2)
        {
            var g = new LinearGradientBrush(ColorHex(hex1), ColorHex(hex2), new Point(0, 0), new Point(1, 1));
            g.Freeze();
            return g;
        }

        public static string GetCategoryLabel(string cat)
        {
            string lbl;
            return (!string.IsNullOrEmpty(cat) && CategoryLabels.TryGetValue(cat, out lbl)) ? lbl : "程式敘述";
        }

        /// <summary>
        /// Registers global dark-theme WPF styles (slim dark ScrollBars &amp; dark ComboBox items) into Window.Resources.
        /// Uses XamlReader.Parse for Track's DecreaseRepeatButton/Thumb/IncreaseRepeatButton properties.
        /// </summary>
        public static void ApplyGlobalDarkResources(ResourceDictionary resources)
        {
            if (resources == null) return;

            const string scrollBarStyleXaml = @"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
       TargetType='{x:Type ScrollBar}'>
  <Setter Property='Background' Value='#0B1120'/>
  <Setter Property='Width' Value='10'/>
  <Setter Property='MinWidth' Value='10'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='{x:Type ScrollBar}'>
        <Border Background='#0B1120' CornerRadius='4'>
          <Track x:Name='PART_Track' IsDirectionReversed='True'>
            <Track.DecreaseRepeatButton>
              <RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/>
            </Track.DecreaseRepeatButton>
            <Track.Thumb>
              <Thumb>
                <Thumb.Template>
                  <ControlTemplate TargetType='{x:Type Thumb}'>
                    <Border x:Name='tb' Background='#334155' CornerRadius='4' Margin='2,1,2,1'/>
                    <ControlTemplate.Triggers>
                      <Trigger Property='IsMouseOver' Value='True'>
                        <Setter TargetName='tb' Property='Background' Value='#38BDF8'/>
                      </Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
            <Track.IncreaseRepeatButton>
              <RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/>
            </Track.IncreaseRepeatButton>
          </Track>
        </Border>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
  <Style.Triggers>
    <Trigger Property='Orientation' Value='Horizontal'>
      <Setter Property='Width' Value='Auto'/>
      <Setter Property='MinWidth' Value='0'/>
      <Setter Property='Height' Value='10'/>
      <Setter Property='MinHeight' Value='10'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='{x:Type ScrollBar}'>
            <Border Background='#0B1120' CornerRadius='4'>
              <Track x:Name='PART_Track' IsDirectionReversed='False'>
                <Track.DecreaseRepeatButton>
                  <RepeatButton Command='ScrollBar.PageLeftCommand' Opacity='0' Focusable='False'/>
                </Track.DecreaseRepeatButton>
                <Track.Thumb>
                  <Thumb>
                    <Thumb.Template>
                      <ControlTemplate TargetType='{x:Type Thumb}'>
                        <Border x:Name='tb' Background='#334155' CornerRadius='4' Margin='1,2,1,2'/>
                        <ControlTemplate.Triggers>
                          <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='tb' Property='Background' Value='#38BDF8'/>
                          </Trigger>
                        </ControlTemplate.Triggers>
                      </ControlTemplate>
                    </Thumb.Template>
                  </Thumb>
                </Track.Thumb>
                <Track.IncreaseRepeatButton>
                  <RepeatButton Command='ScrollBar.PageRightCommand' Opacity='0' Focusable='False'/>
                </Track.IncreaseRepeatButton>
              </Track>
            </Border>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Trigger>
  </Style.Triggers>
</Style>";

            resources[typeof(ScrollBar)] = (Style)XamlReader.Parse(scrollBarStyleXaml);

            // Dark ComboBoxItem Style
            var cbiStyle = new Style(typeof(ComboBoxItem));
            cbiStyle.Setters.Add(new Setter(Control.BackgroundProperty, TopbarBg));
            cbiStyle.Setters.Add(new Setter(Control.ForegroundProperty, Text));
            cbiStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 6, 10, 6)));
            cbiStyle.Setters.Add(new Setter(Control.FontFamilyProperty, SansFont));
            cbiStyle.Setters.Add(new Setter(Control.FontSizeProperty, 12.2));
            var cbiTpl = new ControlTemplate(typeof(ComboBoxItem));
            var cbiBd = new FrameworkElementFactory(typeof(System.Windows.Controls.Border));
            cbiBd.Name = "cbiBd";
            cbiBd.SetValue(System.Windows.Controls.Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            cbiBd.SetValue(System.Windows.Controls.Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            var cbiCp = new FrameworkElementFactory(typeof(ContentPresenter));
            cbiBd.AppendChild(cbiCp);
            cbiTpl.VisualTree = cbiBd;
            var cbiHover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            cbiHover.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty, BrushHex("#1E3A5F"), "cbiBd"));
            cbiHover.Setters.Add(new Setter(Control.ForegroundProperty, TextBright));
            cbiTpl.Triggers.Add(cbiHover);
            var cbiSel = new Trigger { Property = ComboBoxItem.IsSelectedProperty, Value = true };
            cbiSel.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty, BrushHex("#172C49"), "cbiBd"));
            cbiSel.Setters.Add(new Setter(Control.ForegroundProperty, SkyLight));
            cbiTpl.Triggers.Add(cbiSel);
            cbiStyle.Setters.Add(new Setter(Control.TemplateProperty, cbiTpl));
            resources[typeof(ComboBoxItem)] = cbiStyle;
        }

        /// <summary>
        /// Applies a crisp dark-mode ControlTemplate to a WPF ComboBox.
        /// </summary>
        public static void ApplyDarkComboBoxTemplate(ComboBox combo)
        {
            combo.Background = InputBg;
            combo.Foreground = Text;
            combo.BorderBrush = BorderHi;
            combo.BorderThickness = new Thickness(1);

            const string comboTplXaml = @"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                 TargetType='{x:Type ComboBox}'>
  <Grid>
    <ToggleButton x:Name='ToggleButton' Focusable='False' ClickMode='Press'
                  IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
      <ToggleButton.Template>
        <ControlTemplate TargetType='{x:Type ToggleButton}'>
          <Border x:Name='tbBd' Background='#0F172A' BorderBrush='#3B5280' BorderThickness='1' CornerRadius='7'>
            <DockPanel>
              <TextBlock DockPanel.Dock='Right' Text='▾' Foreground='#7DD3FC' FontSize='12' Margin='4,0,9,0' VerticalAlignment='Center'/>
              <Grid/>
            </DockPanel>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='tbBd' Property='BorderBrush' Value='#38BDF8'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </ToggleButton.Template>
    </ToggleButton>
    <ContentPresenter x:Name='ContentSite' IsHitTestVisible='False'
                      Content='{TemplateBinding SelectionBoxItem}'
                      ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                      Margin='10,3,24,3' VerticalAlignment='Center' HorizontalAlignment='Left'
                      TextElement.Foreground='#E2E8F0'/>
    <Popup x:Name='Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}'
           AllowsTransparency='True' Focusable='False' PopupAnimation='Slide'>
      <Border Background='#0F172A' BorderBrush='#38BDF8' BorderThickness='1' CornerRadius='8'
              MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}'
              MaxHeight='320' Margin='0,2,0,0'>
        <ScrollViewer VerticalScrollBarVisibility='Auto'>
          <ItemsPresenter/>
        </ScrollViewer>
      </Border>
    </Popup>
  </Grid>
</ControlTemplate>";

            combo.Template = (ControlTemplate)XamlReader.Parse(comboTplXaml);
        }

        /// <summary>
        /// Renders a crisp, font-independent pure WPF vector icon for window caption controls
        /// ("minimize", "maximize", "restore", "close") so icons never turn into tofu boxes on any DPI/font setup.
        /// </summary>
        public static FrameworkElement CreateCaptionIcon(string iconKind)
        {
            var fgBinding = new Binding("Foreground")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1)
            };

            var canvas = new Canvas
            {
                Width = 12,
                Height = 12,
                SnapsToDevicePixels = true,
                IsHitTestVisible = false
            };

            if (iconKind == "minimize")
            {
                var line = new Line
                {
                    X1 = 1,
                    Y1 = 6.5,
                    X2 = 11,
                    Y2 = 6.5,
                    StrokeThickness = 1.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                line.SetBinding(Shape.StrokeProperty, fgBinding);
                canvas.Children.Add(line);
            }
            else if (iconKind == "maximize")
            {
                var rect = new Rectangle
                {
                    Width = 10,
                    Height = 10,
                    RadiusX = 1.2,
                    RadiusY = 1.2,
                    StrokeThickness = 1.35,
                    Fill = Brushes.Transparent
                };
                rect.SetBinding(Shape.StrokeProperty, fgBinding);
                Canvas.SetLeft(rect, 1);
                Canvas.SetTop(rect, 1);
                canvas.Children.Add(rect);
            }
            else if (iconKind == "restore")
            {
                // Back overlapping square (open L-cap so it never needs opaque fill)
                var backPath = new Path
                {
                    Data = Geometry.Parse("M 3.5,3 L 3.5,1 L 11,1 L 11,8.5 L 9,8.5"),
                    StrokeThickness = 1.3,
                    StrokeLineJoin = PenLineJoin.Round,
                    Fill = Brushes.Transparent
                };
                backPath.SetBinding(Shape.StrokeProperty, fgBinding);
                canvas.Children.Add(backPath);

                // Front square
                var frontRect = new Rectangle
                {
                    Width = 7.5,
                    Height = 7.5,
                    RadiusX = 1.0,
                    RadiusY = 1.0,
                    StrokeThickness = 1.35,
                    Fill = Brushes.Transparent
                };
                frontRect.SetBinding(Shape.StrokeProperty, fgBinding);
                Canvas.SetLeft(frontRect, 1);
                Canvas.SetTop(frontRect, 3.5);
                canvas.Children.Add(frontRect);
            }
            else // "close"
            {
                var cross = new Path
                {
                    Data = Geometry.Parse("M 1.5,1.5 L 10.5,10.5 M 10.5,1.5 L 1.5,10.5"),
                    StrokeThickness = 1.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                cross.SetBinding(Shape.StrokeProperty, fgBinding);
                canvas.Children.Add(cross);
            }

            return canvas;
        }

        /// <summary>
        /// Creates a native Windows-11 style caption button ("minimize", "maximize", "restore", "close")
        /// with pure WPF vector geometry for the unified dark title bar.
        /// </summary>
        public static Button CreateCaptionButton(string iconKind, string tooltip, bool isClose = false, double height = 50)
        {
            var btn = new Button
            {
                Content = CreateCaptionIcon(iconKind),
                Tag = iconKind,
                ToolTip = tooltip,
                Width = isClose ? 48 : 44,
                Height = height,
                Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };

            Brush normalBg = Brushes.Transparent;
            Brush hoverBg = isClose ? (Brush)CloseHoverRed : (Brush)BrushHex("#1E293B");
            Brush pressBg = isClose ? (Brush)BrushHex("#BE123C") : (Brush)BrushHex("#334155");
            Brush normalFg = Text;

            btn.Background = normalBg;
            btn.Foreground = normalFg;

            var tpl = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(System.Windows.Controls.Border));
            bd.Name = "cbd";
            bd.SetValue(System.Windows.Controls.Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            var tHover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            tHover.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty, hoverBg, "cbd"));
            tHover.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            tpl.Triggers.Add(tHover);

            var tPress = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
            tPress.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty, pressBg, "cbd"));
            tPress.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            tpl.Triggers.Add(tPress);

            btn.Template = tpl;
            return btn;
        }

        public static Button CreateButton(string text, string variant = "secondary", bool small = false)
        {
            var btn = new Button
            {
                Content = text,
                FontFamily = SansFont,
                FontSize = small ? 12 : 13,
                FontWeight = FontWeights.SemiBold,
                Padding = small ? new Thickness(10, 5, 10, 5) : new Thickness(12, 7, 12, 7),
                Cursor = Cursors.Hand,
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center
            };

            Brush normalBg;
            Brush hoverBg;
            Brush borderBrush;
            Brush fg;

            if (variant == "primary")
            {
                normalBg = PrimaryButtonBg;
                hoverBg = CreateGradient("#0EA5E9", "#6366F1");
                borderBrush = Brushes.Transparent;
                fg = Brushes.White;
            }
            else if (variant == "success")
            {
                normalBg = SuccessButtonBg;
                hoverBg = CreateGradient("#10B981", "#14B8A6");
                borderBrush = Brushes.Transparent;
                fg = Brushes.White;
            }
            else if (variant == "ghost")
            {
                normalBg = Brushes.Transparent;
                hoverBg = BrushHex("#1E293B");
                borderBrush = Border;
                fg = TextMuted;
            }
            else if (variant == "tab")
            {
                normalBg = BrushHex("#0F172A", 180);
                hoverBg = BrushHex("#1E293B");
                borderBrush = Border;
                fg = TextMuted;
            }
            else if (variant == "tab_active")
            {
                normalBg = ActiveTabBg;
                hoverBg = ActiveTabBg;
                borderBrush = Primary;
                fg = TextBright;
            }
            else
            {
                normalBg = PanelAltBg;
                hoverBg = BrushHex("#243352");
                borderBrush = BorderHi;
                fg = Text;
            }

            ApplyButtonTemplate(btn, normalBg, hoverBg, borderBrush, fg, 8);
            return btn;
        }

        public static void SetTabButtonState(Button btn, bool active)
        {
            ApplyButtonTemplate(
                btn,
                active ? ActiveTabBg : (Brush)BrushHex("#0F172A", 180),
                active ? ActiveTabBg : (Brush)BrushHex("#1E293B"),
                active ? (Brush)Primary : (Brush)Border,
                active ? (Brush)TextBright : (Brush)TextMuted,
                8);
        }

        public static void SetFilterPillState(Button btn, bool active)
        {
            ApplyButtonTemplate(
                btn,
                active ? BrushHex("#38BDF8", 52) : (Brush)BrushHex("#0F172A"),
                active ? BrushHex("#38BDF8", 70) : (Brush)BrushHex("#1E293B"),
                active ? (Brush)Primary : (Brush)Border,
                active ? (Brush)Primary : (Brush)TextMuted,
                14);
        }

        public static void ApplyButtonTemplate(Button btn, Brush bg, Brush hoverBg, Brush borderBrush, Brush fg, double cornerRadius)
        {
            btn.Background = bg;
            btn.BorderBrush = borderBrush;
            btn.Foreground = fg;

            var tpl = new ControlTemplate(typeof(Button));
            var bd = new FrameworkElementFactory(typeof(System.Windows.Controls.Border));
            bd.Name = "bd";
            bd.SetValue(System.Windows.Controls.Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(System.Windows.Controls.Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bd.SetValue(System.Windows.Controls.Border.BorderThicknessProperty, new Thickness(1));
            bd.SetValue(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
            bd.SetValue(System.Windows.Controls.Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, new TemplateBindingExtension(Button.HorizontalContentAlignmentProperty));
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, new TemplateBindingExtension(Button.VerticalContentAlignmentProperty));
            bd.AppendChild(cp);
            tpl.VisualTree = bd;

            var tHover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            tHover.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty, hoverBg, "bd"));
            tHover.Setters.Add(new Setter(System.Windows.Controls.Border.BorderBrushProperty, Primary, "bd"));
            tpl.Triggers.Add(tHover);

            var tDis = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            tDis.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
            tpl.Triggers.Add(tDis);

            btn.Template = tpl;
        }

        public static System.Windows.Controls.Border CreateChip(string text, Brush bg, Brush fg, Brush borderBrush = null, double fontSize = 11)
        {
            return new System.Windows.Controls.Border
            {
                Background = bg,
                BorderBrush = borderBrush ?? Brushes.Transparent,
                BorderThickness = borderBrush != null ? new Thickness(1) : new Thickness(0),
                CornerRadius = new CornerRadius(99),
                Padding = new Thickness(9, 3, 9, 3),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = text,
                    Foreground = fg,
                    FontFamily = SansFont,
                    FontSize = fontSize,
                    FontWeight = FontWeights.SemiBold
                }
            };
        }

        /// <summary>
        /// Creates a discoverable, interactive vertical GridSplitter with a sleek centered grip handle
        /// that glows sky-blue on hover so users immediately know panes can be resized.
        /// </summary>
        public static GridSplitter CreateStyledSplitter()
        {
            var gs = new GridSplitter
            {
                Width = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Stretch,
                ShowsPreview = false,
                Cursor = Cursors.SizeWE,
                ToolTip = "左右拖曳可自由調整程式碼編輯區與視覺解析區寬度"
            };

            const string gsXaml = @"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                 TargetType='{x:Type GridSplitter}'>
  <Grid Background='Transparent'>
    <Border x:Name='grip' Width='4' Height='48' CornerRadius='2'
            Background='#2B3C5A' HorizontalAlignment='Center' VerticalAlignment='Center'/>
  </Grid>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'>
      <Setter TargetName='grip' Property='Background' Value='#38BDF8'/>
      <Setter TargetName='grip' Property='Height' Value='72'/>
    </Trigger>
    <Trigger Property='IsDragging' Value='True'>
      <Setter TargetName='grip' Property='Background' Value='#7DD3FC'/>
      <Setter TargetName='grip' Property='Height' Value='96'/>
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>";

            gs.Template = (ControlTemplate)XamlReader.Parse(gsXaml);
            return gs;
        }

        private static ControlTemplate _darkTextBoxTemplate;

        public static TextBox CreateTextInput(string placeholder = "", bool small = false)
        {
            if (_darkTextBoxTemplate == null)
            {
                const string tbXaml = @"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                 TargetType='{x:Type TextBox}'>
  <Border x:Name='tbBorder' Background='{TemplateBinding Background}'
          BorderBrush='{TemplateBinding BorderBrush}'
          BorderThickness='{TemplateBinding BorderThickness}'
          CornerRadius='7' Padding='{TemplateBinding Padding}'>
    <Grid VerticalAlignment='Center'>
      <ScrollViewer x:Name='PART_ContentHost' Focusable='False' HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Hidden'/>
      <TextBlock x:Name='phText' Text='{TemplateBinding Tag}' Foreground='#64748B'
                 IsHitTestVisible='False' VerticalAlignment='Center' Margin='2,0,2,0'
                 TextTrimming='CharacterEllipsis' Visibility='Collapsed'/>
    </Grid>
  </Border>
  <ControlTemplate.Triggers>
    <MultiTrigger>
      <MultiTrigger.Conditions>
        <Condition Property='Text' Value=''/>
        <Condition Property='IsKeyboardFocused' Value='False'/>
      </MultiTrigger.Conditions>
      <Setter TargetName='phText' Property='Visibility' Value='Visible'/>
    </MultiTrigger>
    <Trigger Property='IsKeyboardFocused' Value='True'>
      <Setter TargetName='tbBorder' Property='BorderBrush' Value='#38BDF8'/>
    </Trigger>
    <Trigger Property='IsEnabled' Value='False'>
      <Setter TargetName='tbBorder' Property='Opacity' Value='0.55'/>
    </Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>";
                _darkTextBoxTemplate = (ControlTemplate)XamlReader.Parse(tbXaml);
            }

            return new TextBox
            {
                Background = InputBg,
                Foreground = Text,
                CaretBrush = Primary,
                BorderBrush = Border,
                BorderThickness = new Thickness(1),
                FontFamily = SansFont,
                FontSize = small ? 12.2 : 12.8,
                Padding = small ? new Thickness(8, 5, 8, 5) : new Thickness(10, 6, 10, 6),
                VerticalContentAlignment = VerticalAlignment.Center,
                Tag = placeholder ?? "",
                Template = _darkTextBoxTemplate
            };
        }

        public static System.Windows.Controls.Border CreateCard(UIElement child, Brush bg = null, Brush borderBrush = null, Thickness? padding = null, double radius = 10)
        {
            return new System.Windows.Controls.Border
            {
                Background = bg ?? PanelAltBg,
                BorderBrush = borderBrush ?? Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(radius),
                Padding = padding ?? new Thickness(12, 10, 12, 10),
                Child = child
            };
        }

        /// <summary>
        /// Renders text containing **bold** and `inline code` markup into a native WPF TextBlock with rich Inlines.
        /// </summary>
        public static TextBlock CreateRichText(string text, double fontSize = 13, Brush defaultFg = null, bool wrap = true)
        {
            var tb = new TextBlock
            {
                FontFamily = SansFont,
                FontSize = fontSize,
                Foreground = defaultFg ?? Text,
                TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
                LineHeight = fontSize * 1.55
            };
            AppendRichInlines(tb.Inlines, text ?? "", defaultFg ?? Text);
            return tb;
        }

        public static void SetRichText(TextBlock tb, string text, Brush defaultFg = null)
        {
            tb.Inlines.Clear();
            AppendRichInlines(tb.Inlines, text ?? "", defaultFg ?? tb.Foreground ?? Text);
        }

        private static readonly Regex ReMarkup = new Regex(@"(\*\*[^*]+\*\*|`[^`]+`)", RegexOptions.Compiled);

        public static void AppendRichInlines(InlineCollection inlines, string text, Brush defaultFg)
        {
            if (string.IsNullOrEmpty(text)) return;
            int lastIdx = 0;
            foreach (Match m in ReMarkup.Matches(text))
            {
                if (m.Index > lastIdx)
                {
                    inlines.Add(new Run(text.Substring(lastIdx, m.Index - lastIdx)) { Foreground = defaultFg });
                }
                string tok = m.Value;
                if (tok.StartsWith("**") && tok.EndsWith("**") && tok.Length > 4)
                {
                    inlines.Add(new Run(tok.Substring(2, tok.Length - 4))
                    {
                        FontWeight = FontWeights.Bold,
                        Foreground = TextBright
                    });
                }
                else if (tok.StartsWith("`") && tok.EndsWith("`") && tok.Length > 2)
                {
                    inlines.Add(new Run(" " + tok.Substring(1, tok.Length - 2) + " ")
                    {
                        FontFamily = MonoFont,
                        Foreground = SkyLight,
                        Background = BrushHex("#0F172A")
                    });
                }
                lastIdx = m.Index + m.Length;
            }
            if (lastIdx < text.Length)
            {
                inlines.Add(new Run(text.Substring(lastIdx)) { Foreground = defaultFg });
            }
        }

        /// <summary>
        /// Native WPF vector Java cup brand icon (scalable).
        /// </summary>
        public static UIElement CreateBrandLogo(double size = 36)
        {
            var canvas = new Canvas { Width = 36, Height = 36 };
            canvas.Children.Add(new Rectangle
            {
                Width = 36, Height = 36, RadiusX = 10, RadiusY = 10,
                Fill = BrandLogoBg
            });
            canvas.Children.Add(new Path
            {
                Data = Geometry.Parse("M 11,22 C 11,25 14.2,26.8 18,26.8 C 21.8,26.8 25,25 25,22 L 25,16 L 11,16 Z"),
                Fill = BrushHex("#FFFFFF", 242)
            });
            canvas.Children.Add(new Path
            {
                Data = Geometry.Parse("M 25,17 L 27.2,17 A 2.2,2.2 0 0 1 27.2,21.4 L 25,21.4"),
                Stroke = Brushes.White,
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            canvas.Children.Add(new Path
            {
                Data = Geometry.Parse("M 15,12 C 15,10.4 16.5,9.9 16.5,8.4 M 19.5,12 C 19.5,10.4 21,9.9 21,8.4"),
                Stroke = AmberPale,
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
            if (Math.Abs(size - 36.0) > 0.1)
            {
                return new Viewbox { Width = size, Height = size, Child = canvas };
            }
            return canvas;
        }
    }
}
