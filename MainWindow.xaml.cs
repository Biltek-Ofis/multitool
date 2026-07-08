using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Shapes;
using System.Xml.Linq;
using System.Xml.Serialization;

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
        private string NameRaw(string name)
        {
            string nameRaw = name;
            if (nameRaw.EndsWith("_x64"))
                nameRaw = nameRaw.Remove(nameRaw.Length - 4);

            if (nameRaw.EndsWith("_x32"))
                nameRaw = nameRaw.Remove(nameRaw.Length - 4);
            return nameRaw;
        }
        private string DownloadAndMoveToDesktop(string link, string name, string args = "")
        {
            string nameRaw = NameRaw(name);
            return @"
                $ProgressPreference = 'SilentlyContinue'
                $url = '" + link + @"'
                $desktopPath = [Environment]::GetFolderPath('Desktop')
                $installerPath = ""$desktopPath\" + nameRaw + @".exe""
                Write-Output '" + nameRaw + @" indirmesi basliyor...'
                Invoke-WebRequest -Uri $url -OutFile $installerPath -UseBasicParsing
                Write-Output '" + nameRaw + @" masaustune indirildi.'
                exit 0
            ";
        }
        private string DownloadAndRunCommand(int id, string link, string name, string args = "")
        {
            string nameRaw = NameRaw(name);
            string appName = Assembly.GetEntryAssembly().GetName().Name;
            return @"
                $ProgressPreference = 'SilentlyContinue'

                $url = '" + link + @"'
                $installerPath = ""$env:TEMP\" + appName + @"-" + id.ToString() + @"\" + name + @".exe""

                Write-Output '" + nameRaw + @" indirmesi basliyor...'
                Invoke-WebRequest -Uri $url -OutFile $installerPath -UseBasicParsing
                Write-Output '" + nameRaw + @" indirmesi tamamlandi.'

                Write-Output '" + nameRaw + @" kurulumu basliyor...'
                $process = Start-Process -FilePath $installerPath " + (args.Length > 0 ? "-ArgumentList '" + args + "'" : "") + @" -Wait -PassThru -NoNewWindow

                if ($process.ExitCode -eq 0) {
                    Write-Output " + nameRaw + @"' kurulumu basariyla tamamlandi.'
                    exit 0
                } else {
                    Write-Error """ + nameRaw + @"' kurulumu basarisiz. Exit code: $($process.ExitCode)""
                    exit 1
                }
            ";
        }
        private async void BtnGerekliProgramlar_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Program kurulumları başlatılıyor...");

            int id = new Random().Next(1000);
            string appName = Assembly.GetEntryAssembly().GetName().Name;
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), appName + "-" + id.ToString());
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
            
            Log("BiltekDesk kurulumu basliyor...");
            string biltekDeskCommand = DownloadAndRunCommand(
                id,
                "https://github.com/BiltekDesk/releases/releases/download/latest/BiltekDesk.exe",
                "BiltekDesk",
                "--silent-install"
            );
            _ = Task.Run(async () => await RunPowershell(
                biltekDeskCommand,
                (line) =>
                {
                    //BiltekDesk kurulumu sırasında logları yazdırma
                }
            ));

            var xmlBuilder = new StringBuilder();

            string bit = Environment.Is64BitOperatingSystem ? "64" : "32";

            string commandLinks = "(Invoke-RestMethod -Uri \"https://github.com/Biltek-Ofis/multitool-downloads/releases/download/latest/x" + bit + ".xml\").OuterXml";
            var (successLinks, _) = await RunPowershell(
                commandLinks,
                (line) =>
                {
                    if (!string.IsNullOrWhiteSpace(line.Trim()))
                        xmlBuilder.AppendLine(line.Trim());
                }
            );
            if (successLinks)
            {
                var serializer = new XmlSerializer(typeof(DownloadList));
                using (var reader = new StringReader(xmlBuilder.ToString()))
                {
                    var result = (DownloadList)serializer.Deserialize(reader);
                    foreach (var item in result.Items)
                    {
                        string name = System.IO.Path.GetFileNameWithoutExtension(item.DownloadUrl);
                        string command = "";
                        if (item.Type == "run")
                            command = DownloadAndRunCommand(id, item.DownloadUrl, name);
                        else if (item.Type == "desktop")
                            command = DownloadAndMoveToDesktop(item.DownloadUrl, name);
                        if (command.Length == 0)
                            continue;

                        _ = Task.Run(async () => await RunPowershell(
                            command,
                            (line) => Log(line),
                            item.RequireAdmin
                        ));
                    }
                }

            }
            else
                Log("Programlar indirilemedi. İnternet bağlantınızı kontrol edin.");

            
            SetButtonsEnabled(true);
        }
        List<(string key, int value)> lanmanList = new List<(string key, int value)>
        {
            ("AllowInsecureGuestAuth", 1),
            ("RequireSecureNegotiate", 0),
            ("RequireSecuritySignature", 0),
            ("EnableSecuritySignature", 0),
        };
        private async void BtnKonukErisimi_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Ağ konuk erişimi düzeltme başlatılıyor...");
            try
            { 
                foreach (var item in lanmanList)
                {
                    SetRegValue(
                        RegistryHive.LocalMachine,
                        @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters",
                        item.key,
                        item.value
                    );
                    if (item.key == "AllowInsecureGuestAuth")
                    {
                        SetRegValue(
                            RegistryHive.LocalMachine,
                            @"SOFTWARE\Policies\Microsoft\Windows\LanmanWorkstation",
                            item.key,
                            item.value
                        );
                    }
                    
                }
                string command = @"Set-SmbClientConfiguration -RequireSecuritySignature $false -EnableSecuritySignature $false -Force";
                var (success, _) = await RunPowershell(
                    command,
                    line => Log(line)
                );
                if (success)
                {
                    Log("Ağ konuk erişimi düzeltildi. Son adım olarak. Şunları yapın:");
                    Log("\n       Açılan Yere Grup İlkesi düzenleyicisinde");
                    Log("\n       Soldan:");
                    Log("\n         Bilgisayar Yapılandırması > Yönetim şablonları > Ağ > Lanman İş İstansyonu");
                    Log("\n       Sağ tarafa geçip:");
                    Log("\n         \"Güvenli olmayan konuk oturum açma işlemlerini etkinleştir\"");
                    Log("\n         Seçeneğine çift tıklayıp etkin olarak ayarlayın.");
                    Log("\n         Daha sonra alttan \"Uygula\" sonra \"Tamam\"a tıklayın");
                    var (success2, _) = await RunPowershell(
                        "Start-Process gpedit.msc",
                        line => Log(line)
                    );
                    if (success2)
                    {
                        Log("Ağ konuk erişimi düzeltildi. Restart gerekli.");
                        //AskForRestart();
                    }
                    else
                        throw new Exception();
                }
                else
                    throw new Exception();
            }
            catch (Exception ex)
            {
                Log("Ağ konuk erişimi düzeltilemedi.");
                Log(ex.Message);
            }
            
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
        private void BtnWin11EskiSagTik_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Eski sağ tık menüsü etkinleştiriliyor...");
            try
            {
                SetEmptyDefaultValue(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32");
                SetEmptyDefaultValue(@"Software\Classes\CLSID\{d93ed569-3b3e-4bff-8355-3c44f6a52bb5}\InprocServer32");

                RestartExplorer();
                Log("Eski sağ tık menüsü etkinleştirildi.");
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                Log("Eski sağ tık menüsü etkinleştirme başarısız.");
            }
            SetButtonsEnabled(true);
        }
        private void BtnWin11YeniSagTik_Click(object sender, RoutedEventArgs e)
        {
            SetButtonsEnabled(false);
            Log("Yeni sağ tık menüsü etkinleştiriliyor...");
            try
            {
                DeleteDefaultValue(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32");
                DeleteDefaultValue(@"Software\Classes\CLSID\{d93ed569-3b3e-4bff-8355-3c44f6a52bb5}\InprocServer32");

                RestartExplorer();
                Log("Yeni sağ tık menüsü etkinleştirildi.");
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                Log("Yeni sağ tık menüsü etkinleştirme başarısız.");
            }
            SetButtonsEnabled(true);
        }
        private bool SetRegValue(RegistryHive registry, string path, string key, object value, RegistryValueKind kind = RegistryValueKind.DWord)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(registry, RegistryView.Registry64))
                using (RegistryKey subKey = baseKey.CreateSubKey(path))
                {
                    if (subKey == null)
                    {
                        return false;
                    }
                    subKey.SetValue(key, value, kind);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        private bool DeleteRegValue(RegistryHive registry, string path, string key)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(registry, RegistryView.Registry64))
                using (RegistryKey subKey = baseKey.OpenSubKey(path, writable: true))
                {
                    if (subKey == null)
                    {
                        return false;
                    }
                    subKey.DeleteValue(key, false);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        private bool SetEmptyDefaultValue(string path)
        {
            return SetRegValue(RegistryHive.CurrentUser, path, "", "", RegistryValueKind.String);
        }

        private bool DeleteDefaultValue(string path)
        {
            return DeleteRegValue(RegistryHive.CurrentUser, path, "");
        }
        private Task<(bool success, string output)> RunPowershell(string command, Action<string> onLogLine, bool requireAdmin = false)
        {
            byte[] commandBytes = System.Text.Encoding.Unicode.GetBytes(command);
            string encodedCommand = Convert.ToBase64String(commandBytes);
            return RunAppShell(
                "powershell.exe", 
                $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encodedCommand}",
                onLogLine,
                requireAdmin
            );
        }
        private async Task<(bool success, string output)> RunAppShell(string app, string arguments, Action<string> onLogLine, bool requireAdmin = false)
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
            if (requireAdmin)
                psi.Verb = "runas";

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
        private bool RestartExplorer()
        {
            try
            {
                Process.GetProcessesByName("explorer").ToList().ForEach(p =>{
                    p.Kill();
                    p.WaitForExit(3000);
                });
                Thread.Sleep(1000);
                Process.Start(System.IO.Path.Combine(Environment.GetEnvironmentVariable("windir"), "explorer.exe"));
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
                = BtnWin11EskiSagTik.IsEnabled
                = BtnWin11YeniSagTik.IsEnabled
                = BtnEksikOzellikler.IsEnabled = enabled;
        }
    }
}
