using System.Collections.Generic;
using System.Xml.Serialization;

namespace Biltek.MultiTool
{
    [XmlRoot("Root")]
    public class RootObject
    {
        [XmlElement("Version")]
        public string Version { get; set; }

        [XmlElement("Standart")]
        public Programs Standart { get; set; }

        [XmlElement("RemoteDesktop")]
        public Programs RemoteDesktop { get; set; }

        [XmlElement("Test")]
        public Programs Test { get; set; }

        [XmlElement("NVIDIA")]
        public Programs NVIDIA { get; set; }

        [XmlElement("AMD")]
        public Programs AMD { get; set; }

        [XmlElement("INTEL")]
        public Programs INTEL { get; set; }
    }

    public class Programs
    {
        [XmlElement("Downloads")]
        public DownloadList Downloads { get; set; }
    }
    public class DownloadList
    {
        [XmlElement("Item")]
        public List<DownloadItem> Items { get; set; }
    }

    public class DownloadItem
    {
        [XmlIgnore]
        public string Type => TypeRaw?.Trim();
        [XmlElement("Type")]
        public string TypeRaw { get; set; }
        public bool RequireAdmin { get; set; }
        [XmlIgnore]
        public string DownloadUrl => DownloadUrlRaw?.Trim();
        [XmlElement("DownloadUrl")]
        public string DownloadUrlRaw { get; set; }
        [XmlIgnore]
        public string Arguments => ArgumentsRaw?.Trim();
        [XmlElement("Arguments")]
        public string ArgumentsRaw { get; set; }
        [XmlIgnore]
        public string InstalledLocation => InstalledLocationRaw?.Trim();
        [XmlElement("InstalledLocation")]
        public string InstalledLocationRaw { get; set; }
        public bool RunAfterInstall { get; set; }
        [XmlIgnore]
        public bool Download { get; set; } = true;
        public string Name { get; set; }
    }
}
