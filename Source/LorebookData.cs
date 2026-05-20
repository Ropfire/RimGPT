using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using Verse;

namespace RimGPT
{
    [XmlRoot("Lorebook")]
    public class LorebookData
    {
        [XmlAttribute("Version")]
        public string Version { get; set; } = "1.0";

        [XmlElement("ColonyMeta")]
        public ColonyMeta ColonyMeta { get; set; } = new ColonyMeta();

        [XmlArray("StoryEntries"), XmlArrayItem("StoryEntry")]
        public List<StoryEntry> StoryEntries { get; set; } = new List<StoryEntry>();

        [XmlArray("AdvisorChat"), XmlArrayItem("ChatMessage")]
        public List<ChatMessage> AdvisorChat { get; set; } = new List<ChatMessage>();
    }

    public class ColonyMeta
    {
        [XmlElement("ColonyName")]
        public string ColonyName { get; set; } = "";

        [XmlElement("Ideology")]
        public string Ideology { get; set; } = "";

        [XmlElement("StartDate")]
        public string StartDate { get; set; } = "";
    }

    public class StoryEntry
    {
        [XmlElement("EntryID")]
        public Guid EntryID { get; set; } = Guid.NewGuid();

        [XmlElement("GameDate")]
        public string GameDate { get; set; } = "";

        [XmlElement("EventType")]
        public string EventType { get; set; } = "";

        [XmlElement("RawLog")]
        public string RawLog { get; set; } = "";

        [XmlElement("ColonySnapshot")]
        public string ColonySnapshot { get; set; } = "";

        [XmlElement("GeneratedStory")]
        public string GeneratedStory { get; set; } = "";
    }

    public class ChatMessage
    {
        [XmlElement("Timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        [XmlElement("Role")]
        public string Role { get; set; } = "";

        [XmlElement("Content")]
        public string Content { get; set; } = "";
    }
}
