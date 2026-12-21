using QuizPlatform.Models;
using System.Windows;

namespace QuizPlatform.pWindows
{
    /// <summary>
    /// Логика взаимодействия для TeacherDashboard.xaml
    /// </summary>
    public partial class TeacherDashboard : Window
    {
        private readonly User _user;

        public TeacherDashboard(User u)
        {
            InitializeComponent();
            _user = u;
            LblName.Text = u.FullName;
            Refresh();
        }

        private void Refresh()
        {
            DgTests.ItemsSource = App.Db.GetAllTests();
        }

        private void OnCreateTest(object sender, RoutedEventArgs e)
        {
            var w = new TestConstructorWindow(_user);
            w.Closed += (s, a) => Refresh();
            w.Show();
        }

        private void OnDeleteTest(object sender, RoutedEventArgs e)
        {
            if (DgTests.SelectedItem is Test t)
            {
                if (MessageBox.Show($"Удалить тест '{t.Title}'?", "Подтверждение",
                    MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    App.Db.DeleteTest(t.Id);
                    Refresh();
                }
            }
            else MessageBox.Show("Выберите тест");
        }

        private void OnStats(object sender, RoutedEventArgs e)
        {
            new StatisticsWindow(_user).Show();
        }

        private void OnLogout(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}