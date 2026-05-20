using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimGPT
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            try
            {
                new Harmony("egor.rimgpt").PatchAll();
                Log.Message("[RimGPT] Harmony patches applied successfully");
            }
            catch (Exception ex)
            {
                Log.Error($"[RimGPT] Harmony init failed: {ex.Message}\n{ex.StackTrace}");
            }
        }
    }

    public class EventCollector : GameComponent
    {
        private static List<GameEvent> dayEvents = new List<GameEvent>();
        private static int currentDay;

        public EventCollector(Game game) { }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref dayEvents, "dayEvents", LookMode.Deep);
            Scribe_Values.Look(ref currentDay, "currentDay", 0);
        }

        public override void GameComponentTick()
        {
            if (Current.Game == null || Find.TickManager == null) return;

            int day = Find.TickManager.TicksGame / 60000;
            if (day != currentDay)
            {
                Log.Message($"[RimGPT] GameComponentTick: Day changed {currentDay} -> {day}, events: {dayEvents.Count}");
                if (currentDay > 0 && dayEvents.Count > 0)
                    TriggerDailyDigest();
                currentDay = day;
            }
        }

        private static void TriggerDailyDigest()
        {
            var api = new LMApiClient();
            if (api.IsGenerating) return;

            string snapshot = ColonyStateAnalyzer.GetSnapshot();
            string eventsSummary = FormatEvents();
            string history = BuildHistory();

            string userPrompt = $"Состояние колонии:\n{snapshot}\n\n" +
                                $"События сегодня:\n{eventsSummary}\n\n" +
                                $"История прошлых дней:\n{history}";

            Task.Run(async () =>
            {
                await api.GenerateDailyDigestAsync(ModMain.Instance.Settings.systemPrompt, userPrompt);
                if (!string.IsNullOrEmpty(api.PendingStory))
                {
                    LorebookManager.AddStoryEntry("DailyDigest", eventsSummary, snapshot, api.PendingStory);
                    api.PendingStory = null;
                }
            });

            dayEvents.Clear();
        }

        private static string FormatEvents()
        {
            if (dayEvents.Count == 0) return "Нет событий сегодня.";
            var sb = new StringBuilder();
            foreach (var ev in dayEvents)
                sb.AppendLine($"- {ev.Type}: {ev.Description}");
            return sb.ToString().TrimEnd();
        }

        private static string BuildHistory()
        {
            var entries = LorebookManager.GetStoryEntries();
            if (entries.Count == 0) return "Пока нет записей.";
            var sb = new StringBuilder();
            int count = Math.Min(entries.Count, 5);
            for (int i = entries.Count - count; i < entries.Count; i++)
                sb.AppendLine($"[{entries[i].GameDate}] {entries[i].GeneratedStory}");
            return sb.ToString().TrimEnd();
        }

        public static void AddEvent(string type, string description)
        {
            dayEvents.Add(new GameEvent { Type = type, Description = description });
        }
    }

    public class GameEvent
    {
        public string Type { get; set; }
        public string Description { get; set; }
    }

    // ── Harmony Patches ──────────────────────────────────────────────

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class Patch_Pawn_Kill
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance, DamageInfo? dinfo, Hediff exactCulprit)
        {
            if (__instance == null) return;
            string cause = dinfo?.Def?.label ?? exactCulprit?.def?.label ?? "неизвестно";
            Log.Message($"[RimGPT] Event: Pawn killed - {__instance.Name} from {cause}");
            EventCollector.AddEvent("Смерть", $"{__instance.Name} умер от {cause}");
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.PreApplyDamage))]
    public static class Patch_Pawn_PreApplyDamage
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance, ref DamageInfo dinfo)
        {
            if (__instance == null || dinfo.Amount < 15f) return;
            Log.Message($"[RimGPT] Event: Pawn injured - {__instance.Name} ({dinfo.Amount:F0} dmg)");
            EventCollector.AddEvent("Ранение", $"{__instance.Name} получил {dinfo.Amount:F0} урона от {dinfo.Def?.label ?? "неизвестно"}");
        }
    }

    [HarmonyPatch(typeof(IncidentWorker_RaidEnemy), nameof(IncidentWorker_RaidEnemy.TryExecute))]
    public static class Patch_Raid
    {
        [HarmonyPostfix]
        public static void Postfix(IncidentParms parms, ref bool __result)
        {
            if (!__result) return;
            string faction = parms.faction?.Name ?? "неизвестная фракция";
            Log.Message($"[RimGPT] Event: Raid - {faction} ({parms.points:F0} pts)");
            EventCollector.AddEvent("Рейд", $"Атака {faction} силой {parms.points:F0} очков");
        }
    }

    [HarmonyPatch]
    public static class Patch_Construction
    {
        [HarmonyTargetMethod]
        public static System.Reflection.MethodInfo TargetMethod()
        {
            return AccessTools.Method(typeof(GenConstruct), "PlaceBlueprintForBuild",
                new Type[] { typeof(BuildableDef), typeof(IntVec3), typeof(Map), typeof(Rot4), typeof(Faction), typeof(ThingDef) });
        }

        [HarmonyPostfix]
        public static void Postfix(BuildableDef sourceDef)
        {
            if (sourceDef == null) return;
            Log.Message($"[RimGPT] Event: Construction planned - {sourceDef.label}");
            EventCollector.AddEvent("Строительство", $"Поставлен план: {sourceDef.label}");
        }
    }

    [HarmonyPatch(typeof(HediffSet), nameof(HediffSet.AddDirect))]
    public static class Patch_Disease
    {
        [HarmonyPostfix]
        public static void Postfix(Hediff hediff, Pawn ___pawn)
        {
            if (___pawn == null || hediff == null) return;
            if (hediff.def != null && hediff.def.chronic)
            {
                Log.Message($"[RimGPT] Event: Disease - {___pawn.Name} got {hediff.def.label}");
                EventCollector.AddEvent("Болезнь", $"{___pawn.Name} заболел {hediff.def.label}");
            }
        }
    }
}
