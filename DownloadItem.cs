using System.Collections.Generic;
using System.Xml.Serialization;

namespace BiltekMultiTool
{
    [XmlRoot("Root")]
    public class RootObject
    {
        [XmlElement("Version")]
        public string Version { get; set; }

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
        public string Type { get; set; }
        public bool RequireAdmin { get; set; }
        public string DownloadUrl { get; set; }
        public string Arguments { get; set; }
    }
}
