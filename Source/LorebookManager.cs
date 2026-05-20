using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using UnityEngine;
using Verse;

namespace RimGPT
{
    public static class LorebookManager
    {
        private static string folderPath;
        private static string filePath;
        private static LorebookData data;
        private static Dictionary<string, FeedbackEntry> feedbackStore = new Dictionary<string, FeedbackEntry>();

        static LorebookManager()
        {
            folderPath = Path.Combine(Application.persistentDataPath, "RimGPT");
            filePath = Path.Combine(folderPath, "lorebook.xml");
            data = new LorebookData();
            Load();
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(filePath))
                {
                    var serializer = new XmlSerializer(typeof(LorebookData));
                    using (var reader = new FileStream(filePath, FileMode.Open))
                    {
                        data = (LorebookData)serializer.Deserialize(reader);
                    }
                }
                else
                {
                    Initialize();
                }
            }
            catch (Exception ex)
            {
                Log.Error($"[RimGPT] Ошибка загрузки: {ex.Message}");
                Initialize();
            }
        }

        private static void Initialize()
        {
            data = new LorebookData();
            string colonyName = "Неизвестная колония";
            if (Find.Maps != null && Find.Maps.Count > 0 && Find.Maps[0] != null)
                colonyName = Find.Maps[0].Biome.LabelCap;
            string ideoName = "Нет идеологии";
            try { ideoName = Find.FactionManager?.OfPlayer?.ideos?.PrimaryIdeo?.ToString() ?? "Нет идеологии"; } catch { }
            data.ColonyMeta = new ColonyMeta
            {
                ColonyName = colonyName,
                Ideology = ideoName,
                StartDate = "День 1"
            };
            Save();
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(folderPath);
                var serializer = new XmlSerializer(typeof(LorebookData));
                using (var writer = new FileStream(filePath, FileMode.Create))
                {
                    serializer.Serialize(writer, data);
                }
            }
            catch (Exception ex)
            {
                Log.Error($"[RimGPT] Ошибка сохранения: {ex.Message}");
            }
        }

        public static void AddStoryEntry(string eventType, string rawLog, string snapshot, string generatedStory)
        {
            string date = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
            var entry = new StoryEntry
            {
                GameDate = date,
                EventType = eventType,
                RawLog = rawLog,
                ColonySnapshot = snapshot,
                GeneratedStory = generatedStory
            };
            data.StoryEntries.Add(entry);
            Save();
        }

        public static void AddChatMessage(string role, string content)
        {
            var msg = new ChatMessage { Role = role, Content = content };
            data.AdvisorChat.Add(msg);
            Save();
        }

        public static List<StoryEntry> GetStoryEntries() => data.StoryEntries;
        public static List<ChatMessage> GetChatMessages() => data.AdvisorChat;
        public static ColonyMeta GetColonyMeta() => data.ColonyMeta;

        public static void AddFeedback(FeedbackEntry entry)
        {
            feedbackStore[entry.TargetID] = entry;
        }

        public static void RemoveFeedback(string targetId)
        {
            feedbackStore.Remove(targetId);
        }

        public static FeedbackType? GetFeedback(string targetId)
        {
            if (feedbackStore.TryGetValue(targetId, out var entry))
                return entry.Type;
            return null;
        }

        public static FeedbackStats GetFeedbackStats()
        {
            int likes = 0, dislikes = 0;
            foreach (var entry in feedbackStore.Values)
            {
                if (entry.Type == FeedbackType.Like)
                    likes++;
                else
                    dislikes++;
            }
            return new FeedbackStats { TotalLikes = likes, TotalDislikes = dislikes, TotalEntries = feedbackStore.Count };
        }
    }
}
