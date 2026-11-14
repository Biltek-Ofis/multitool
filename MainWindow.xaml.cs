using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Biltek.MultiTool
{
    /// <summary>
    /// MainWindow.xaml etkileşim mantığı
    /// </summary>
    public partial class MainWindow : Window
    {
        bool disableQuit = false;
        RootObject rootObject = null;
        public MainWindow()
        {
            InitializeComponent();
            Task.Run(async () =>
            {
                await ProgramHandler.CheckUpdate(() =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        ProgramHandler.Update();
                    });
                });
            });
        }
        private async void BtnWindowsActivation_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            bool orjinal = true;
            Log("Windows etkinleştirmesi başlatılıyor...");
            Log("", printDate: false);
            Log("Açılan Menüde:", printDate: false);
            Log("    Windows Etkinleştirme için: 1", printDate: false);
            Log("    Office Etkinleştirme için yeşil renkli(varsa) seçenekleri seçebilirsiniz.", printDate: false);
            Log("    Yeşil renkli bir seçenek yoksa, 1 dışındaki seçenekleri deneyin.", printDate: false);

            string command = @"
                $ErrorActionPreference = 'Continue'
                $ProgressPreference = 'SilentlyContinue'
                #try {";
            if (orjinal)
            {
                command += @"

                irm ""https://get.activated.win/"" | iex";
            }
            else
            {
                command += @"

                irm ""https://biltek-ofis.github.io/multitool-downloads/activate.ps1?v=" + new Random().Next(1000000).ToString() + @""" | iex";
            }
            command += @"
                # *>&1 | Out-String -Stream
                #} catch {
                #    Write-Output ""KRITIK HATA: $($_.Exception.Message)""
                #    Write-Output ""STACK: $($_.ScriptStackTrace)""
                #}
                Write-Output 'İşlem Tamamlandı'
            ";
            await Utils.RunPowershell(
                command,
                line => {
                    Dispatcher.Invoke(() =>
                    {
                        Log(line);
                    });
                }
            );
            EnableUI(true, sender);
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
        private async void BtnGerekliProgramlar_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            try
            {

                Log("Program kurulumları başlatılıyor...");
                if(rootObject == null)
                    rootObject = await Utils.GetMetaFile();
                await ProgramlariIndir(ProgramType.STANDART);
            }
            catch (Exception ex)
            {
                Log("Programlar Düzgün Bir Şekilde Kurulamadı");
                Log(ex.Message);
            }

            Log("Ayarlar Yapılıyor");

            DesktopIcons.EnableAll((line) =>
            {
                Dispatcher.Invoke(() =>
                {
                    Log(line);
                });
            });
            await TemaDuzenleyici.SetDefault((line) =>
            {
                Dispatcher.Invoke(() =>
                {
                    Log(line);
                });
            });
            
            Log("Ağ ayarları Yapılıyor");
            await Utils.NetworkAyarlari((line) =>
            {
                Dispatcher.Invoke(() =>
                {
                    Log(line);
                });
            });
            EnableUI(true, sender);
        }
        private async void BtnRemoteDesktop_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            try
            {

                Log("Uzak Bağlantı Programları kurulumu başlatılıyor...");
                if (rootObject == null)
                    rootObject = await Utils.GetMetaFile();
                await ProgramlariIndir(ProgramType.REMOTEDESKTOP);
            }
            catch (Exception ex)
            {
                Log("Programlar Düzgün Bir Şekilde Kurulamadı");
                Log(ex.Message);
            }
            EnableUI(true, sender);
        }
        private async void BtnGerekliProgramlarAyar_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            if (rootObject == null)
                rootObject = await Utils.GetMetaFile();
            IndirelecekProgramlariSec indirelecekProgramlariSec = new IndirelecekProgramlariSec(rootObject, (rootObject) =>
            {
                this.rootObject = rootObject;
                Log("Kurulacak programlar güncellendi.");
            });
            indirelecekProgramlariSec.ShowDialog();
            EnableUI(true, sender);
        }
        private enum ProgramType
        {
            ALL,
            STANDART,
            REMOTEDESKTOP,
            TEST,
        }
        private async Task ProgramlariIndir(ProgramType programType)
        {
            if (rootObject != null)
            {
                if(programType == ProgramType.ALL || programType == ProgramType.STANDART)
                {
                    foreach (var item in rootObject.Standart.Downloads.Items)
                    {
                        if(item.Download)
                            await IndirveKur(item);
                    }
                }
                if (programType == ProgramType.ALL || programType == ProgramType.REMOTEDESKTOP)
                {
                    foreach (var item in rootObject.RemoteDesktop.Downloads.Items)
                    {
                        if (item.Download)
                            await IndirveKur(item);
                    }
                }
                if (programType == ProgramType.ALL || programType == ProgramType.TEST)
                {
                    foreach (var item in rootObject.Test.Downloads.Items)
                    {
                        if (item.Download)
                            await IndirveKur(item);
                    }
                }
                Log("Kurulumlar tamamlandı.");
            }
            else
                Log("Programlar indirilemedi. İnternet bağlantınızı kontrol edin.");
        }

        private async Task IndirveKur(DownloadItem item)
        {
            int id = new Random().Next(1000);
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), ProgramHandler.AppName + "-" + id.ToString());
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
            string downloadUrl = item.DownloadUrl.Replace("%b", Utils.Bit);
            Console.WriteLine(downloadUrl);
            string name = Path.GetFileNameWithoutExtension(downloadUrl);
            string nameRaw = NameRaw(name);
            string downloadPath = "";
            if (item.Type == "run")
                downloadPath = Path.Combine(path, name + ".exe");
            else if (item.Type == "desktop")
                downloadPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), name + ".exe");
            if (downloadPath.Length == 0)
                return;
            Log(nameRaw + " indirmesi başlıyor...");
            string downloadUrlNoCache = downloadUrl + "?v=" + id;
            await Utils.DownloadFile(
                downloadUrl, downloadPath,
                (line) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        Log(line);
                    });
                }
            );
            if (item.Type == "desktop")
                Log(nameRaw + " masaüstüne indirildi.");
            else
                Log(nameRaw + " kurulumu çalıştırılıyor...");
            if (item.Type != "desktop")
            {
                if (item.RunAfterInstall)
                {
                    var (success, output) = await Utils.RunAppShell(downloadPath, item.Arguments,
                        line => {
                            Dispatcher.Invoke(() =>
                            {
                                Log(line);
                            });
                        }
                    );
                    if (success)
                    {
                        Log(nameRaw + " programı çalıştırılıyor.");
                        Utils.RunApp(item.InstalledLocation);
                    }
                }
                else
                    Utils.RunApp(downloadPath, item.Arguments);
            }
        }

        private async void BtnTestProgramlari_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            try
            {
                Log("Test programları kurulumu başlatılıyor...");
                await ProgramlariIndir(ProgramType.TEST);
            }
            catch (Exception ex)
            {
                Log("Test programları düzgün bir şekilde kurulamadı");
                Log(ex.Message);
            }
            EnableUI(true, sender);
        }
        private void BtnKlavyeMouseTest_Click(object sender, RoutedEventArgs e)
        {
            KlavyeMouseTest.MainWindow klavyeMouseTestWindow = new KlavyeMouseTest.MainWindow();
            klavyeMouseTestWindow.Show();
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
            EnableUI(false, sender);
            Log("Ağ konuk erişimi düzeltme başlatılıyor...");
            try
            { 
                foreach (var item in lanmanList)
                {
                    Utils.SetRegValue(
                        RegistryHive.LocalMachine,
                        @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters",
                        item.key,
                        item.value
                    );
                    if (item.key == "AllowInsecureGuestAuth")
                    {
                        Utils.SetRegValue(
                            RegistryHive.LocalMachine,
                            @"SOFTWARE\Policies\Microsoft\Windows\LanmanWorkstation",
                            item.key,
                            item.value
                        );
                    }
                    
                }
                string command = @"Set-SmbClientConfiguration -RequireSecuritySignature $false -EnableSecuritySignature $false -Force";
                var (success, _) = await Utils.RunPowershell(
                    command,
                    line => {
                        Dispatcher.Invoke(() =>
                        {
                            Log(line);
                        });
                    }
                );
                if (success)
                {
                    Log("", printDate: false);
                    Log("Ağ konuk erişimi düzeltildi. Son adım olarak. Şunları yapın:", printDate: false);
                    Log(@"    Açılan ""Yerel Grup İlkesi Düzenleyicisi"" penceresinde", printDate: false);
                    Log("    Soldan:", printDate: false);
                    Log("    Bilgisayar Yapılandırması > Yönetim şablonları > Ağ > Lanman İş İstansyonu", printDate: false);
                    Log("    Sağ tarafa geçip:", printDate: false);
                    Log(@"    ""Güvenli olmayan konuk oturum açma işlemlerini etkinleştir""", printDate: false);
                    Log("    Seçeneğine çift tıklayıp etkin olarak ayarlayın.", printDate: false);
                    Log("    Daha sonra alttan \"Uygula\" sonra \"Tamam\"a tıklayın", printDate: false);
                    var (success2, _) = await Utils.RunPowershell(
                        "Start-Process gpedit.msc",
                        line => {
                            Dispatcher.Invoke(() =>
                            {
                                Log(line);
                            });
                        }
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

            EnableUI(true, sender);
        }
        private async void BtnYaziciDuzeltme_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            try
            {
                Log("Yazıcı paylaşımı düzeltme başlatılıyor...");
                Log("Gerekli kayıt defteri girdileri ekleniyor.");
                Utils.SetRegValue(
                    RegistryHive.LocalMachine,
                    @"SYSTEM\CurrentControlSet\Control\Print",
                    "RpcAuthnLevelPrivacyEnabled",
                    0
                );
                Utils.SetRegValue(
                    RegistryHive.LocalMachine,
                    @"SOFTWARE\Policies\Microsoft\Windows NT\Printers\RPC",
                    "RpcUseNamedPipeProtocol",
                    1
                );
                Utils.SetRegValue(
                    RegistryHive.LocalMachine,
                    @"SOFTWARE\Policies\Microsoft\Windows NT\Printers",
                    "RpcProtocols",
                    1
                );
                Log("Gerekli kayıt defteri girdileri eklendi.");
                string command2 = @"
try {
    Write-Output ""Yazdırma Biriktiricisi hizmeti yeniden başlatılıyor.""
    Restart-Service -Name Spooler -Force -ErrorAction Stop
    Write-Output ""Yazdırma Biriktiricisi hizmeti başarıyla yeniden başlatıldı.""
    exit 0
} catch {
    Write-Output ""[HATA] Hizmet durdurulamadı: $($_.Exception.Message)""
    exit 1
}";
                var (success2, _) = await Utils.RunPowershell(
                    command2,
                    line => {
                        Dispatcher.Invoke(() =>
                        {
                            Log(line);
                        });
                    }
                );
                if (!success2)
                {
                    Log("Bilgisayarı yeniden başlatmanız gerekiyor!");
                    AskForRestart();
                    EnableUI(true, sender);
                    return;
                }
                Log("Yazıcı paylaşımı düzeltme tamamlandı.");
                var (success3, _) = await Utils.RunPowershell(
                        "Start-Process gpedit.msc",
                        line => {
                            Dispatcher.Invoke(() =>
                            {
                                Log(line);
                            });
                        }
                    );
                Log("", printDate: false);
                if (success3)
                    Log(@"Son olarak açılan ""Yerel Grup İlkesi Düzenleyicisi"" penceresinde:", printDate: false);
                else
                    Log(@"Son olarak arama veya çalıştıra gpedit.msc yazıp çıkan ""Yerel Grup İlkesi Düzenleyicisi"" penceresini açın:", printDate: false);
                Log("    Bilgisayar Yapılandırması > Yönetim Şablonları > Yazıcılar bölümünde", printDate: false);
                Log(@"    ""RPC bağlantı ayarlarını yapılandır"" seçeneğine çift tıklayın.", printDate: false);
                Log("    Açılan pencerede özelliği etkinleştirin.", printDate: false);
                Log(@"    Daha sonra sol altındaki ""Giden RPC bağlantıları için kullanılacak protokol"" seçeneğini", printDate: false);
                Log(@"    ""Adlandırılmış kanallar üzerinden RPC"" olarak değiştirin.", printDate: false);
                Log(@"    Daha sonra alttan ""Uygula"" sonra ""Tamam""a tıklayın", printDate: false);
                Log(@"    Artık yazıcıya bağlanmayı deneyebilirsiniz.", printDate: false);
            }
            catch (Exception ex)
            {
                Log("Yazıcı düzeltme başarısız.");
                Log($"{ex}");
            }
            EnableUI(true, sender);
        }
        private async void BtnEksikOzellikler_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            Log("Eksik özellikler yükleniyor...");
            string command = @"
                Get-AppXPackage -AllUsers | Where-Object { $_.InstallLocation -like '*SystemApps*' } | ForEach-Object { Add-AppxPackage -DisableDevelopmentMode -Register (Join-Path $_.InstallLocation 'AppXManifest.xml') }
            ";
            var (success, _) = await Utils.RunPowershell(
                command,
                line => {
                    Dispatcher.Invoke(() =>
                    {
                        Log(line);
                    });
                }
            );
            if (success)
                Log("Eksik özellikler yüklendi.");
            else
                Log("Eksik özellikler yüklenemedi.");
            EnableUI(true, sender);
        }

        private async void BtnDiskBolumu_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            Log("SQL disk bölümlemesi düzenleme başlatılıyor...");
            string command = @"
                $path = ""HKLM:\SYSTEM\CurrentControlSet\Services\stornvme\Parameters\Device""

                if (-not (Test-Path -LiteralPath $path)) {
                    New-Item -Path $path -Force | Out-Null
                }

                New-ItemProperty -LiteralPath $path -Name ""ForcedPhysicalSectorSizeInBytes"" -PropertyType MultiString -Value @(""* 4095"") -Force | Out-Null
            ";
            var (success, _) = await Utils.RunPowershell(
                command,
                line => {
                    Dispatcher.Invoke(() =>
                    {
                        Log(line);
                    });
                }
            );
            if (success)
            {
                Log("SQL disk bölümlemesi düzenlendi.");
                AskForRestart();
            }
            else
                Log("SQL disk bölümlemesi düzenleme başarısız.");
            EnableUI(true, sender);
        }

        private async void BtnDiskBolumuKontrol_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            string command = @"fsutil fsinfo sectorinfo C:";
            ClearLogWindow();
            var (success, _) = await Utils.RunPowershell(
                command,
                line =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        LogWindow(line);
                    });
                }
            );
            if (success)
                ShowLogWindow();
            else
                Log("Disk bölümlemesi kontrolü başarısız.");
            EnableUI(true, sender);
        }
        private void BtnWin11EskiSagTik_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            Log("Eski sağ tık menüsü etkinleştiriliyor...");
            try
            {
                Utils.SetEmptyDefaultValue(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32");
                Utils.SetEmptyDefaultValue(@"Software\Classes\CLSID\{d93ed569-3b3e-4bff-8355-3c44f6a52bb5}\InprocServer32");

                RestartExplorer();
                Log("Eski sağ tık menüsü etkinleştirildi.");
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                Log("Eski sağ tık menüsü etkinleştirme başarısız.");
            }
            EnableUI(true, sender);
        }
        private void BtnWin11YeniSagTik_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            Log("Yeni sağ tık menüsü etkinleştiriliyor...");
            try
            {
                Utils.DeleteDefaultValue(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32");
                Utils.DeleteDefaultValue(@"Software\Classes\CLSID\{d93ed569-3b3e-4bff-8355-3c44f6a52bb5}\InprocServer32");

                RestartExplorer();
                Log("Yeni sağ tık menüsü etkinleştirildi.");
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                Log("Yeni sağ tık menüsü etkinleştirme başarısız.");
            }
            EnableUI(true, sender);
        }
        private void BtnImha_Click(object sender, RoutedEventArgs e)
        {
            EnableUI(false, sender);
            MessageBoxResult messageBoxResult = MessageBox.Show("Programı imha etmek istediğinize emin misiniz?", "İmha Et", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (messageBoxResult == MessageBoxResult.Yes)
                ProgramHandler.DestroyItself(this);
            EnableUI(true, sender);
        }
        private string GetLogMessage(string message, bool printDate = true)
        {
            string msg = "";
            if (printDate)
                msg += $"[{DateTime.Now:HH:mm:ss}] ";
            msg += $"{message}\n";
            return msg;
        }
        private void Log(string message, bool printDate = true)
        {
            Dispatcher.Invoke(() =>
            {
                string msg = GetLogMessage(message, printDate);
                TxtLog.AppendText(msg);
                TxtLog.ScrollToEnd();
                Console.WriteLine(msg);
            });
        }
        private string logWindowContent = "";
        private void LogWindow(string message, bool printDate = true)
        {
            Dispatcher.Invoke(() =>
            {
                string msg = GetLogMessage(message, printDate);
                logWindowContent += msg;
                Console.WriteLine(msg);
            });
        }
        private void ShowLogWindow()
        {
            Dispatcher.Invoke(() =>
            {
                LogWindow logWindow = new LogWindow(logWindowContent);
                logWindow.Owner = this;
                logWindow.ShowDialog();
            });
        }
        public void ClearLogWindow()
        {
            Dispatcher.Invoke(() =>
            {
                logWindowContent = "";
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
            if(sender is Button btn)
                btn.IsEnabled = enabled;
            BtnImha.IsEnabled = enabled;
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
        public bool RestartExplorer()
        {
            try
            {
                Process.GetProcessesByName("explorer").ToList().ForEach(p => {
                    p.Kill();
                    p.WaitForExit(3000);
                });
                Thread.Sleep(1000);
                Process.Start(System.IO.Path.Combine(Environment.GetEnvironmentVariable("windir"), "explorer.exe"));
                return true;
            }
            catch (Exception ex)
            {
                Log(ex.Message);
                return false;

            }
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
