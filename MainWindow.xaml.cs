using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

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
                Write-Output 'Islem Tamamlandi'
            ";
            var (success, _) = await RunPowershell(
                command,
                line => Log(line)
            );
            if (!success)
                Log("Windows aktivasyonu başlatılamadı.");
            SetButtonsEnabled(true);
        }

        private async void BtnGerekliProgramlar_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Program kurulumları başlatılıyor...");

            Log("Abode Reader kurulumu başlatılıyor...");
            string reader = ResourceManager.ExtractResourceToTemp("BiltekMultiTool.Resources.Reader.exe", "Reader.exe");
            RunApp(reader);

            string bit = ResourceManager.Is64BitOS ? "64" : "32";

            Log("Office 2024 " + bit + " Bit kurulumu başlatılıyor...");
            string office = ResourceManager.ExtractResourceToTemp("BiltekMultiTool.Resources.Office_x" + bit + ".exe", "Office_x" + bit + ".exe");
            RunApp(office);


            Log("Gerekli programların kurulumu başlatılıyor...");
            string extractedPath = ResourceManager.ExtractResourceToTemp("BiltekMultiTool.Resources.Ninite.exe", "Ninite.exe");
            RunApp(extractedPath);


            Log("BiltekDesk kurulumu başlatılıyor...");
            string command = @"
                $ProgressPreference = 'SilentlyContinue'

                $url = 'https://github.com/BiltekDesk/releases/releases/download/latest/BiltekDesk.exe'
                $installerPath = ""$env:TEMP\BiltekDesk.exe""

                Write-Output 'İndirme basliyor...'
                Invoke-WebRequest -Uri $url -OutFile $installerPath -UseBasicParsing
                Write-Output 'İndirme tamamlandi.'

                Write-Output 'Kurulum basliyor...'
                $process = Start-Process -FilePath $installerPath -ArgumentList '--silent-install' -Wait -PassThru -NoNewWindow

                if ($process.ExitCode -eq 0) {
                    Write-Output 'Kurulum basariyla tamamlandi.'
                    exit 0
                } else {
                    Write-Error ""Kurulum basarisiz. Exit code: $($process.ExitCode)""
                    exit 1
                }
            ";
            var (success, _) = await RunPowershell(
                command,
                (line) => {

                }
            );
            SetButtonsEnabled(true);
        }
        private async void BtnKonukErisimi_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Ağ konuk erişimi düzeltme başlatılıyor...");
            string command = @"
                Set-SmbClientConfiguration -RequireSecuritySignature $false -Force
                Set-ItemProperty -Path ""HKLM:\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters"" AllowInsecureGuestAuth -Value 0 -Force
                Set-ItemProperty -Path ""HKLM:\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters"" RequireSecureNegotiate -Value 0 -Force
                Set-ItemProperty -Path ""HKLM:\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters"" RequireSecuritySignature -Value 0 -Force
                Set-ItemProperty -Path ""HKLM:\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters"" EnableSecuritySignature -Value 0 -Force
            ";
            var (success, _) = await RunPowershell(
                command,
                line => Log(line)
            );
            if(success)
                Log("Ağ konuk erişimi düzeltildi.");
            else
                Log("Ağ konuk erişimi düzeltilemedi.");
            SetButtonsEnabled(true);
        }
        private async void BtnYaziciDuzeltme_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Yazıcı düzeltme başlatılıyor...");
            string command = @"
                Set-ItemProperty -Path ""HKLM:\SYSTEM\CurrentControlSet\Control\Print"" RpcAuthnLevelPrivacyEnabled -Value 0 -Force
            ";
            var (success, _) = await RunPowershell(
                command,
                line => Log(line)
            );
            if (success)
                Log("Yazıcı düzeltme tamamlandi.");
            else
                Log("Yazıcı düzeltme başarısız.");
            SetButtonsEnabled(true);
        }
        private async void BtnEksikOzellikler_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Eksik özellikler yükleniyor...");
            string command = @"
                Get-AppXPackage -AllUsers | Where-Object { $_.InstallLocation -like '*SystemApps*' } | ForEach-Object { Add-AppxPackage -DisableDevelopmentMode -Register (Join-Path $_.InstallLocation 'AppXManifest.xml') }
            ";
            var (success, _) = await RunPowershell(
                command,
                line => Log(line)
            );
            if (success)
                Log("Eksik özellikler yüklendi.");
            else
                Log("Eksik özellikler yüklenemedi.");
            SetButtonsEnabled(true);
        }
        private async void BtnWin11EskiSagTik_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Eski sağ tık menüsü etkinleştiriliyor...");
            string command = @"
