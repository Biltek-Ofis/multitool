using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace BiltekMultiTool
{
    public class Utils
    {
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
            byte[] commandBytes = System.Text.Encoding.Unicode.GetBytes(command);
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
        public static async Task DownloadFile(string url, string output)
        {
            try
            {
                byte[] fileBytes = await client.GetByteArrayAsync(url);
                File.WriteAllBytes(output, fileBytes);
                Console.WriteLine("Download complete!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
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
        public async static Task<RootObject> GetMetaFile()
        {
            try
            {
                var xmlBuilder = new StringBuilder();

                string bit = Environment.Is64BitOperatingSystem ? "64" : "32";
                int rnd = new Random().Next(100000000);
                string commandLinks = "(Invoke-RestMethod -Uri \"https://github.com/Biltek-Ofis/multitool-downloads/releases/download/latest/x" + bit + ".xml?v=" + rnd.ToString() + "\").OuterXml";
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
    }
}
