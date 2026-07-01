using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace BiltekMultiTool
{
    /// <summary>
    /// MainWindow.xaml etkileşim mantığı
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }
        private async void BtnWindowsActivation_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Windows aktivasyonu başlatılıyor...");
            Log("Açılan Menüde:");
            Log("   Windows Aktivasyonu için: 1");
            Log("   Office Aktivasyonu için: 3-3");
            Log("önerilir");

            string command = @"
                $ProgressPreference = 'SilentlyContinue'
                irm ""https://get.activated.win/"" | iex
                Write-Output 'İşlem Tamamlandı'
            ";
            var (success, _) = await RunFixWithLiveOutputAsync(
                "irm https://get.activated.win/ | iex",
                line => Log(line)
            );
            if (!success)
                Log("Crack başlatılamadı.");
            SetButtonsEnabled(true);
        }

        private async void BtnResetWinsock_Click(object sender, RoutedEventArgs e)
        {
            /*Log("Ağ bileşenleri (Winsock) sıfırlanıyor...");
            bool success = await RunFixAsync("netsh", "winsock reset", out string output);

            if (success)
            {
                Log("Winsock sıfırlandı. Yeniden başlatma gerekiyor.");
                AskForRestart();
            }
            else
            {
                Log("Hata: " + output);
                MessageBox.Show("İşlem sırasında bir hata oluştu.",
                    "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }*/
        }

        private async Task<(bool success, string output)> RunFixWithLiveOutputAsync(
    string command, Action<string> onLogLine)
        {
            var outputBuilder = new System.Text.StringBuilder();
            var tcs = new TaskCompletionSource<bool>();

            // Komutu Base64'e çevir - hiçbir escaping sorunu kalmaz
            byte[] commandBytes = System.Text.Encoding.Unicode.GetBytes(command);
            string encodedCommand = Convert.ToBase64String(commandBytes);

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encodedCommand}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8
            };

            var process = new Process { StartInfo = psi, EnableRaisingEvents = true };

            process.OutputDataReceived += (s, e) =>
            {
                if (e.Data != null)
                {
                    bool showMessage = ShowMessage(e.Data);
                    if (!showMessage)
                        return;
                    outputBuilder.AppendLine(e.Data);
                    // UI thread'e dispatch ederek anlık yazdır
                    Dispatcher.Invoke(() => onLogLine(e.Data));
                }
            };

            process.ErrorDataReceived += (s, e) =>
            {
                if (e.Data != null)
                {
                    bool showMessage = ShowMessage(e.Data);
                    if(!showMessage)
                        return;
                    outputBuilder.AppendLine("[HATA] " + e.Data);
                    Dispatcher.Invoke(() => onLogLine("[HATA] " + e.Data));
                }
            };

            process.Exited += (s, e) => tcs.TrySetResult(true);

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await tcs.Task;
            process.WaitForExit();

            return (process.ExitCode == 0, outputBuilder.ToString());
        }
        private bool ShowMessage(string message)
        {
            if(string.IsNullOrWhiteSpace(message.Trim()))
                return false;
            if (message.StartsWith("<Objs") 
                || message.StartsWith("Need help? Check our homepage: https://massgrave.dev") 
                || message.StartsWith("#< CLIXML"))
                return false;
            return true;
        }
        private void AskForRestart()
        {
            var result = MessageBox.Show(
                "İşlem tamamlandı. Değişikliklerin uygulanması için bilgisayarın yeniden başlatılması gerekiyor.\n\nŞimdi yeniden başlatmak ister misiniz?",
                "Yeniden Başlatma Gerekiyor",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Log("Sistem yeniden başlatılıyor...");
                Process.Start(new ProcessStartInfo
                {
                    FileName = "shutdown",
                    Arguments = "/r /t 5",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                Application.Current.Shutdown();
            }
            else
            {
                Log("Kullanıcı yeniden başlatmayı erteledi.");
            }
        }

        private void Log(string message)
        {
            TxtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
            TxtLog.ScrollToEnd();
        }
        private void SetButtonsEnabled(bool enabled)
        {
            BtnWindowsActivation.IsEnabled = enabled;
        }
    }
}
