using QuizPlatform.Models;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace QuizPlatform.pWindows
{
    /// <summary>
    /// Логика взаимодействия для TestTakingWindow.xaml
    /// </summary>
    public partial class TestTakingWindow : Window
    {
        private readonly User _student;
        private readonly Test _test;
        private readonly List<Question> _questions;
        private readonly Dictionary<int, List<AnswerOption>> _options = new();
        private readonly Dictionary<int, string> _answers = new();
        private readonly int _attemptId;
        private int _idx;
        private readonly DispatcherTimer _timer = new();
        private DateTime _deadline;
        private bool _finished;
        private string? _resultText;

        public TestTakingWindow(User student, Test test)
        {
            InitializeComponent();
            _student = student;
            _test = test;
            _questions = App.Db.GetQuestionsByTest(test.Id);
            foreach (var q in _questions) _options[q.Id] = App.Db.GetOptionsByQuestion(q.Id);

            _attemptId = App.Db.StartAttempt(test.Id, student.Id);
            _deadline = DateTime.Now.AddMinutes(test.TimeLimitMinutes);

            LblTitle.Text = test.Title;
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, a) =>
            {
                if ((_deadline - DateTime.Now) <= TimeSpan.Zero)
                {
                    Finish();
                    ShowResultAndClose();
                }
                else LblTimer.Text = (_deadline - DateTime.Now).ToString(@"mm\:ss");
            };
            _timer.Start();
            this.Closing += TestTakingWindow_Closing;

            if (_questions.Count == 0)
            {
                LblTitle.Text = test.Title;
                TxtQuestion.Text = "В этом тесте нет вопросов.";
                return;
            }

            RenderQuestion();
        }

        private void TestTakingWindow_Closing(object? sender, CancelEventArgs e)
        {
            if (!_finished && _timer.IsEnabled)
            {
                if (MessageBox.Show("Выйти? Попытка будет завершена.", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    Finish();
                    MessageBox.Show(_resultText!);
                }
                else
                    e.Cancel = true;
            }
        }

        private bool _loadingQuestion;

        private void RenderQuestion()
        {
            if (_idx < 0 || _idx >= _questions.Count) return;
            var q = _questions[_idx];
            var options = _options.TryGetValue(q.Id, out var found) ? found : new List<AnswerOption>();

            _loadingQuestion = true;
            TxtQuestion.Text = $"Вопрос {_idx + 1} из {_questions.Count}: {q.Text}";
            TxtOpenAnswer.Visibility = Visibility.Collapsed;
            OptionsScroller.Visibility = Visibility.Collapsed;
            OptionsHost.Children.Clear();

            if (q.Type == "open")
            {
                TxtOpenAnswer.Visibility = Visibility.Visible;
                TxtOpenAnswer.Text = _answers.TryGetValue(q.Id, out var v) ? v : "";
            }
            else
            {
                OptionsScroller.Visibility = Visibility.Visible;
                if (options.Count == 0)
                {
                    OptionsHost.Children.Add(new TextBlock
                    {
                        Text = "Для этого вопроса нет вариантов ответа.",
                        Foreground = Brushes.Gray,
                        FontSize = 14
                    });
                }
                else if (q.Type == "single")
                {
                    var selected = _answers.TryGetValue(q.Id, out var v) ? v : "";
                    foreach (var o in options)
                    {
                        var optionId = o.Id;
                        var rb = new RadioButton
                        {
                            Content = o.Text,
                            GroupName = "answer-" + q.Id,
                            Tag = optionId,
                            Margin = new Thickness(0, 4, 0, 4),
                            FontSize = 14,
                            HorizontalAlignment = HorizontalAlignment.Left
                        };
                        rb.Checked += (_, _) =>
                        {
                            if (!_loadingQuestion) _answers[q.Id] = optionId.ToString();
                        };
                        OptionsHost.Children.Add(rb);
                        rb.IsChecked = selected == optionId.ToString();
                    }
                }
                else
                {
                    var current = _answers.TryGetValue(q.Id, out var v) ? v.Split(';', StringSplitOptions.RemoveEmptyEntries).ToHashSet() : new HashSet<string>();
                    foreach (var o in options)
                    {
                        var optionId = o.Id;
                        var cb = new CheckBox
                        {
                            Content = o.Text,
                            Tag = optionId,
                            IsChecked = current.Contains(optionId.ToString()),
                            Margin = new Thickness(0, 4, 0, 4),
                            FontSize = 14,
                            HorizontalAlignment = HorizontalAlignment.Left
                        };
                        cb.Checked += (_, _) => { if (!_loadingQuestion) StoreMultiAnswer(q.Id); };
                        cb.Unchecked += (_, _) => { if (!_loadingQuestion) StoreMultiAnswer(q.Id); };
                        OptionsHost.Children.Add(cb);
                    }
                }
            }

            _loadingQuestion = false;
        }

        private void StoreMultiAnswer(int questionId)
        {
            var ids = OptionsHost.Children.OfType<CheckBox>()
                .Where(c => c.IsChecked == true && c.Tag is int)
                .Select(c => c.Tag.ToString());
            _answers[questionId] = string.Join(";", ids!);
        }

        private void OnPrev(object s, RoutedEventArgs e)
        {
            if (_questions.Count == 0 || _idx <= 0) return;
            CaptureCurrentAnswer();
            _idx--;
            RenderQuestion();
        }

        private void OnNext(object s, RoutedEventArgs e)
        {
            if (_questions.Count == 0 || _idx >= _questions.Count - 1) return;
            CaptureCurrentAnswer();
            _idx++;
            RenderQuestion();
        }

        private void OnFinish(object s, RoutedEventArgs e)
        {
            if (MessageBox.Show("Завершить тест?", "", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                Finish();
                ShowResultAndClose();
            }
        }

        private void CaptureCurrentAnswer()
        {
            if (_questions.Count == 0 || _idx < 0 || _idx >= _questions.Count) return;
            var q = _questions[_idx];

            if (q.Type == "open")
            {
                _answers[q.Id] = TxtOpenAnswer.Text;
                return;
            }

            if (q.Type == "single")
            {
                var selected = OptionsHost.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true);
                if (selected?.Tag is int id) _answers[q.Id] = id.ToString();
                return;
            }

            StoreMultiAnswer(q.Id);
        }

        private void ShowResultAndClose()
        {
            MessageBox.Show(_resultText!);
            Close();
        }

        private void Finish()
        {
            if (_finished) return;
            _finished = true;
            _timer.Stop();

            CaptureCurrentAnswer();

            int score = 0, max = 0;
            foreach (var q in _questions)
            {
                max += q.Points;
                bool correct = false;
                _answers.TryGetValue(q.Id, out var ans);
                ans ??= "";

                if (q.Type == "single")
                {
                    correct = _options[q.Id].Any(o => o.Id.ToString() == ans && o.IsCorrect);
                }
                else if (q.Type == "multiple")
                {
                    var correctIds = _options[q.Id].Where(o => o.IsCorrect).Select(o => o.Id.ToString()).OrderBy(x => x);
                    var userIds = ans.Split(';', StringSplitOptions.RemoveEmptyEntries).OrderBy(x => x);
                    correct = correctIds.SequenceEqual(userIds);
                }
                else
                {
                    var correctText = _options[q.Id].FirstOrDefault(o => o.IsCorrect)?.Text ?? "";
                    correct = string.Equals(ans.Trim(), correctText.Trim(), StringComparison.OrdinalIgnoreCase);
                }

                int earned = correct ? q.Points : 0;
                score += earned;
                App.Db.SaveUserAnswer(new UserAnswer { AttemptId = _attemptId, QuestionId = q.Id, Value = ans, IsCorrect = correct, EarnedPoints = earned });
            }

            App.Db.FinishAttempt(_attemptId, score, max);
            _resultText = $"Тест завершён!\nРезультат: {score} из {max}";
        }
    }
}