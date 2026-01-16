using Client_WPF.ViewModels;
using Client_WPF.Views;
using System.Windows;

namespace Client_WPF
{
    /// <summary>
    /// App.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // ViewModel 생성
            var mainVM = new MainViewModel();

            // View 생성
            var mainWindow = new MainWindow
            {
                DataContext = mainVM
            };

            // Window 띄우기
            mainWindow.Show();
        }
    }
}
