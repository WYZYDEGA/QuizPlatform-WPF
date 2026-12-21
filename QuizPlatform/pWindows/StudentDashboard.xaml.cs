using Microsoft.Win32;
using QuizPlatform.Data;
using QuizPlatform.Models;
using System.Windows;

namespace QuizPlatform.pWindows
{
    /// <summary>
    /// Логика взаимодействия для StudentDashboard.xaml
    /// </summary>
    public partial class StudentDashboard : Window
    {
        private readonly User _user;
        public StudentDashboard(User u)
        {
            InitializeComponent();
            _user = u;
            LblName.Text = u.FullName;
            RefreshTests();
            RefreshAttempts();
        }

        private void RefreshTests() => DgTests.ItemsSource = App.Db.GetAllTests();
        private void OnRefreshTests(object s, RoutedEventArgs e) => RefreshTests();

        private void RefreshAttempts()
        {
            var attempts = App.Db.GetAttemptsByStudent(_user.Id);
            var tests = App.Db.GetAllTests().ToDictionary(t => t.Id, t => t.Title);
            DgAttempts.ItemsSource = attempts.Select(a => new
            {
                a.Id,
                TestTitle = tests.GetValueOrDefault(a.TestId, "?"),
                StartedAt = a.StartedAt.ToString("yyyy-MM-dd HH:mm"),
                FinishedAt = a.FinishedAt?.ToString("yyyy-MM-dd HH:mm") ?? "в процессе",
                ScoreText = $"{a.Score}/{a.MaxScore}"
            }).ToList();
        }

        private void OnStartTest(object sender, RoutedEventArgs e)
        {
            if (DgTests.SelectedItem is Test t)
            {
                var questions = App.Db.GetQuestionsByTest(t.Id);
                if (questions.Count == 0)
                {
                    MessageBox.Show("В этом тесте нет вопросов. Обратитесь к преподавателю.");
                    return;
                }

                var w = new TestTakingWindow(_user, t);
                w.Closed += (s, a) => RefreshAttempts();
                w.Show();
            }
            else MessageBox.Show("Выберите тест");
        }

        private void OnExportExcel(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "my_attempts.xlsx" };
            if (dlg.ShowDialog() == true)
            {
                var attempts = App.Db.GetAttemptsByStudent(_user.Id);
                var tests = App.Db.GetAllTests().ToDictionary(t => t.Id, t => t.Title);
                ExportService.ExportToExcel(dlg.FileName, attempts, tests, new Dictionary<int, string> { [_user.Id] = _user.FullName });
                MessageBox.Show("Файл сохранён: " + dlg.FileName);
            }
        }

        private void OnLogout(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}