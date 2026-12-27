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
    /// TAB 5: Topic-Locked SQLite Comprehension Quiz View (100% Pure WPF).
    /// Supports Focus Concept Banner, A/B/C/D grading with color feedback, and live SM-2 mastery updates.
    /// </summary>
    public sealed class QuizView : ScrollViewer
    {
        private readonly Border _focusBanner;
        private readonly TextBlock _focusText;
        private readonly Border _progressCard;
        private readonly TextBlock _progressLabel;
        private readonly TextBlock _scoreLabel;
        private readonly Button _btnRegenerate;
        private readonly Grid _progressTrack;
        private readonly ColumnDefinition _progFillCol;
        private readonly ColumnDefinition _progRestCol;
        private readonly StackPanel _listPanel;

        private int _totalQuestions;
        private int _answeredCount;
        private int _correctCount;

        public event Func<QuizQuestion, int, QuizSubmitResult> AnswerSubmitted;
        public event Action RegenerateQuizRequested;

        public QuizView()
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            Padding = new Thickness(0, 0, 4, 16);

            var root = new StackPanel { Orientation = Orientation.Vertical };
            Content = root;

            _focusText = Theme.CreateRichText("", 12.8, Theme.BrushHex("#E0F2FE"));
            _focusBanner = new Border
            {
                Background = Theme.CreateGradient("#10304B", "#1E2252"),
                BorderBrush = Theme.BrushHex("#38BDF8", 120),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(13, 10, 13, 10),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed,
                Child = _focusText
            };
            root.Children.Add(_focusBanner);

            // Live Quiz Session Progress Bar + 1-Click Regenerate Randomized Quiz Button
            var progStack = new StackPanel();
            var progTop = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            _btnRegenerate = Theme.CreateButton("🎲 重新隨機出題", "secondary", true);
            _btnRegenerate.Padding = new Thickness(10, 4, 10, 4);
            _btnRegenerate.Margin = new Thickness(10, 0, 0, 0);
            _btnRegenerate.ToolTip = "依據目前程式碼與核心觀念，即時隨機智慧重新生成一組全新隨堂測驗！";
            _btnRegenerate.Click += (s, e) => { if (RegenerateQuizRequested != null) RegenerateQuizRequested(); };
            DockPanel.SetDock(_btnRegenerate, Dock.Right);
            progTop.Children.Add(_btnRegenerate);

            _scoreLabel = new TextBlock { Text = "答對 0 題", FontFamily = Theme.SansFont, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Theme.Green, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(_scoreLabel, Dock.Right);
            progTop.Children.Add(_scoreLabel);

            _progressLabel = new TextBlock { Text = "作答進度：0 / 0 題", FontFamily = Theme.SansFont, FontSize = 12.2, FontWeight = FontWeights.Bold, Foreground = Theme.TextBright, VerticalAlignment = VerticalAlignment.Center };
            progTop.Children.Add(_progressLabel);
            progStack.Children.Add(progTop);

            _progressTrack = new Grid { Height = 6 };
            _progFillCol = new ColumnDefinition { Width = new GridLength(0, GridUnitType.Star) };
            _progRestCol = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            _progressTrack.ColumnDefinitions.Add(_progFillCol);
            _progressTrack.ColumnDefinitions.Add(_progRestCol);
            var trackBg = new Border { Background = Theme.Bg, CornerRadius = new CornerRadius(3) };
            Grid.SetColumnSpan(trackBg, 2);
            _progressTrack.Children.Add(trackBg);
            var fillBar = new Border { Background = Theme.MasteryFillBg, CornerRadius = new CornerRadius(3) };
            Grid.SetColumn(fillBar, 0);
            _progressTrack.Children.Add(fillBar);
            progStack.Children.Add(_progressTrack);

            _progressCard = new Border
            {
                Background = Theme.TopbarBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12, 9, 12, 9),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed,
                Child = progStack
            };
            root.Children.Add(_progressCard);

            root.Children.Add(new TextBlock
            {
                Text = "✨ 題目皆依據您目前貼上的程式碼結構、變數數值、UML 與核心觀念即時「隨機智慧生成」（每次皆重洗選項與出題角度，非寫死題庫），作答後自動更新 SM-2 記憶曲線與 XP。",
                Foreground = Theme.TextMuted,
                FontFamily = Theme.SansFont,
                FontSize = 12.2,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            _listPanel = new StackPanel { Orientation = Orientation.Vertical };
            root.Children.Add(_listPanel);
        }

        public void Render(List<QuizQuestion> quizList, FocusConceptBanner focusConcept)
        {
            _listPanel.Children.Clear();
            _totalQuestions = quizList != null ? quizList.Count : 0;
            _answeredCount = 0;
            _correctCount = 0;
            UpdateProgressBar();

            if (focusConcept != null && !string.IsNullOrEmpty(focusConcept.Name))
            {
                Theme.SetRichText(_focusText,
                    string.Format("**🎯 專題特訓模式：【{0}】**\n📌 學習重點：{1}", focusConcept.Name, focusConcept.FocusPoints ?? ""),
                    Theme.BrushHex("#E0F2FE"));
                _focusBanner.Visibility = Visibility.Visible;
            }
            else
            {
                _focusBanner.Visibility = Visibility.Collapsed;
            }

            if (quizList == null || quizList.Count == 0)
            {
                _progressCard.Visibility = Visibility.Collapsed;
                _listPanel.Children.Add(new TextBlock
                {
                    Text = "解析程式碼後將自動從 SQLite 智慧題庫抽取對應考題。",
                    Foreground = Theme.TextMuted,
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 24, 0, 0)
                });
                return;
            }

            _progressCard.Visibility = Visibility.Visible;
            for (int qi = 0; qi < quizList.Count; qi++)
            {
                _listPanel.Children.Add(BuildQuizCard(quizList[qi], qi));
            }
        }

        private void UpdateProgressBar()
        {
            _progressLabel.Text = string.Format("作答進度：{0} / {1} 題", _answeredCount, _totalQuestions);
            _scoreLabel.Text = _answeredCount == _totalQuestions && _totalQuestions > 0
                ? string.Format("🎉 本回完成！答對 {0} / {1} 題", _correctCount, _totalQuestions)
                : string.Format("答對 {0} 題", _correctCount);
            double ratio = _totalQuestions > 0 ? ((double)_answeredCount / _totalQuestions) : 0.0;
            _progFillCol.Width = new GridLength(ratio, GridUnitType.Star);
            _progRestCol.Width = new GridLength(Math.Max(0.0001, 1.0 - ratio), GridUnitType.Star);
        }

        private Border BuildQuizCard(QuizQuestion q, int qi)
        {
            var stack = new StackPanel();

            // Meta tags
            var metaRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            var cTag = Theme.CreateChip("🏷️ " + (q.ConceptName ?? q.ConceptId), Theme.BrushHex("#38BDF8", 46), Theme.SkyLight, Theme.BrushHex("#38BDF8", 110), 11);
            cTag.Margin = new Thickness(0, 0, 7, 0);
            metaRow.Children.Add(cTag);
            string tagLbl = !string.IsNullOrEmpty(q.QuizTag) ? q.QuizTag : "隨機智慧生成";
            metaRow.Children.Add(Theme.CreateChip("✨ Lv." + q.Difficulty + "・" + tagLbl, Theme.BrushHex("#A78BFA", 42), Theme.PurplePale, Theme.BrushHex("#A78BFA", 95), 10.5));
            stack.Children.Add(metaRow);

            // Question text
            var qTb = Theme.CreateRichText(string.Format("**Q{0}.** {1}", qi + 1, q.Question), 13.8, Theme.TextBright);
            qTb.Margin = new Thickness(0, 0, 0, 10);
            stack.Children.Add(qTb);

            // Option buttons
            var optButtons = new List<Button>();
            var fbText = Theme.CreateRichText("", 12.5, Theme.Text);
            var fbBox = new Border
            {
                Background = Theme.BrushHex("#0F172A", 215),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 9, 11, 9),
                Margin = new Thickness(0, 10, 0, 0),
                Visibility = Visibility.Collapsed,
                Child = fbText
            };

            for (int oi = 0; oi < q.Options.Count; oi++)
            {
                char letter = (char)('A' + oi);
                var optContent = Theme.CreateRichText(letter + ". " + q.Options[oi], 13, Theme.Text);
                var btn = new Button
                {
                    Content = optContent,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(12, 9, 12, 9),
                    Margin = new Thickness(0, 0, 0, 7),
                    Cursor = Cursors.Hand
                };
                Theme.ApplyButtonTemplate(btn, Theme.TopbarBg, Theme.BrushHex("#17324F"), Theme.Border, Theme.Text, 8);
                optButtons.Add(btn);

                int chosenIdx = oi;
                btn.Click += (s, e) =>
                {
                    foreach (var b in optButtons) b.IsEnabled = false;
                    bool isCorrect = chosenIdx == q.AnswerIndex;
                    _answeredCount++;
                    if (isCorrect) _correctCount++;
                    UpdateProgressBar();

                    Theme.ApplyButtonTemplate(btn,
                        isCorrect ? Theme.BrushHex("#34D399", 52) : Theme.BrushHex("#FB7185", 52),
                        isCorrect ? Theme.BrushHex("#34D399", 52) : Theme.BrushHex("#FB7185", 52),
                        isCorrect ? Theme.Green : Theme.Rose,
                        Theme.TextBright, 8);

                    if (!isCorrect && q.AnswerIndex >= 0 && q.AnswerIndex < optButtons.Count)
                    {
                        var rightBtn = optButtons[q.AnswerIndex];
                        Theme.ApplyButtonTemplate(rightBtn, Theme.BrushHex("#34D399", 52), Theme.BrushHex("#34D399", 52), Theme.Green, Theme.TextBright, 8);
                    }

                    QuizSubmitResult res = AnswerSubmitted != null ? AnswerSubmitted(q, chosenIdx) : null;
                    string statusLine = isCorrect
                        ? string.Format("**✅ 答對了！（+{0} XP）**", res != null ? res.XpGained : 25)
                        : string.Format("**❌ 再想一下！（+{0} XP）**", res != null ? res.XpGained : 5);

                    string sm2Line = res != null
                        ? string.Format(CultureInfo.InvariantCulture, "\n📊 觀念「{0}」熟練度更新為 **{1}%**｜SM-2 下次複習間隔：{2} 天", res.ConceptName, res.MasteryScore, res.Sm2IntervalDays)
                        : "";

                    Theme.SetRichText(fbText, statusLine + "\n" + q.Explanation + sm2Line, Theme.TextSub);
                    fbBox.BorderBrush = isCorrect ? Theme.Green : Theme.Rose;
                    fbBox.Visibility = Visibility.Visible;
                };

                stack.Children.Add(btn);
            }

            stack.Children.Add(fbBox);

            return new Border
            {
                Background = Theme.PanelAltBg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 14),
                Child = stack
            };
        }
    }
}