reg add ""HKEY_CURRENT_USER\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32"" /ve /f
reg add ""HKEY_CURRENT_USER\Software\Classes\CLSID\{d93ed569-3b3e-4bff-8355-3c44f6a52bb5}\InprocServer32"" /f /ve
echo Etkinlestirildi
echo Windows Gezgini yeniden baslatiliyor...
taskkill /f /im explorer.exe
            ";
            var (success, _) = await RunCMD(
                command,
                line => Log(line)
            );
            if (success)
            {
                await Task.Delay(1000);
                bool explorerSuccess = StartExplorer();

                Log(explorerSuccess
                    ? "Eski sağ tık menüsü etkinleştirildi."
                    : "Explorer yeniden başlatılamadı.");
            }
            else
                Log("Eski sağ tık menüsü etkinleştirme başarısız.");
            SetButtonsEnabled(true);
        }
        private async void BtnWin11YeniSagTik_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Yeni sağ tık menüsü etkinleştiriliyor...");
            string command = @"
reg delete ""HKEY_CURRENT_USER\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32"" /ve /f
reg delete ""HKEY_CURRENT_USER\Software\Classes\CLSID\{d93ed569-3b3e-4bff-8355-3c44f6a52bb5}\InprocServer32"" /f /ve
echo Etkinlestirildi
echo Windows Gezgini yeniden baslatiliyor...
taskkill /f /im explorer.exe
            ";
            var (success, _) = await RunCMD(
                command,
                line => Log(line)
            );
            if (success)
            {
                await Task.Delay(1000);
                bool explorerSuccess = StartExplorer();

                Log(explorerSuccess
                    ? "Yeni sağ tık menüsü etkinleştirildi."
                    : "Explorer yeniden başlatılamadı.");
            }
            else
                Log("Yeni sağ tık menüsü etkinleştirme başarısız.");
            SetButtonsEnabled(true);
        }
        private Task<(bool success, string output)> RunCMD(string command, Action<string> onLogLine)
        {
            var outputBuilder = new System.Text.StringBuilder();
            command = @"
@echo off
setlocal

" + command;
            string tempBatPath = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"fix_{Guid.NewGuid()}.bat");

            System.IO.File.WriteAllText(tempBatPath, "@chcp 65001 >nul\r\n" + command,
                new System.Text.UTF8Encoding(false));
            return RunAppShell(
                "cmd",
                "/c \"" + tempBatPath+"\"",
                onLogLine
            );
        }
        private Task<(bool success, string output)> RunPowershell(string command, Action<string> onLogLine)
        {
            byte[] commandBytes = System.Text.Encoding.Unicode.GetBytes(command);
            string encodedCommand = Convert.ToBase64String(commandBytes);
            return RunAppShell(
                "powershell.exe", 
                $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encodedCommand}",
                onLogLine
            );
        }
        private async Task<(bool success, string output)> RunAppShell(string app, string arguments, Action<string> onLogLine)
        {
            var outputBuilder = new System.Text.StringBuilder();

            var psi = new ProcessStartInfo
            {
                FileName = app,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8,
            };

            var process = new Process { StartInfo = psi, EnableRaisingEvents = true };

            process.OutputDataReceived += (s, e) =>
            {
                if (e.Data != null)
                {
                    if (!ShowMessage(e.Data)) return;

                    if (e.Data.TrimStart().StartsWith("#<") || e.Data.TrimStart().StartsWith("<Objs"))
                    {
                        Dispatcher.Invoke(() => LogCliXmlProgress(e.Data, onLogLine));
                    }
                    else
                    {
                        outputBuilder.AppendLine(e.Data);
                        Dispatcher.Invoke(() => onLogLine(e.Data));
                    }
                }
            };

            process.ErrorDataReceived += (s, e) =>
            {
                if (e.Data != null)
                {
                    if (!ShowMessage(e.Data)) return;

                    if (e.Data.TrimStart().StartsWith("#<") || e.Data.TrimStart().StartsWith("<Objs"))
                    {
                        Dispatcher.Invoke(() => LogCliXmlProgress(e.Data, onLogLine));
                    }
                    else
                    {
                        outputBuilder.AppendLine("[HATA] " + e.Data);
                        Dispatcher.Invoke(() => onLogLine("[HATA] " + e.Data));
                    }
                }
            };

            try
            {
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                // KRİTİK: Exited event yerine, Task.Run içinde senkron WaitForExit() kullan.
                // Bu, redirect edilmiş stream'lerin TAMAMEN flush olmasını garanti eder,
                // Exited event'inin erken tetiklenip son satırları kaçırmasını önler.
                await Task.Run(() => process.WaitForExit());

                return (process.ExitCode == 0, outputBuilder.ToString());
            }
            catch (Exception ex)
            {
                // Process başlatılamazsa (dosya bulunamadı vb.) burada yakalanır
                Dispatcher.Invoke(() => onLogLine("[HATA] Process başlatılamadı: " + ex.Message));
                return (false, ex.Message);
            }
            finally
            {
                process.Dispose();
            }
        }
        private bool StartExplorer()
        {

            try
            {
                Process.Start(Path.Combine(Environment.GetEnvironmentVariable("windir"), "explorer.exe"));
                return true;
            } catch (Exception ex)
            {
                Log(ex.Message);
                return false;

            }
        }
        private void RunApp(string appName)
        {
            RunApp(appName, "");
        }
        private void RunApp(string appName, string arguments)
        {
            var outputBuilder = new System.Text.StringBuilder();
            var tcs = new TaskCompletionSource<bool>();

            var psi = new ProcessStartInfo
            {
                FileName = appName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            var process = new Process { StartInfo = psi, EnableRaisingEvents = true };

            process.Start();
        }
        private bool ShowMessage(string message)
        {
            if(string.IsNullOrWhiteSpace(message.Trim()))
                return false;
            if (message.StartsWith("Need help? Check our homepage: https://massgrave.dev"))
                return false;
            return true;
        }
        private void LogCliXmlProgress(string cliXmlLine, Action<string> onLogLine)
        {
            try
            {
                bool matchedAnything = false;

                // 1) Progress bloklarını işle (önceki mantık aynen kalıyor)
                var progressMatches = System.Text.RegularExpressions.Regex.Matches(
                    cliXmlLine, @"<Obj S=""progress""[^>]*>(.*?)</Obj>",
                    System.Text.RegularExpressions.RegexOptions.Singleline);

                foreach (System.Text.RegularExpressions.Match objMatch in progressMatches)
                {
                    matchedAnything = true;
                    string block = objMatch.Groups[1].Value;

                    string activity = ExtractTag(block, "AV");
                    string percent = ExtractTag(block, "PC");
                    string status = ExtractTag(block, "T");
                    string statusDesc = ExtractTag(block, "SD");

                    if (string.IsNullOrWhiteSpace(activity)) continue;
                    if (activity.Trim() == "Preparing modules for first use.") continue;

                    string line;
                    if (status == "Completed")
                        line = $"[İlerleme] {activity} — Tamamlandı";
                    else if (!string.IsNullOrEmpty(percent) && percent != "-1")
                        line = $"[İlerleme] {activity} (%{percent})";
                    else
                        line = $"[İlerleme] {activity}";

                    if (!string.IsNullOrWhiteSpace(statusDesc))
                        line += $" — {statusDesc}";

                    onLogLine(line);
                }

                // 2) Error / Warning / Verbose / Debug stream'lerini işle (EKSİK OLAN KISIM BUYDU)
                var streamMatches = System.Text.RegularExpressions.Regex.Matches(
                    cliXmlLine, @"<S S=""(?<stream>[^""]+)"">(?<content>.*?)</S>",
                    System.Text.RegularExpressions.RegexOptions.Singleline);

                foreach (System.Text.RegularExpressions.Match m in streamMatches)
                {
                    matchedAnything = true;
                    string stream = m.Groups["stream"].Value;
                    string content = DecodeClixmlString(m.Groups["content"].Value).Trim();

                    if (string.IsNullOrWhiteSpace(content)) continue;

                    switch (stream)
                    {
                        case "Error":
                            onLogLine("[HATA] " + content);
                            break;
                        case "Warning":
                            onLogLine("[UYARI] " + content);
                            break;
                        case "Verbose":
                        case "Debug":
                            onLogLine("[Detay] " + content);
                            break;
                            // "Information" stream'i istersen buraya ekleyebilirsin
                    }
                }

                // Hiçbir şey eşleşmediyse (bilinmeyen bir CLIXML formatı), ham veriyi göster
                if (!matchedAnything)
                {
                    //onLogLine("[İlerleme - ham veri] " + cliXmlLine);
                }
            }
            catch
            {
                //onLogLine("[İlerleme - ham veri] " + cliXmlLine);
            }
        }
        private string DecodeClixmlString(string input)
        {
            return System.Text.RegularExpressions.Regex.Replace(
                input, "_x([0-9A-Fa-f]{4})_",
                m =>
                {
                    int code = Convert.ToInt32(m.Groups[1].Value, 16);
                    return ((char)code).ToString();
                })
                .Replace("\r\n", " ")  // istersen satır sonlarını boşlukla birleştir
                .Replace("\n", " ");
        }

        private string ExtractTag(string block, string tagName)
        {
            var match = System.Text.RegularExpressions.Regex.Match(
                block, $@"<{tagName}(?:\s+N=""[^""]*"")?>(.*?)</{tagName}>");
            return match.Success ? match.Groups[1].Value : string.Empty;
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
            BtnWindowsActivation.IsEnabled
                = BtnGerekliProgramlar.IsEnabled
                = BtnYaziciDuzeltme.IsEnabled
                = BtnKonukErisimi.IsEnabled
                = BtnEksikOzellikler.IsEnabled = enabled;
        }
    }
}
