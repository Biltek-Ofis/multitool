using System.Windows;

namespace Biltek.MultiTool
{
    /// <summary>
    /// LogWindow.xaml etkileşim mantığı
    /// </summary>
    public partial class LogWindow : Window
    {
        public LogWindow(string log)
        {
            InitializeComponent();
            this.TxtLog.Text = log;
        }
    }
}
