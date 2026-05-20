using UnityEngine;
using Verse;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RimGPT
{
    public class LorebookWindow : Window
    {
        private Vector2 timelineScrollPos = Vector2.zero;
        private Vector2 contentScrollPos = Vector2.zero;
        private int selectedIndex = -1;
        private List<StoryEntry> entries = new List<StoryEntry>();
        private bool isEditing;
        private string editBuffer = "";

        public override Vector2 InitialSize => new Vector2(1000f, 700f);

        public LorebookWindow()
        {
            this.forcePause = true;
            this.absorbInputAroundWindow = true;
            this.closeOnCancel = true;
            this.closeOnAccept = false;
            ReloadEntries();
        }

        private void ReloadEntries()
        {
            entries = LorebookManager.GetStoryEntries();
            Log.Message($"[RimGPT] Lorebook opened - {entries.Count} entries loaded");
        }

        public override void DoWindowContents(Rect inRect)
        {
            float footerHeight = 50f;
            float contentHeight = inRect.height - footerHeight;

            // Left panel (Timeline)
            Rect leftRect = new Rect(inRect.x, inRect.y, 300f, contentHeight);
            Widgets.DrawBox(leftRect);

            var timelineContentRect = new Rect(0f, 0f, 280f, Mathf.Max(contentHeight, entries.Count * 35f + 20f));
            Widgets.BeginScrollView(leftRect, ref timelineScrollPos, timelineContentRect);

            for (int i = 0; i < entries.Count; i++)
            {
                string date = entries[i].GameDate;
                string type = entries[i].EventType;
                Rect rowRect = new Rect(10f, i * 35f + 10f, 260f, 30f);

                if (Widgets.ButtonText(rowRect, $"{type} - {date}"))
                {
                    selectedIndex = i;
                    isEditing = false;
                }
            }

            if (entries.Count == 0)
                Widgets.Label(new Rect(10f, 10f, 260f, 30f), "Нет записей");

            Widgets.EndScrollView();

            // Right panel (Content)
            Rect rightRect = new Rect(inRect.x + 310f, inRect.y, inRect.width - 310f, contentHeight);
            Widgets.DrawBox(rightRect);

            if (selectedIndex >= 0 && selectedIndex < entries.Count)
            {
                var entry = entries[selectedIndex];

                if (isEditing)
                {
                    // Editing mode - text area
                    Widgets.Label(new Rect(rightRect.x + 10f, rightRect.y + 5f, rightRect.width - 20f, 20f), "Редактирование:");
                    Rect editRect = new Rect(rightRect.x + 10f, rightRect.y + 30f, rightRect.width - 20f, rightRect.height - 40f);
                    editBuffer = Widgets.TextArea(editRect, editBuffer);
                }
                else
                {
                    // View mode - dynamic height to prevent text overlap
                    string text = $"Дата: {entry.GameDate}\n" +
                                  $"Событие: {entry.EventType}\n\n" +
                                  $"Состояние колонии:\n{entry.ColonySnapshot}\n\n" +
                                  $"Лог событий:\n{entry.RawLog}\n\n" +
                                  $"=== Сгенерированная хроника ===\n{entry.GeneratedStory}";
                    float textHeight = Text.CalcHeight(text, rightRect.width - 40f);
                    var contentRect = new Rect(0f, 0f, rightRect.width - 20f, textHeight + 20f);
                    Widgets.BeginScrollView(rightRect, ref contentScrollPos, contentRect);

                    Widgets.Label(new Rect(10f, 10f, rightRect.width - 40f, textHeight + 10f), text);

                    Widgets.EndScrollView();
                }
            }
            else
            {
                Widgets.Label(new Rect(10f, 10f, rightRect.width - 40f, 30f), "Выберите запись слева");
            }

            // Footer buttons
            float btnHeight = 40f;
            float footerY = inRect.yMax - footerHeight + 5f;

            Rect closeBtnRect = new Rect(inRect.x, footerY, 100f, btnHeight);
            if (Widgets.ButtonText(closeBtnRect, "Закрыть"))
                this.Close();

            float btnWidth = 180f;
            Rect btnRegenRect = new Rect(inRect.xMax - btnWidth - btnWidth - 10f - 100f, footerY, btnWidth, btnHeight);
            if (Widgets.ButtonText(btnRegenRect, "Сгенерировать заново"))
            {
                RegenerateSelected();
            }

            Rect btnEditRect = new Rect(inRect.xMax - btnWidth - 100f, footerY, btnWidth, btnHeight);
            if (Widgets.ButtonText(btnEditRect, isEditing ? "Сохранить" : "Редактировать"))
            {
                if (selectedIndex >= 0 && selectedIndex < entries.Count)
                {
                    if (isEditing)
                    {
                        // Save edited text
                        var entry = entries[selectedIndex];
                        entry.GeneratedStory = editBuffer;
                        LorebookManager.Save();
                        isEditing = false;
                        Log.Message("[RimGPT] Lorebook entry edited and saved");
                    }
                    else
                    {
                        editBuffer = entries[selectedIndex].GeneratedStory;
                        isEditing = true;
                    }
                }
            }
        }

        private void RegenerateSelected()
        {
            if (selectedIndex < 0 || selectedIndex >= entries.Count) return;

            var entry = entries[selectedIndex];
            string snapshot = ColonyStateAnalyzer.GetSnapshot();
            string prompt = $"Состояние колонии:\n{snapshot}\n\nСобытия:\n{entry.RawLog}";

            var api = new LMApiClient();
            if (api.IsGenerating) return;

            Log.Message($"[RimGPT] Lorebook: Regenerating entry {selectedIndex}");
            Task.Run(async () =>
            {
                await api.GenerateDailyDigestAsync(ModMain.Instance.Settings.systemPrompt, prompt);
                if (!string.IsNullOrEmpty(api.PendingStory))
                {
                    entry.GeneratedStory = api.PendingStory;
                    LorebookManager.Save();
                    api.PendingStory = null;
                    Log.Message("[RimGPT] Lorebook entry regenerated");
                }
            });
        }
    }
}
