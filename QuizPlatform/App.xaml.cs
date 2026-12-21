using QuizPlatform.Data;
using System.Windows;

namespace QuizPlatform
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static DatabaseService Db { get; } = new DatabaseService();
    }

}
