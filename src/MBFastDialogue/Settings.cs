using System.Collections.Generic;
using System.Xml.Serialization;

namespace MBFastDialogue
{
    public class Settings
    {
        [XmlElement("pattern_whitelist")]
        public Whitelist Whitelist { get; set; } = new Whitelist();

        [XmlElement("toggle_key")]
        public string ToggleKey { get; set; } = "X";

        [XmlElement("fast_hero_capture")]
        public bool IsFastHeroCaptureEnabled { get; set; } = true;
    }

    public class Whitelist
    {
        [XmlElement("pattern")]
        public List<string> WhitelistPatterns { get; set; } = new List<string>();
    }
}
