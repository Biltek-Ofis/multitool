using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace BiltekMultiTool
{
    public class ResourceManager
    {
        public static string ExtractResourceToTemp(string resourceName, string outputFileName)
        {
            // Assembly içindeki tüm resource isimlerini görmek istersen:
            // var names = Assembly.GetExecutingAssembly().GetManifestResourceNames();

            string tempPath = Path.Combine(Path.GetTempPath(), outputFileName);

            var assembly = Assembly.GetExecutingAssembly();

            using (Stream resourceStream = assembly.GetManifestResourceStream(resourceName))
            {
                if (resourceStream == null)
                    throw new FileNotFoundException($"Resource bulunamadı: {resourceName}");

                using (FileStream fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
                {
                    resourceStream.CopyTo(fileStream);
                }
            }

            return tempPath;
        }
        public static bool Is64BitOS
        {
            get => Environment.Is64BitOperatingSystem;
        }
    }
}
