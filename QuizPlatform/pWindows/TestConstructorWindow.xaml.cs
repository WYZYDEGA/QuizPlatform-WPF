using QuizPlatform.Models;
using System.Windows;
using System.Windows.Controls;

namespace QuizPlatform.pWindows
{
    /// <summary>
    /// Логика взаимодействия для TestConstructorWindow.xaml
    /// </summary>
    public partial class TestConstructorWindow : Window
    {
        private readonly User _user;
        private int? _currentTestId;
        private readonly List<DraftOption> _draftOptions = new();

        public TestConstructorWindow(User u)
        {
            InitializeComponent();
            _user = u;
            CbType.SelectedIndex = 0;
            UpdateTypeVisibility();
        }

        private void CbType_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateTypeVisibility();

        private void UpdateTypeVisibility()
        {
            if (CbType.SelectedItem is ComboBoxItem item)
            {
                var type = item.Tag?.ToString();
                LblOpenAnswer.Visibility = type == "open" ? Visibility.Visible : Visibility.Collapsed;
                TxtCorrectAnswer.Visibility = type == "open" ? Visibility.Visible : Visibility.Collapsed;

                var choice = type == "open" ? Visibility.Collapsed : Visibility.Visible;
                LblOptions.Visibility = choice;
                LbOptions.Visibility = choice;
                TxtOptText.Visibility = choice;
                ChkCorrect.Visibility = choice;
                if (BtnAddOption != null) BtnAddOption.Visibility = choice;
                if (BtnDelOption != null) BtnDelOption.Visibility = choice;
            }
        }

        private void OnSaveTest(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtTitle.Text)) { MessageBox.Show("Введите название теста"); return; }
            var t = new Test
            {
                AuthorId = _user.Id,
                Title = TxtTitle.Text,
                Description = TxtDesc.Text,
                TimeLimitMinutes = int.TryParse(TxtTime.Text, out var m) ? m : 30
            };

            if (_currentTestId == null)
            {
                _currentTestId = App.Db.CreateTest(t);
                MessageBox.Show($"Тест создан (ID={_currentTestId})");
            }
            else
            {
                t.Id = _currentTestId.Value;
                App.Db.UpdateTest(t);
                MessageBox.Show("Тест обновлён");
            }
        }

        private void OnAddQuestion(object sender, RoutedEventArgs e)
        {
            if (_currentTestId == null) { MessageBox.Show("Сначала сохраните тест"); return; }
            ClearQuestionForm();
        }
        private void OnDelQuestion(object sender, RoutedEventArgs e)
        {
            if (_currentTestId == null || LbQuestions.SelectedItem is not Question q) return;
            if (MessageBox.Show($"Удалить вопрос?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                App.Db.DeleteQuestion(q.Id);
                RefreshQuestions();
            }
        }
        private void OnSaveQuestion(object sender, RoutedEventArgs e)
        {
            if (_currentTestId == null) { MessageBox.Show("Сначала сохраните тест"); return; }
            if (string.IsNullOrWhiteSpace(TxtQText.Text)) { MessageBox.Show("Введите текст вопроса"); return; }

            var type = ((ComboBoxItem)CbType.SelectedItem).Tag.ToString()!;
            if (type == "open")
            {
                if (string.IsNullOrWhiteSpace(TxtCorrectAnswer.Text))
                {
                    MessageBox.Show("Введите правильный ответ");
                    return;
                }
            }
            else if (_draftOptions.Count == 0)
            {
                MessageBox.Show("Добавьте варианты ответа, затем сохраните вопрос");
                return;
            }

            var q = new Question { TestId = _currentTestId.Value, Text = TxtQText.Text, Type = type, Points = int.TryParse(TxtPoints.Text, out var p) ? p : 1 };
            var questionId = App.Db.CreateQuestion(q);

            if (type == "open")
            {
                App.Db.CreateAnswerOption(new AnswerOption { QuestionId = questionId, Text = TxtCorrectAnswer.Text.Trim(), IsCorrect = true });
            }
            else
            {
                foreach (var draft in _draftOptions)
                    App.Db.CreateAnswerOption(new AnswerOption { QuestionId = questionId, Text = draft.Text, IsCorrect = draft.IsCorrect });
            }

            MessageBox.Show("Вопрос добавлен");
            RefreshQuestions();
            ClearQuestionForm();
        }

        private void OnAddOption(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtOptText.Text)) return;

            _draftOptions.Add(new DraftOption { Text = TxtOptText.Text.Trim(), IsCorrect = ChkCorrect.IsChecked == true });
            TxtOptText.Text = "";
            ChkCorrect.IsChecked = false;
            RefreshOptions();
        }

        private void OnDelOption(object sender, RoutedEventArgs e)
        {
            if (LbOptions.SelectedItem is not DraftOption draft) return;
            _draftOptions.Remove(draft);
            RefreshOptions();
        }

        private void ClearQuestionForm()
        {
            TxtQText.Text = "";
            TxtPoints.Text = "1";
            TxtCorrectAnswer.Text = "";
            TxtOptText.Text = "";
            ChkCorrect.IsChecked = false;
            _draftOptions.Clear();
            RefreshOptions();
        }

        private void RefreshQuestions()
        {
            if (_currentTestId is int testId)
                LbQuestions.ItemsSource = App.Db.GetQuestionsByTest(testId);
        }

        private void RefreshOptions()
        {
            LbOptions.ItemsSource = null;
            LbOptions.ItemsSource = _draftOptions.ToList();
        }
    }

    public class DraftOption
    {
        public string Text { get; set; } = "";
        public bool IsCorrect { get; set; }
        public string Display => $"{(IsCorrect ? "[✓]" : "[ ]")} {Text}";
    }
}