using Microsoft.Win32;
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Biltek.MultiTool
{
    public class TemaDuzenleyici
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SystemParametersInfo(uint uAction, uint uParam, string lpvParam, uint fuWinIni);

        private const uint SPI_SETDESKWALLPAPER = 0x0014;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private const int SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNF_FLUSH = 0x1000;

        public static async Task SetDefault(Action<string> onLogLine) 
        {
            try
            {
                onLogLine("Windows teması düzenleniyor...");
                string defaultWindowsWallpaper = @"C:\Windows\Web\Wallpaper\Windows\img0.jpg";
                string registryPath = @"Control Panel\Desktop";
                Utils.SetRegValue(
                    RegistryHive.CurrentUser,
                    registryPath,
                    "WallpaperStyle",
                    "10",
                    RegistryValueKind.String
                );
                Utils.SetRegValue(
                    RegistryHive.CurrentUser,
                    registryPath,
                    "TileWallpaper",
                    "0",
                    RegistryValueKind.String
                );
                string deliveryManager = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
                Utils.SetRegValue(
                    RegistryHive.CurrentUser,
                    deliveryManager,
                    "RotatingLockScreenEnabled",
                    "0"
                );
                Utils.SetRegValue(
                    RegistryHive.CurrentUser,
                    deliveryManager,
                    "RotatingLockScreenOverlayEnabled",
                    "0"
                );
                string[] paths = new string[]
                {
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel",
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\ClassicStartMenu"
                };

                foreach (string path in paths)
                {
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{2cc5ca98-6485-489a-920e-b3e88a6ccb30}",
                        1
                    ); 
                    Utils.SetRegValue(
                        RegistryHive.CurrentUser,
                        path,
                        "{2cc5ca98-6485-489a-920e-b3e88a6ccce3}",
                        1
                    );
                }
                    
                onLogLine("Kayıt defteri güncellendi.");

                string clearSpotlightCache = "Remove-Item -Path \"$env:LOCALAPPDATA\\Packages\\Microsoft.Windows.ContentDeliveryManager_cw5n1h2txyewy\\Settings\\*\" -Force -ErrorAction SilentlyContinue";

                await Utils.RunPowershell(clearSpotlightCache, onLogLine);

                SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, defaultWindowsWallpaper, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_FLUSH, IntPtr.Zero, IntPtr.Zero);
                onLogLine("Masaüstü teması ayarlandı!");
            }
            catch (Exception ex)
            {
                onLogLine($"Masaüstü teması ayarlanırken bir hata oluştu: {ex.Message}");
            }
        }
    }
}
