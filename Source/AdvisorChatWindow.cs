using UnityEngine;
using Verse;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace RimGPT
{
    public class AdvisorChatWindow : Window
    {
        private Vector2 scrollPos = Vector2.zero;
        private string inputBuffer = "";
        private List<ChatMessageUI> messages = new List<ChatMessageUI>();
        private static LMApiClient apiClient = new LMApiClient();

        public override Vector2 InitialSize => new Vector2(600f, 500f);

        public AdvisorChatWindow()
        {
            this.closeOnCancel = true;
            this.closeOnAccept = false;
            this.forcePause = true;
            messages.Add(new ChatMessageUI("Советник", "Связь установлена. Я — Советник колонии. Чем могу помочь?"));
        }

        public override void DoWindowContents(Rect inRect)
        {
            // Check for pending reply from API
            if (!string.IsNullOrEmpty(apiClient.PendingReply))
            {
                messages.Add(new ChatMessageUI("Советник", apiClient.PendingReply));
                apiClient.PendingReply = null;
                scrollPos = new Vector2(scrollPos.x, float.MaxValue);
            }

            Rect chatRect = new Rect(inRect.x, inRect.y, inRect.width, inRect.yMax - 100f);
            Rect inputRect = new Rect(inRect.x, inRect.yMax - 60f, inRect.width - 120f, 30f);
            Rect sendBtnRect = new Rect(inRect.xMax - 100f, inRect.yMax - 60f, 100f, 30f);

            Widgets.DrawBox(chatRect);

            var scrollContentRect = new Rect(0f, 0f, chatRect.width, 2000f);
            Widgets.BeginScrollView(chatRect, ref scrollPos, scrollContentRect);

            float yOffset = 10f;
            foreach (var msg in messages)
            {
                Color textColor = msg.Sender == "Пользователь" ? Color.cyan : Color.green;
                GUI.color = textColor;

                string label = $"[{msg.Sender}]: {msg.Text}";
                float labelHeight = Text.CalcHeight(label, chatRect.width - 20f);
                Rect labelRect = new Rect(10f, yOffset, chatRect.width - 20f, Mathf.Max(20f, labelHeight));

                Widgets.Label(labelRect, label);
                GUI.color = Color.white;
                yOffset += labelHeight + 5f;
            }
            Widgets.EndScrollView();

            inputBuffer = Widgets.TextField(inputRect, inputBuffer);

            if (Widgets.ButtonText(sendBtnRect, "Отправить") ||
                (UnityEngine.Event.current != null &&
                 UnityEngine.Event.current.type == UnityEngine.EventType.KeyDown &&
                 UnityEngine.Event.current.keyCode == UnityEngine.KeyCode.Return))
            {
                if (!string.IsNullOrEmpty(inputBuffer) && !apiClient.IsGenerating)
                {
                    string userMsg = inputBuffer;
                    messages.Add(new ChatMessageUI("Пользователь", userMsg));
                    inputBuffer = "";

                    string history = BuildChatHistory();
                    Log.Message($"[RimGPT] Chat: Sending question ({userMsg.Length} chars, history: {history.Length} chars)");
                    messages.Add(new ChatMessageUI("Советник", "Думаю..."));

                    Task.Run(async () =>
                    {
                        string colonyState = ColonyStateAnalyzer.GetSnapshot();
                        string userPrompt = $"Состояние колонии на текущий момент:\n{colonyState}\n\nИстория разговора:\n{history}\n\nВопрос игрока:\n{userMsg}";
                        await apiClient.GenerateChatReplyAsync(ModMain.Instance.Settings.advisorPrompt, userPrompt);
                        if (apiClient.PendingReply != null)
                            Log.Message($"[RimGPT] Chat: Reply received ({apiClient.PendingReply.Length} chars)");
                        LorebookManager.AddChatMessage("Пользователь", userMsg);
                    });
                }
                else if (apiClient.IsGenerating)
                {
                    Log.Warning("[RimGPT] Chat: Request blocked - AI is still generating");
                }
            }

            Rect closeBtnRect = new Rect(inRect.xMax - 100f, inRect.yMax - 30f, 100f, 25f);
            if (Widgets.ButtonText(closeBtnRect, "Закрыть"))
                this.Close();
        }

        private string BuildChatHistory()
        {
            var sb = new StringBuilder();
            foreach (var msg in messages)
                sb.AppendLine($"[{msg.Sender}]: {msg.Text}");
            return sb.ToString().TrimEnd();
        }
    }

    public class ChatMessageUI
    {
        public string Sender;
        public string Text;
        public ChatMessageUI(string sender, string text)
        {
            Sender = sender;
            Text = text;
        }
    }
}
