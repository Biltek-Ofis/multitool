using System;
using System.IO;
using System.Reflection;

namespace BiltekMultiTool
{
    public class ResourceManager
    {
        public static string ExtractToTemp(string resourceName, string outputFileName)
        {
            string appName = Assembly.GetEntryAssembly().GetName().Name;
            string path = Path.Combine(Path.GetTempPath(), appName + "-" + new Random().Next(1000).ToString(), outputFileName);
            return Extract(path, resourceName, outputFileName);
        }
        public static string ExtractToDeskTop(string resourceName, string outputFileName)
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), outputFileName);
            return Extract(path, resourceName, outputFileName);
        }

        private static string Extract(string path, string resourceName, string outputFileName)
        {
            // Assembly içindeki tüm resource isimlerini görmek istersen:
            // var names = Assembly.GetExecutingAssembly().GetManifestResourceNames();
            
            string directoryPath = Path.GetDirectoryName(path);
            if (!Directory.Exists(directoryPath))
                Directory.CreateDirectory(directoryPath);
            var assembly = Assembly.GetExecutingAssembly();

            using (Stream resourceStream = assembly.GetManifestResourceStream(resourceName))
            {
                if (resourceStream == null)
                    throw new FileNotFoundException($"Resource bulunamadı: {resourceName}");

                using (FileStream fileStream = new FileStream(path, FileMode.Create, FileAccess.Write))
                {
                    resourceStream.CopyTo(fileStream);
                }
            }

            return path;
        }
        public static bool Is64BitOS
        {
            get => Environment.Is64BitOperatingSystem;
        }
    }
}
