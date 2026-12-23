using Microsoft.Win32;
using QuizPlatform.Data;
using QuizPlatform.Models;
using System.Windows;
using System.Windows.Controls;

namespace QuizPlatform.pWindows
{
    /// <summary>
    /// Логика взаимодействия для StatisticsWindow.xaml
    /// </summary>
    public partial class StatisticsWindow : Window
    {
        private readonly User _teacher;
        private List<Test> _tests;

        public StatisticsWindow(User t)
        {
            InitializeComponent();
            _teacher = t;
            _tests = App.Db.GetAllTests();

            var testItems = new List<Test> { new Test { Id = 0, Title = "Все тесты" } };
            testItems.AddRange(_tests);
            CbTest.ItemsSource = testItems;
            //CbTest.SelectedIndex = 0;
            var students = App.Db.GetAllStudents();
            students.Insert(0, new User { Id = 0, FullName = "Все студенты" });
            CbStudent.ItemsSource = students;
            CbStudent.DisplayMemberPath = "FullName";
            CbStudent.SelectedValuePath = "Id";
            //CbStudent.SelectedIndex = 0;

            UpdateStatistics(CurrentAttempts());
        }

        private void OnFilterChanged(object s, SelectionChangedEventArgs e)
        {
            UpdateStatistics(CurrentAttempts());
        }

        private void UpdateStatistics(List<Attempt> attempts)
        {
            var studentNames = attempts.Select(a => a.StudentId).Distinct().ToDictionary(id => id, id => App.Db.GetStudentName(id));
            double avg = attempts.Count > 0 && attempts.Average(a => a.MaxScore) > 0 ? attempts.Average(a => a.Score * 100.0 / a.MaxScore) : 0;

            LblAvg.Text = $"Средний балл: {avg:F1}%";
            LblCount.Text = $"Всего попыток: {attempts.Count}";

            DgStats.ItemsSource = attempts.Select(a => new
            {
                Student = studentNames.GetValueOrDefault(a.StudentId, "?"),
                Date = a.StartedAt.ToString("yyyy-MM-dd HH:mm"),
                Score = a.Score,
                Max = a.MaxScore,
                Percent = (a.MaxScore > 0 ? a.Score * 100.0 / a.MaxScore : 0).ToString("F1") + "%"
            }).ToList();

            var distribution = new (string Range, int Count)[]
            {
                ("0-20%", attempts.Count(a => a.MaxScore > 0 && a.Score * 100.0 / a.MaxScore <= 20)),
                ("21-40%", attempts.Count(a => a.MaxScore > 0 && a.Score * 100.0 / a.MaxScore > 20 && a.Score * 100.0 / a.MaxScore <= 40)),
                ("41-60%", attempts.Count(a => a.MaxScore > 0 && a.Score * 100.0 / a.MaxScore > 40 && a.Score * 100.0 / a.MaxScore <= 60)),
                ("61-80%", attempts.Count(a => a.MaxScore > 0 && a.Score * 100.0 / a.MaxScore > 60 && a.Score * 100.0 / a.MaxScore <= 80)),
                ("81-100%", attempts.Count(a => a.MaxScore > 0 && a.Score * 100.0 / a.MaxScore > 80))
            };

            var maxCount = distribution.Max(d => d.Count);
            LblDistribution.Text = string.Join(Environment.NewLine, distribution.Select(d => $"{d.Range,-10} {new string('█', maxCount > 0 ? d.Count * 30 / maxCount : 0),-30} {d.Count}"));
        }

        private List<Attempt> CurrentAttempts()
        {
            var attempts = App.Db.GetAllAttempts();
            if (CbTest.SelectedItem is Test test && test.Id > 0) attempts = attempts.Where(a => a.TestId == test.Id).ToList();
            if (CbStudent.SelectedItem is User student && student.Id > 0) attempts = attempts.Where(a => a.StudentId == student.Id).ToList();
            return attempts;
        }

        private Dictionary<int, string> TestDict() => _tests.ToDictionary(t => t.Id, t => t.Title);
        private Dictionary<int, string> StudentDict(List<Attempt> a) => a.Select(x => x.StudentId).Distinct().ToDictionary(id => id, id => App.Db.GetStudentName(id));

        private void OnExcel(object s, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "statistics.xlsx" };
            if (dlg.ShowDialog() == true)
            {
                ExportService.ExportToExcel(dlg.FileName, CurrentAttempts(), TestDict(), StudentDict(CurrentAttempts()));
                MessageBox.Show("Файл сохранён: " + dlg.FileName," ", MessageBoxButton.OK,MessageBoxImage.Information);
            }
        }
    }
}