using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Serialization;

namespace BiltekMultiTool
{
    /// <summary>
    /// App.xaml etkileşim mantığı
    /// </summary>
    public partial class App : Application
    {

        private async void Application_Startup(object sender, StartupEventArgs e)
        {
            bool hasUpdate = await CheckUpdate();
            if (hasUpdate)
            {
                MessageBox.Show("Bir güncelleme mevcut! Yeni sürüm indirilecek.", "Güncelleme", MessageBoxButton.OK);
                SelfUpdater.UpdateAndRestart("https://github.com/Biltek-Ofis/multitool-downloads/releases/download/latest/BiltekMultiTool.exe?v=" + new Random().Next(100000).ToString());
            }
            else
            {
                MainWindow main = new MainWindow();
                main.Show();
            }
        }
        public async static Task<bool> CheckUpdate()
        {
            RootObject rootObject = await Utils.GetMetaFile();
            if (rootObject != null)
            {
                Version appVersion = Assembly.GetEntryAssembly().GetName().Version;
                Console.WriteLine($"{appVersion}");
                Console.WriteLine(rootObject.Version);
                if ($"{appVersion}" != rootObject.Version)
                {
                    return true;
                }
                return false;
            }
            return false;
        }
    }


}
