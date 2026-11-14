using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Xml.Serialization;

namespace Biltek.MultiTool
{
    public class Utils
    {
        public static string GetLogMessage(string message, bool printDate = true)
        {
            string msg = "";
            if (printDate)
                msg += $"[{DateTime.Now:HH:mm:ss}] ";
            msg += $"{message}\n";
            return msg;
        }
        public static bool SetRegValue(RegistryHive registry, string path, string key, object value, RegistryValueKind kind = RegistryValueKind.DWord)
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
        public static bool DeleteRegValue(RegistryHive registry, string path, string key)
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
        public static bool SetEmptyDefaultValue(string path)
        {
            return SetRegValue(RegistryHive.CurrentUser, path, "", "", RegistryValueKind.String);
        }

        public static bool DeleteDefaultValue(string path)
        {
            return DeleteRegValue(RegistryHive.CurrentUser, path, "");
        }
        public static Task<(bool success, string output)> RunPowershell(string command, Action<string> onLogLine, bool requireAdmin = false)
        {
            string encodingFix = @"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; 
$OutputEncoding = [System.Text.Encoding]::UTF8;
";
            string fullCommand = $@"
{encodingFix}
{command}
";
            byte[] commandBytes = System.Text.Encoding.Unicode.GetBytes(fullCommand);
            string encodedCommand = Convert.ToBase64String(commandBytes);
            return RunAppShell(
                "powershell.exe",
                $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {encodedCommand}",
                onLogLine,
                requireAdmin
            );
        }
        public static async Task<(bool success, string output)> RunAppShell(string app, string arguments, Action<string> onLogLine, bool requireAdmin = false)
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
                        LogCliXmlProgress(e.Data, onLogLine);
                    }
                    else
                    {
                        outputBuilder.AppendLine(e.Data);
                        onLogLine(e.Data);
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
                         LogCliXmlProgress(e.Data, onLogLine);
                    }
                    else
                    {
                        outputBuilder.AppendLine("[HATA] " + e.Data);
                        onLogLine("[HATA] " + e.Data);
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
                onLogLine("[HATA] Process başlatılamadı: " + ex.Message);
                return (false, ex.Message);
            }
            finally
            {
                process.Dispose();
            }
        }
        
        public static void RunApp(string appName)
        {
            RunApp(appName, "");
        }
        public static void RunApp(string appName, string arguments)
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
        public static readonly HttpClient client = new HttpClient();
        public static async Task DownloadFile(string url, string output, Action<string> onLogLine)
        {
            try
            {
                byte[] fileBytes = await client.GetByteArrayAsync(url);
                File.WriteAllBytes(output, fileBytes);
                onLogLine("İndirme Tamamlandı!");
            }
            catch (Exception ex)
            {
                onLogLine($"Hata: {ex.Message}");
            }
        }
        public static bool ShowMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message.Trim()))
                return false;
            if (message.StartsWith("Need help? Check our homepage: https://massgrave.dev"))
                return false;
            return true;
        }
        public static void LogCliXmlProgress(string cliXmlLine, Action<string> onLogLine)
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
        public static string DecodeClixmlString(string input)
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

        public static string ExtractTag(string block, string tagName)
        {
            var match = System.Text.RegularExpressions.Regex.Match(
                block, $@"<{tagName}(?:\s+N=""[^""]*"")?>(.*?)</{tagName}>");
            return match.Success ? match.Groups[1].Value : string.Empty;
        }
        public static string Bit
        {
            get => Environment.Is64BitOperatingSystem ? "64" : "32";
        }
        public async static Task<RootObject> GetMetaFile()
        {
            try
            {
                var xmlBuilder = new StringBuilder();
                int rnd = new Random().Next(100000000);
                string commandLinks = "(Invoke-RestMethod -Uri \"https://github.com/Biltek-Ofis/multitool-downloads/releases/download/latest/meta.xml?v=" + rnd.ToString() + "\").OuterXml";
                var (successLinks, _) = await RunPowershell(
                    commandLinks,
                    (line) =>
                    {
                        if (!string.IsNullOrWhiteSpace(line.Trim()))
                            xmlBuilder.AppendLine(line.Trim());
                    }
                );
                var serializer = new XmlSerializer(typeof(RootObject));
                using (var reader = new StringReader(xmlBuilder.ToString()))
                {
                    return (RootObject)serializer.Deserialize(reader);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        public async static Task NetworkAyarlari(Action<string> onLogLine)
        {

            string ayarlarCmdStart = @"
# $ProgressPreference = 'SilentlyContinue'
$ErrorActionPreference = 'Stop'
$restartNeeded = $false
 
function Write-Log {
    param(
        [string]$Message,
        [ValidateSet('BILGI','UYARI','HATA','OK')]
        [string]$Level = 'BILGI'
    )
    Write-Host ""[$Level] $Message""
}
";
            string ayarlarCmd1 = @"
# ---------------------------------------------------------------------------
# 1) Ağ Bulmayı Açma
# ---------------------------------------------------------------------------
try {
    Write-Log ""Ağ Bulma açılıyor.."" ""BILGI""
    
    Get-NetFirewallRule | Where-Object { $_.Group -eq '@FirewallAPI.dll,-28502' -or $_.DisplayName -like 'Network Discovery*' -or $_.DisplayName -like 'Ağ Bulma*' } | Enable-NetFirewallRule

    Write-Log ""Ağ Bulma açıldı.."" ""BILGI""
} catch {
    Write-Log ""Ağ Bulma açılırken hata: $($_.Exception.Message)"" ""HATA""
}
";
            string ayarlarCmd2 = @"
# ---------------------------------------------------------------------------
# 2) Dosya ve Yazici Paylaşımını Açma
# ---------------------------------------------------------------------------
try {
    Write-Log ""Dosya ve Yazıcı Paylaşımı açılıyor.."" ""BILGI""
    
    Get-NetFirewallRule | Where-Object { $_.Group -eq '@FirewallAPI.dll,-28144' -or $_.DisplayName -like 'Dosya ve Yazıcı Paylaşımı*' -or $_.DisplayName -like 'File and Printer Sharing*' } | Enable-NetFirewallRule

    Write-Log ""Dosya ve Yazıcı Paylaşımı açıldı.."" ""BILGI""
} catch {
    Write-Log ""Dosya ve Yazıcı Paylaşımı açılırken hata: $($_.Exception.Message)"" ""HATA""
}
";
            string ayarlarCmd3 = @"
# ---------------------------------------------------------------------------
# 3) Ortak (Public) Klasor Paylasimi - var olan paylasimi da duzeltir
# ---------------------------------------------------------------------------
try {
    Write-Log ""Ortak (Public) klasör paylaşımı açılıyor.."" ""BILGI""
    $publicPath  = $env:Public
    $existing    = Get-SmbShare -Name ""Public"" -ErrorAction SilentlyContinue
 
    if (-not $existing) {
        New-SmbShare -Name ""Public"" -Path $publicPath -FullAccess ""Everyone"" | Out-Null
        Write-Log ""Public paylaşımı olusturuldu ($publicPath)."" ""OK""
    }
    else {
        if ($existing.Path -ne $publicPath) {
            Write-Log ""Mevcut 'Public' paylaşımı farklı bir yolu gösteriyor ($($existing.Path)). Yeniden oluşturuluyor."" ""UYARI""
            Remove-SmbShare -Name ""Public"" -Force
            New-SmbShare -Name ""Public"" -Path $publicPath -FullAccess ""Everyone"" | Out-Null
            Write-Log ""Public paylaşımı doğru yola yeniden oluşturuldu."" ""OK""
        }
        else {
            Write-Log ""Public paylaşımı zaten mevcut, izinler kontrol ediliyor."" ""BILGI""
        }
 
        $access = Get-SmbShareAccess -Name ""Public"" | Where-Object { $_.AccountName -match ""Everyone"" }
        if (-not $access -or $access.AccessRight -ne ""Full"") {
            Grant-SmbShareAccess -Name ""Public"" -AccountName ""Everyone"" -AccessRight Full -Force | Out-Null
            Write-Log ""Everyone icin Full erişim izni verildi."" ""OK""
        } else {
            Write-Log ""Everyone icin Full erişim izni zaten mevcut."" ""OK""
        }
    }
 
    # Klasor (NTFS) izinlerini de ac - paylasim izni tek basina yetmez
    try {
        $acl = Get-Acl $publicPath
        $everyoneSid = New-Object System.Security.Principal.SecurityIdentifier(""S-1-1-0"")
        $hasFull = $acl.Access | Where-Object {
            $_.IdentityReference -eq $everyoneSid.Translate([System.Security.Principal.NTAccount]) -and
            $_.FileSystemRights -match ""FullControl""
        }
        if (-not $hasFull) {
            $rule = New-Object System.Security.AccessControl.FileSystemAccessRule(
                ""Everyone"", ""FullControl"", ""ContainerInherit,ObjectInherit"", ""None"", ""Allow""
            )
            $acl.AddAccessRule($rule)
            Set-Acl -Path $publicPath -AclObject $acl
            Write-Log ""Public klasöru NTFS izinlerine Everyone/FullControl eklendi."" ""OK""
        }
    } catch {
        Write-Log ""NTFS izinleri ayarlanırken hata: $($_.Exception.Message)"" ""UYARI""
    }
 
} catch {
    Write-Log ""Ortak klasör paylaşımı ayarlanırken hata: $($_.Exception.Message)"" ""HATA""
}
";
            string ayarlarCmd4 = @"
# ---------------------------------------------------------------------------
# 4) Parola Korumali Paylasimi Kapat
# ---------------------------------------------------------------------------
try {
    Write-Log ""Parola korumalı paylaşım açılıyor.."" ""BILGI""
    $lsaPath = ""HKLM:\SYSTEM\CurrentControlSet\Control\Lsa""
    $lanmanPath = ""HKLM:\SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters""
 
    $current1 = (Get-ItemProperty -Path $lsaPath -Name ""everyoneincludesanonymous"" -ErrorAction SilentlyContinue).everyoneincludesanonymous
    $current2 = (Get-ItemProperty -Path $lanmanPath -Name ""restrictnullsessaccess"" -ErrorAction SilentlyContinue).restrictnullsessaccess
 
    if ($current1 -ne 1) {
        Set-ItemProperty -Path $lsaPath -Name ""everyoneincludesanonymous"" -Value 1 -Type DWord
        $restartNeeded = $true
    }
    if ($current2 -ne 0) {
        Set-ItemProperty -Path $lanmanPath -Name ""restrictnullsessaccess"" -Value 0 -Type DWord
        $restartNeeded = $true
    }
    Write-Log ""Parola korumalı paylaşım registry ayarları uygulandı."" ""OK""
 
    # Guest hesabi ayarlari - ADSI (WinNT provider) kullanilir, cunku Get-LocalUser/
    # Enable-LocalUser/Set-LocalUser cmdlet'leri Microsoft.PowerShell.LocalAccounts
    # modulune bagimlidir ve bazi sistemlerde (Server Core, bazi 32-bit PS host'lari,
    # eski surumler) bulunmayabilir. ADSI ise ek modul gerektirmeden her Windows
    # surumunde calisir.
    try {
        $ADS_UF_ACCOUNTDISABLE     = 0x0002
        $ADS_UF_DONT_EXPIRE_PASSWD = 0x10000
 
        $guest = [ADSI]""WinNT://./Guest,user""
 
        $flags = [int]$guest.UserFlags.Value
 
        if ($flags -band $ADS_UF_ACCOUNTDISABLE) {
            $guest.UserFlags = $flags -bxor $ADS_UF_ACCOUNTDISABLE
            $guest.SetInfo()
            Write-Log ""Guest hesabı etkinleştirildi (varsayılan olarak kapalıydı)."" ""OK""
            $restartNeeded = $true
            $flags = [int]$guest.UserFlags.Value
        }
 
        if (-not ($flags -band $ADS_UF_DONT_EXPIRE_PASSWD)) {
            $guest.UserFlags = $flags -bor $ADS_UF_DONT_EXPIRE_PASSWD
            $guest.SetInfo()
            Write-Log ""Guest hesabı şifre siresi 'hiçbir zaman dolmaz' olarak ayarlandı."" ""OK""
        }
 
        # Guest şifresini kaldır - yerel parola politikasi izin vermeyebilir, o yüzden try/catch
        try {
            $guest.SetPassword("""")
            $guest.SetInfo()
            Write-Log ""Guest hesabinin şifresi kaldırıldı."" ""OK""
        } catch {
            Write-Log ""Guest sifresi kaldırılamadı (yerel parola politikası engelliyor olabilir): $($_.Exception.Message)"" ""UYARI""
        }
    } catch {
        Write-Log ""Guest hesabi bulunamadı/erişilemedi (bazı Windows sürümlerinde yeniden adlandırılmış olabilir): $($_.Exception.Message)"" ""UYARI""
    }
 
    # Bos sifreli hesaplarin sadece konsoldan degil ag uzerinden de giris yapabilmesi icin.
    # HKLM\SYSTEM hive'i WOW64 yonlendirmesine tabi olmadigindan Set-ItemProperty yeterli.
    $lblankPath = ""HKLM:\SYSTEM\CurrentControlSet\Control\Lsa""
    $currentBlank = (Get-ItemProperty -Path $lblankPath -Name ""LimitBlankPasswordUse"" -ErrorAction SilentlyContinue).LimitBlankPasswordUse
    if ($currentBlank -ne 0) {
        Set-ItemProperty -Path $lblankPath -Name ""LimitBlankPasswordUse"" -Value 0 -Type DWord
        Write-Log ""LimitBlankPasswordUse 0 olarak ayarlandı (boş şifreli hesaplar artık ağ üzerinden de erişebilir)."" ""OK""
        $restartNeeded = $true
    } else {
        Write-Log ""LimitBlankPasswordUse zaten 0."" ""BILGI""
    }
 
    # Yerel hesaplarin ag uzerinden UAC filtrelemesine takilmadan erisebilmesi icin
    # NOT: HKLM\SOFTWARE hive'i WOW64 yonlendirmesine tabi oldugundan (32-bit process
    # calisirsa WOW6432Node'a yazilir), process bitness'inden bagimsiz olmak icin
    # reg.exe /reg:64 kullaniliyor. HKLM\SYSTEM hive'i bu yonlendirmeden etkilenmez,
    # o yuzden Lsa / LanmanServer anahtarlari icin Set-ItemProperty yeterli.
    $policyPath = ""HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System""
    $policyQuery = & reg.exe query $policyPath /v LocalAccountTokenFilterPolicy /reg:64 2>$null
    $currentPolicy = $null
    if ($LASTEXITCODE -eq 0) {
        $line = ($policyQuery | Select-String ""LocalAccountTokenFilterPolicy"")
        if ($line -match ""0x([0-9a-fA-F]+)"") {
            $currentPolicy = [Convert]::ToInt32($Matches[1], 16)
        }
    }
 
    if ($currentPolicy -ne 1) {
        & reg.exe add $policyPath /v LocalAccountTokenFilterPolicy /t REG_DWORD /d 1 /f /reg:64 | Out-Null
        if ($LASTEXITCODE -eq 0) {
            Write-Log ""LocalAccountTokenFilterPolicy 1 olarak ayarlandı (reg.exe /reg:64, WOW64 yönlendirmesinden bağımsız)."" ""OK""
            $restartNeeded = $true
        } else {
            Write-Log ""LocalAccountTokenFilterPolicy ayarlanamadı (reg.exe cıkış kodu: $LASTEXITCODE)."" ""HATA""
        }
    } else {
        Write-Log ""LocalAccountTokenFilterPolicy zaten 1."" ""BILGI""
    }
 
} catch {
    Write-Log ""Parola korumalı paylaşım ayarlanırken hata: $($_.Exception.Message)"" ""HATA""
}
 
 ";
            string ayarlarCmdEnd = @"
# ---------------------------------------------------------------------------
# Ozet
# ---------------------------------------------------------------------------
Write-Log ""Tum ayarlar uygulandı."" ""OK""
if ($restartNeeded) {
    Write-Log ""Parola korumalı paylaşım ayarının GUI'de yansıması icin YENIDEN BAŞLATMA gerekebilir."" ""UYARI""
}";

            await RunPowershell(
                ayarlarCmdStart + ayarlarCmd1 + ayarlarCmdEnd,
                onLogLine
            );
            await RunPowershell(
                ayarlarCmdStart + ayarlarCmd2 + ayarlarCmdEnd,
                onLogLine
            );
            await RunPowershell(
                ayarlarCmdStart + ayarlarCmd3 + ayarlarCmdEnd,
                onLogLine
            );
            await RunPowershell(
                ayarlarCmdStart + ayarlarCmd4 + ayarlarCmdEnd,
                onLogLine
            );
        }

        private static string NameRaw(string name)
        {
            string nameRaw = name;
            if (nameRaw.EndsWith("_x64"))
                nameRaw = nameRaw.Remove(nameRaw.Length - 4);

            if (nameRaw.EndsWith("_x32"))
                nameRaw = nameRaw.Remove(nameRaw.Length - 4);
            return nameRaw;
        }
        public enum ProgramType
        {
            ALL,
            STANDART,
            REMOTEDESKTOP,
            TEST,
            NVIDIA,
            AMD,
            INTEL,
        }
        public delegate void LogDelegate(string message, bool printDate = true);
        public static async Task ProgramlariIndir(RootObject rootObject, ProgramType programType, Dispatcher dispatcher, LogDelegate onLogLine)
        {
            if (rootObject != null)
            {
                if (programType == ProgramType.ALL || programType == ProgramType.STANDART)
                {
                    foreach (var item in rootObject.Standart.Downloads.Items)
                    {
                        if (item.Download)
                            await IndirveKur(item, dispatcher, onLogLine);
                    }
                }
                if (programType == ProgramType.ALL || programType == ProgramType.REMOTEDESKTOP)
                {
                    foreach (var item in rootObject.RemoteDesktop.Downloads.Items)
                    {
                        if (item.Download)
                            await IndirveKur(item, dispatcher, onLogLine);
                    }
                }
                if (programType == ProgramType.ALL || programType == ProgramType.TEST)
                {
                    foreach (var item in rootObject.Test.Downloads.Items)
                    {
                        if (item.Download)
                            await IndirveKur(item, dispatcher, onLogLine);
                    }
                }
                if (programType == ProgramType.ALL || programType == ProgramType.NVIDIA)
                {
                    foreach (var item in rootObject.NVIDIA.Downloads.Items)
                    {
                        if (item.Download)
                            await IndirveKur(item, dispatcher, onLogLine);
                    }
                }
                if (programType == ProgramType.ALL || programType == ProgramType.AMD)
                {
                    foreach (var item in rootObject.AMD.Downloads.Items)
                    {
                        if (item.Download)
                            await IndirveKur(item, dispatcher, onLogLine);
                    }
                }
                if (programType == ProgramType.ALL || programType == ProgramType.INTEL)
                {
                    foreach (var item in rootObject.INTEL.Downloads.Items)
                    {
                        if (item.Download)
                            await IndirveKur(item, dispatcher, onLogLine);
                    }
                }
                onLogLine("Kurulumlar tamamlandı.");
            }
            else
                onLogLine("Programlar indirilemedi. İnternet bağlantınızı kontrol edin.");
        }

        public static async Task IndirveKur(DownloadItem item, Dispatcher dispatcher, LogDelegate onLogLine)
        {
            int id = new Random().Next(1000);
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), ProgramHandler.AppName + "-" + id.ToString());
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
            string downloadUrl = item.DownloadUrl.Replace("%b", Bit);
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
            onLogLine(nameRaw + " indirmesi başlıyor...");
            string downloadUrlNoCache = downloadUrl + "?v=" + id;
            await DownloadFile(
                downloadUrl, downloadPath,
                (line) =>
                {
                    dispatcher.Invoke(() =>
                    {
                        onLogLine(line);
                    });
                }
            );
            if (item.Type == "desktop")
                onLogLine(nameRaw + " masaüstüne indirildi.");
            else
                onLogLine(nameRaw + " kurulumu çalıştırılıyor...");
            if (item.Type != "desktop")
            {
                if (item.RunAfterInstall)
                {
                    var (success, output) = await RunAppShell(downloadPath, item.Arguments,
                        line => {
                            dispatcher.Invoke(() =>
                            {
                                onLogLine(line);
                            });
                        }
                    );
                    if (success)
                    {
                        onLogLine(nameRaw + " programı çalıştırılıyor.");
                        RunApp(item.InstalledLocation);
                    }
                }
                else
                    RunApp(downloadPath, item.Arguments);
            }
        }
    }
}
