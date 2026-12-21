using System.Windows;


namespace QuizPlatform.pWindows
{
    /// <summary>
    /// Логика взаимодействия для LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void OnLogin(object sender, RoutedEventArgs e)
        {
            var user = App.Db.Authenticate(TxtLogin.Text.Trim().ToLower(), TxtPassword.Password);
            if (user is null)
            {
                LblError.Text = "Неверный логин или пароль";
                return;
            }

            Window next = user.Role == "teacher" ? new TeacherDashboard(user) : new StudentDashboard(user);
            next.Show();
            Close();
        }
    }
}