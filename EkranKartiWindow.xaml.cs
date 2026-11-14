using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace Biltek.MultiTool
{
    /// <summary>
    /// Interaction logic for Sifre.xaml
    /// </summary>
    public partial class EkranKartiWindow : Window
    {
        bool disableQuit = false;
        RootObject rootObject = null;
        public EkranKartiWindow()
        {
            InitializeComponent();
        }

        private async void BtnNvidia_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            try
            {

                Log("Kurulum başlatılıyor...");
                if (rootObject == null)
                    rootObject = await Utils.GetMetaFile();
                await Utils.ProgramlariIndir(rootObject, Utils.ProgramType.NVIDIA, Dispatcher, Log);
            }
            catch (Exception ex)
            {
                Log("Program Düzgün Bir Şekilde Kurulamadı");
                Log(ex.Message);
            }
            EnableUI(true, sender);
        }

        private async void BtnAMD_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            try
            {

                Log("Kurulum başlatılıyor...");
                if (rootObject == null)
                    rootObject = await Utils.GetMetaFile();
                await Utils.ProgramlariIndir(rootObject, Utils.ProgramType.AMD, Dispatcher, Log);
            }
            catch (Exception ex)
            {
                Log("Program Düzgün Bir Şekilde Kurulamadı");
                Log(ex.Message);
            }
            EnableUI(true, sender);
        }

        private async void BtnIntel_Click(object sender, RoutedEventArgs e)
        {

            EnableUI(false, sender);
            try
            {

                Log("Kurulum başlatılıyor...");
                if (rootObject == null)
                    rootObject = await Utils.GetMetaFile();
                await Utils.ProgramlariIndir(rootObject, Utils.ProgramType.INTEL, Dispatcher, Log);
            }
            catch (Exception ex)
            {
                Log("Program Düzgün Bir Şekilde Kurulamadı");
                Log(ex.Message);
            }
            EnableUI(true, sender);
        }
        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            if (disableQuit)
                return;
            this.Close();
        }
        private void Log(string message, bool printDate = true)
        {
            Dispatcher.Invoke(() =>
            {
                string msg = Utils.GetLogMessage(message, printDate);
                TxtLog.AppendText(msg);
                TxtLog.ScrollToEnd();
                Console.WriteLine(msg);
            });
        }
        private void EnableUI(bool enabled, object sender)
        {
            disableQuit = !enabled;
            /*BtnWindowsActivation.IsEnabled
                = BtnGerekliProgramlar.IsEnabled
                = BtnGerekliProgramlarAyar.IsEnabled
                = BtnRemoteDesktop.IsEnabled
                = BtnTestProgramlari.IsEnabled
                = BtnYaziciDuzeltme.IsEnabled
                = BtnKonukErisimi.IsEnabled
                = BtnWin11EskiSagTik.IsEnabled
                = BtnWin11YeniSagTik.IsEnabled
                = BtnEksikOzellikler.IsEnabled 
                = BtnDiskBolumu.IsEnabled
                = BtnDiskBolumuKontrol.IsEnabled
                =*/
            if (sender is Button btn)
                btn.IsEnabled = enabled;
            BtnIptal.IsEnabled = enabled;
        }
        protected override void OnClosing(CancelEventArgs e)
        {
            if (disableQuit)
            {
                e.Cancel = true;
            }
            base.OnClosing(e);
        }
    }
}
