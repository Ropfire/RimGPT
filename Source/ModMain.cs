using UnityEngine;
using Verse;

namespace RimGPT
{
    public class ModMain : Mod
    {
        public static ModMain Instance;
        public RimGPTSettings Settings;
        public static LorebookWindow lorebookWindow;
        public static AdvisorChatWindow chatWindow;

        public ModMain(ModContentPack content) : base(content)
        {
            Log.Message("[RimGPT] ModMain constructor called!");
            Instance = this;
            Settings = GetSettings<RimGPTSettings>();
            Log.Message("[RimGPT] ModMain initialized successfully");
        }

        public override string SettingsCategory()
        {
            return "AI Летописец и Советник";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Settings.DoSettingsWindowContents(inRect);
        }

        public static void OpenLorebook()
        {
            if (lorebookWindow == null)
            {
                lorebookWindow = new LorebookWindow();
            }
            Find.WindowStack.Add(lorebookWindow);
        }

        public static void OpenChat()
        {
            if (chatWindow == null)
            {
                chatWindow = new AdvisorChatWindow();
            }
            Find.WindowStack.Add(chatWindow);
        }
    }
}
