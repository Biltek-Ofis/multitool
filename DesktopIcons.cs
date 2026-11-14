using Microsoft.Win32;
using System;
using System.Runtime.InteropServices;

namespace Biltek.MultiTool
{
    public class DesktopIcons
    {
        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private const int SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNF_FLUSH = 0x1000;

        public static void EnableAll(Action<string> onLogLine)
        {
            try
            {
                onLogLine("Masaüstü simgeleri etkinleştiriliyor...");
                string[] registryPaths = new string[]
                {
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel",
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\ClassicStartMenu" // Klasik görünüm kilidi
                };
                foreach (string path in registryPaths)
                {
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{20D04FE0-3AEA-1069-A2D8-08002B30309D}",
                        0
                    );
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{645FF040-5081-101B-9F08-00AA002F954E}",
                        0
                    );
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}",
                        0
                    );
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{26EE0668-A00A-44D7-9371-BEB064C98683}",
                        0
                    );
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}",
                        0
                    );
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{21EC2020-3AEA-1069-A2DD-08002B30309D}",
                        0
                    );
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{59031a47-3f72-44a7-89c5-5595fe6b30ee}",
                        0
                    );
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{F02C1A65-96B2-4456-9E44-98A7276340DF}",
                        0
                    );
                }
                string explorerAdvancedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
                Utils.SetRegValue(
                    RegistryHive.CurrentUser,
                    explorerAdvancedPath,
                    "HideIcons",
                    0
                );

                onLogLine("Kayıt defteri güncellendi.");

                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_FLUSH, IntPtr.Zero, IntPtr.Zero);

                onLogLine("Masaüstü yenilendi. Tüm simgeler aktif!");
            }
            catch (Exception ex)
            {
                onLogLine($"Masaüstü simgeleri düzenlenirken bir hata oluştu: {ex.Message}");
            }
        }
    }
}
