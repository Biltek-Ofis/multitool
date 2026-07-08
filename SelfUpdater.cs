using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;

namespace BiltekMultiTool
{
    public static class SelfUpdater
    {
        /// <summary>
        /// Uygulamayı günceller: bat dosyası oluşturur, çalıştırır ve mevcut uygulamayı kapatır.
        /// </summary>
        /// <param name="downloadUrl">İndirilecek dosyanın linki</param>
        /// <param name="targetFileName">İndirilen dosyanın kaydedileceği dosya adı (örn: "YaziciEntegre.exe")</param>
        public static void UpdateAndRestart(string downloadUrl)
        {
            MessageBox.Show("Bir güncelleme mevcut! Yeni sürümü indirmek için Tamam'a basın.", "Güncelleme", MessageBoxButton.OK);
            string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            string targetPath = Path.Combine(appDir, Assembly.GetEntryAssembly().GetName().Name + ".exe");
            string batPath = Path.Combine(appDir, "update.bat");
            string exeName = Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName);

            // Bat içeriği
            string batContent = $@"
@echo off
timeout /t 2 /nobreak >nul

:waitloop
tasklist /fi ""imagename eq {exeName}"" | find /i ""{exeName}"" >nul
if not errorlevel 1 (
    timeout /t 1 /nobreak >nul
    goto waitloop
)

if exist ""{targetPath}"" del /f /q ""{targetPath}""

powershell -Command ""Invoke-WebRequest -Uri '{downloadUrl}' -OutFile '{targetPath}'""

start """" ""{targetPath}""

del ""%~f0""
";

            File.WriteAllText(batPath, batContent, System.Text.Encoding.Default);

            var psi = new ProcessStartInfo
            {
                FileName = batPath,
                WorkingDirectory = appDir,
                UseShellExecute = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            Process.Start(psi);

            Application.Current.Shutdown();
        }
    }
}
