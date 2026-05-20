using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Verse;

namespace RimGPT
{
    public static class ExportManager
    {
        private static bool exported; // Флаг: экспорт делается только раз за всю игру

        public static void ExportAllItems()
        {
            // Сортируем барахло. Бюрократия важна даже на краю космоса.
            if (exported) return; // Уже выгрузили — не дублируем
            if (Find.Maps == null || Find.Maps.Count == 0) return;

            var map = Find.Maps[0];
            var itemCounts = new Dictionary<string, int>();
            var allThings = map.listerThings.AllThings;

            for (int i = 0; i < allThings.Count; i++)
            {
                var thing = allThings[i];
                string key = thing.def.label;
                if (string.IsNullOrEmpty(key)) key = thing.def.defName;
                if (itemCounts.ContainsKey(key))
                    itemCounts[key] += thing.stackCount;
                else
                    itemCounts[key] = thing.stackCount;
            }

            string folderPath = Path.Combine(Application.persistentDataPath, "RimGPT");
            Directory.CreateDirectory(folderPath);
            string filePath = Path.Combine(folderPath, "items_export.txt");

            var sb = new StringBuilder();
            sb.AppendLine($"=== Экспорт предметов ===");
            sb.AppendLine($"Дата: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Всего типов: {itemCounts.Count}");
            sb.AppendLine();

            var sorted = new List<KeyValuePair<string, int>>(itemCounts);
            sorted.Sort((a, b) => b.Value.CompareTo(a.Value));

            for (int i = 0; i < sorted.Count; i++)
                sb.AppendLine($"{sorted[i].Key} x{sorted[i].Value}");

            File.WriteAllText(filePath, sb.ToString());
            Log.Message($"[RimGPT] Items exported: {filePath} ({sorted.Count} types)");
            exported = true;
        }
    }
}
