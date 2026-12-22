using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace QuizPlatform.pWindows
{
    /// <summary>
    /// Логика взаимодействия для RegistrationWindow.xaml
    /// </summary>
    public partial class RegistrationWindow : Window
    {
        public string RegisteredLogin { get; private set; } = "";

        public RegistrationWindow()
        {
            InitializeComponent();
        }

        private void OnRegister(object sender, RoutedEventArgs e)
        {
            var login = TxtLogin.Text.Trim();
            var password = TxtPassword.Password;

            if (login.Length == 0 || password.Length == 0)
            {
                MessageBox.Show("Введите логин и пароль");
                return;
            }

            var role = (string)((ComboBoxItem)CbRole.SelectedItem).Tag;
            if (!App.Db.Register(login, password, role))
            {
                MessageBox.Show("Такой логин уже существует");
                return;
            }

            RegisteredLogin = login;
            MessageBox.Show("Пользователь зарегистрирован");
            DialogResult = true;
        }
    }
}