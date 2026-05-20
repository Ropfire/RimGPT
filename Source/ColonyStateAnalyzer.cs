using System.Text;
using RimWorld;
using Verse;

namespace RimGPT
{
    public static class ColonyStateAnalyzer
    {
        public static string GetSnapshot()
        {
            var sb = new StringBuilder();

            if (Find.Maps == null || Find.Maps.Count == 0)
                return "Нет активной карты.";

            int colonists = 0, guests = 0, prisoners = 0;
            float avgMood = 0f;
            int injured = 0, foodCount = 0;
            int wealth = 0;

            foreach (var map in Find.Maps)
            {
                if (map == null) continue;

                foreach (var pawn in map.mapPawns.AllPawns)
                {
                    if (pawn.Dead || pawn.Destroyed) continue;

                    if (pawn.IsColonist) colonists++;
                    else if (pawn.IsPrisonerOfColony) prisoners++;
                    else guests++;

                    if (pawn.health?.hediffSet?.hediffs != null && pawn.health.hediffSet.hediffs.Count > 0)
                        injured++;

                    if (pawn.needs?.mood != null)
                        avgMood += pawn.needs.mood.CurLevel;
                }

                foreach (var thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Pawn))
                {
                    // count things in stockpiles - simplified: just count all things
                }

                wealth += (int)map.wealthWatcher.WealthTotal;
            }

            // Count food via ThingCategoryDefOf
            foreach (var map in Find.Maps)
            {
                if (map == null) continue;
                var list = map.listerThings.ThingsInGroup(ThingRequestGroup.FoodSource);
                for (int i = 0; i < list.Count; i++)
                    foodCount += list[i].stackCount;
            }

            string ideology = "Нет";
            try { ideology = Find.FactionManager?.OfPlayer?.ideos?.PrimaryIdeo?.ToString() ?? "Нет"; } catch { }

            if (colonists > 0)
                avgMood /= colonists;

            sb.AppendLine($"Население: {colonists} колонистов, {guests} гостей, {prisoners} заключённых");
            sb.AppendLine($"Настроение: {avgMood:F1}");
            sb.AppendLine($"Раненых: {injured}");
            sb.AppendLine($"Еды: {foodCount}");
            sb.AppendLine($"Богатство: {wealth}");
            sb.AppendLine($"Идеология: {ideology}");

            return sb.ToString().TrimEnd();
        }
    }
}
