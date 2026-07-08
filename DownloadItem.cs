using System.Collections.Generic;
using System.Xml.Serialization;

namespace BiltekMultiTool
{
    [XmlRoot("Downloads")]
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
    }
}
