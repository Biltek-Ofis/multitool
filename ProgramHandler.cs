using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;

namespace Biltek.MultiTool
{
    public static class ProgramHandler
    {
        public static string AppName { 
            get
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                string appName = Path.GetFileNameWithoutExtension(exePath);
                return appName;
            } 
        }
        public static async Task CheckUpdate(Action onUpdate)
        {
            RootObject rootObject = await Utils.GetMetaFile();
            if (rootObject != null)
            {
                Version appVersion = Assembly.GetEntryAssembly().GetName().Version;
                Console.WriteLine($"{appVersion}");
                Console.WriteLine(rootObject.Version);
                if ($"{appVersion}" != rootObject.Version)
                {
                    onUpdate();
                }
            }
        }
        public static void Update()
        {
            MessageBox.Show("Bir güncelleme mevcut! Yeni sürümü indirmek için Tamam'a basın.", "Güncelleme", MessageBoxButton.OK);
            string downloadUrl = "https://github.com/Biltek-Ofis/multitool-downloads/releases/download/latest/BiltekMultiTool.exe?v=" + new Random().Next(100000).ToString();
            string batContent = @"
@echo off
timeout /t 2 /nobreak >nul

:waitloop
tasklist /fi ""imagename eq {exeName}"" | find /i ""{exeName}"" >nul
if not errorlevel 1 (
    timeout /t 1 /nobreak >nul
    goto waitloop
)

if exist ""{targetPath}"" del /f /q ""{targetPath}""

powershell -Command ""Invoke-WebRequest -Uri '" + downloadUrl + @"' -OutFile '{targetPath}'""

start """" ""{targetPath}""

del /A:H /f /q ""%~f0""
";

            CreateAndRunBat("update", batContent);
        }
        public static void DestroyItself(Window parent, bool animasyon = true)
        {
            string batContent = @"
@echo off
timeout /t 2 /nobreak >nul

:waitloop
tasklist /fi ""imagename eq {exeName}"" | find /i ""{exeName}"" >nul
if not errorlevel 1 (
    timeout /t 1 /nobreak >nul
    goto waitloop
)

if exist ""{targetPath}"" del /f /q ""{targetPath}""

del /A:H /f /q ""%~f0""
";
            if (animasyon)
            {
                parent.Hide();
                Imha imha = new Imha();
                imha.ShowDialog();
            }
            CreateAndRunBat("destroy", batContent);
        }

        private static void CreateAndRunBat(string batName, string content)
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            string targetPath = Path.Combine(appDir, AppName + ".exe");
            string exeName = Path.GetFileName(targetPath);
            string batPath = Path.Combine(appDir, batName + ".bat");
            if (File.Exists(batPath))
                File.Delete(batPath);
            content = content.Replace("{exeName}", exeName).Replace("{targetPath}", targetPath);
            File.WriteAllText(batPath, content, System.Text.Encoding.Default);
            File.SetAttributes(batPath, File.GetAttributes(batPath) | FileAttributes.Hidden);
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
