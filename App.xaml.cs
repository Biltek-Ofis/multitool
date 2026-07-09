using System.Windows;

namespace BiltekMultiTool
{
    /// <summary>
    /// App.xaml etkileşim mantığı
    /// </summary>
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
#if DEBUG
            MainWindow mainWindow = new MainWindow();
            mainWindow.Show();
#else
            SifreWindow sifreWindow = new SifreWindow();
            sifreWindow.Show();
#endif
            
        }
    }
}
