using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MCRA
{
    /// <summary>
    /// Rolls bonus attributes ("stats") on a freshly crafted weapon or tool. All tuning comes from Settings
    /// (CraftedBonusesSettings.xml). See DESIGN.md, part 2.
    ///
    /// 1. World rule: the loot rolls (ItemClass.AddGSStats logic) at the crafter's game stage, with each
    ///    row's chance scaled by WorldChanceScale.
    /// 2. Perk bonus: the governing perk adds guaranteed independent rolls on random attributes.
    /// Bonuses do not depend on the crafted item's quality: every craft uses the item's top-quality rows.
    /// All crafted boosted rolls use only the CraftedCeiling fraction of the game's range, so the very
    /// best rolls stay loot-only.
    /// </summary>
    public static class CraftRoller
    {
        static List<KeyValuePair<string, FastTags<TagGroup.Global>>> perkTags;

        struct Roll
        {
            public PassiveEffects type;
            public int baseVal;
            public int added;
            public bool hasRow;
            public ItemClass.GSStat row; // the boosted range allowed for this game stage
        }

        public static void Apply(ItemValue iv, Recipe recipe, EntityAlive crafter, string source)
        {
            try
            {
                if (iv == null || recipe == null || recipe.IsScrap) return;
                ItemClass ic = iv.ItemClass;
                if (ic == null || ic.Stats == null || ic.Stats.Count == 0 || !iv.HasQuality) return;
                if (iv.HasStats()) return; // already rolled (shouldn't happen for a new item)

                int stage = crafter is EntityPlayer p ? p.gameStage : -1; // -1 = trader rule (lowest stage row)
                int level = PerkLevel(recipe, crafter, out string perk);
                PerkLevelSettings ls = Settings.Levels[level];
                int quality = iv.Quality;

                GameRandom rand = GameRandomManager.Instance.CreateGameRandom(Environment.TickCount ^ (crafter?.entityId ?? 0) * 7919 ^ iv.type);
                try
                {
                    var rolls = new List<Roll>(ic.Stats.Count);

                    // ---- 1. World rule ----
                    foreach (var kv in ic.Stats)
                    {
                        var r = new Roll { type = kv.Key };
                        ItemClass.GSStat b = ic.FindGSStat(kv.Value, 0, 0, rand); // small base roll, vanilla
                        if (b.quality >= 0) r.baseVal = (short)rand.RandomRange(b.min, b.max + 1);
                        ItemClass.GSStat a = WorldRow(kv.Value, stage, rand);
                        if (a.quality > 0) r.added = FromFraction(a, r.type, rand.RandomFloat);
                        r.hasRow = PerkRow(kv.Value, stage, out r.row);
                        rolls.Add(r);
                    }

                    // ---- 2. Perk bonuses: independent rolls, each on a different random attribute ----
                    int bonuses = ls.Guaranteed + (rand.RandomFloat < ls.ExtraChance ? 1 : 0);
                    var log = new StringBuilder();
                    var pool = new List<int>();
                    for (int i = 0; i < rolls.Count; i++)
                        if (rolls[i].hasRow && (Settings.StackOnNaturalBoost || rolls[i].added == 0)) pool.Add(i);

                    for (int n = 0; n < bonuses && pool.Count > 0; n++)
                    {
                        float f = Mathf.Clamp01(ls.Center + Settings.Spread * (rand.RandomFloat + rand.RandomFloat - 1f));
                        int pick = rand.RandomRange(pool.Count);
                        int i = pool[pick];
                        pool.RemoveAt(pick);

                        Roll r = rolls[i];
                        int perkVal = FromFraction(r.row, r.type, f);
                        if (r.added == 0)
                        {
                            r.added = perkVal;
                            log.Append($" +{r.type}");
                        }
                        else
                        {
                            // Natural + perk, capped at the crafted ceiling of the game's range.
                            Bounds(r.row, r.type, out int worst, out int best);
                            r.added = best < worst ? Math.Max(r.added + perkVal, best) : Math.Min(r.added + perkVal, best);
                            log.Append($" &{r.type}");
                        }
                        rolls[i] = r;
                    }

                    // ---- write to the item ----
                    iv.InitStats(rolls.Count);
                    int idx = 0;
                    foreach (var r in rolls)
                        if (r.baseVal + r.added != 0)
                            iv.SetStat(idx++, r.type, r.baseVal, r.added);
                    iv.RemoveUnusedStats();

                    if (Settings.Log)
                        Log.Out($"[MCRA] {source}: {ic.Name} Q{quality} crafter={(crafter != null ? crafter.EntityName : "?")} gs={stage} {perk ?? "no perk"}={level} bonuses={bonuses}{log} -> {Describe(iv)}");
                }
                finally
                {
                    GameRandomManager.Instance.FreeGameRandom(rand);
                }
            }
            catch (Exception ex)
            {
                Log.Error($"[MCRA] roll failed ({source}): {ex}");
            }
        }

        /// <summary>The highest quality this attribute has boosted rows for (6 in vanilla); 0 if none.</summary>
        static int TopQuality(List<ItemClass.GSStat> list)
        {
            int top = 0;
            foreach (var row in list) top = Math.Max(top, row.quality);
            return top;
        }

        /// <summary>
        /// Same search as vanilla ItemClass.FindGSStat (boosted rows at the highest game stage the crafter
        /// qualifies for), with two differences: it always reads the top-quality rows, whatever quality was
        /// crafted, and each row's chance from items.xml is multiplied by WorldChanceScale.
        /// A stage below every row (or unknown) uses the lowest-stage rows.
        /// Returns quality = -1 when nothing hits.
        /// </summary>
        static ItemClass.GSStat WorldRow(List<ItemClass.GSStat> list, int stage, GameRandom rand)
        {
            int quality = TopQuality(list);
            if (quality > 0)
            {
                int best = int.MinValue, lowest = int.MaxValue;
                foreach (var row in list)
                {
                    if (row.quality != quality) continue;
                    if (row.gameStage <= stage) best = Math.Max(best, row.gameStage);
                    lowest = Math.Min(lowest, row.gameStage);
                }
                int use = best != int.MinValue ? best : lowest;
                for (int i = list.Count - 1; i >= 0; i--)
                    if (list[i].quality == quality && list[i].gameStage == use && list[i].chance * Settings.WorldChanceScale > rand.RandomFloat)
                        return list[i];
            }
            ItemClass.GSStat none = list.Count > 0 ? list[0] : default;
            none.quality = -1;
            return none;
        }

        /// <summary>
        /// The recipe's tags. The game doesn't save or send them with a workstation queue (Recipe.Write), so a
        /// queue that came from another player or from a save has none; then they come from the loaded recipes.
        /// </summary>
        static FastTags<TagGroup.Global> RecipeTags(Recipe recipe)
        {
            FastTags<TagGroup.Global> tags = recipe.tags;
            if (tags.IsEmpty)
                foreach (Recipe r in CraftingManager.GetNonScrapableRecipes(recipe.GetName()))
                    tags |= r.tags;
            return tags;
        }

        /// <summary>Highest level among the governing perks, capped at the highest level in the settings.</summary>
        static int PerkLevel(Recipe recipe, EntityAlive crafter, out string perk)
        {
            perk = null;
            List<string> names;
            if (Settings.PerkOverrides.TryGetValue(recipe.GetName(), out string[] ov))
            {
                names = new List<string>(ov);
            }
            else
            {
                if (perkTags == null)
                {
                    var list = new List<KeyValuePair<string, FastTags<TagGroup.Global>>>();
                    foreach (var pc in Progression.ProgressionClasses.Values)
                        if (pc.IsPerk) list.Add(new KeyValuePair<string, FastTags<TagGroup.Global>>(pc.Name, FastTags<TagGroup.Global>.Parse(pc.Name)));
                    perkTags = list;
                }
                names = new List<string>();
                FastTags<TagGroup.Global> tags = RecipeTags(recipe);
                foreach (var kv in perkTags)
                    if (tags.Test_AnySet(kv.Value)) names.Add(kv.Key);
            }
            if (names.Count == 0) return 0;

            perk = string.Join("|", names);
            if (crafter?.Progression == null) return 0;
            int best = 0;
            foreach (var n in names)
            {
                ProgressionValue pv = crafter.Progression.GetProgressionValue(n);
                if (pv == null) continue;
                best = Math.Max(best, Mathf.FloorToInt(pv.GetCalculatedLevel(crafter)));
            }
            return Mathf.Clamp(best, 0, Settings.MaxLevel);
        }

        /// <summary>
        /// The top-quality boosted-roll row for this stage, ignoring the chance and the crafted quality.
        /// If the stage is below every row (or unknown) the lowest-stage row is used, which is what traders do.
        /// </summary>
        static bool PerkRow(List<ItemClass.GSStat> list, int stage, out ItemClass.GSStat row)
        {
            row = default;
            int quality = TopQuality(list);
            if (quality <= 0) return false;
            int best = int.MinValue, lowest = int.MaxValue, bestIdx = -1, lowIdx = -1;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].quality != quality) continue;
                int gs = list[i].gameStage;
                if (stage >= 0 && gs <= stage && gs > best) { best = gs; bestIdx = i; }
                if (gs < lowest) { lowest = gs; lowIdx = i; }
            }
            int pick = bestIdx >= 0 ? bestIdx : lowIdx;
            if (pick < 0) return false;
            row = list[pick];
            return row.min != 0 || row.max != 0;
        }

        /// <summary>
        /// Crafted range of a row: from the worst end of the game's range to CraftedCeiling of the way toward
        /// the best end. Lower is better for StaminaLoss / TargetArmor, so there best &lt; worst.
        /// </summary>
        static void Bounds(ItemClass.GSStat row, PassiveEffects type, out int worst, out int best)
        {
            int lo = Math.Min(row.min, row.max), hi = Math.Max(row.min, row.max);
            if (ItemValue.IsStatLowerBetter(type))
            {
                worst = hi;
                best = Mathf.RoundToInt(hi - Settings.CraftedCeiling * (hi - lo));
            }
            else
            {
                worst = lo;
                best = Mathf.RoundToInt(lo + Settings.CraftedCeiling * (hi - lo));
            }
        }

        /// <summary>f = 0 → worst end, f = 1 → crafted ceiling.</summary>
        static int FromFraction(ItemClass.GSStat row, PassiveEffects type, float f)
        {
            Bounds(row, type, out int worst, out int best);
            int v = Mathf.RoundToInt(worst + f * (best - worst));
            if (v == 0) v = best > 0 ? 1 : best < 0 ? -1 : 0; // keep it "boosted"
            return v;
        }

        static string Describe(ItemValue iv)
        {
            if (iv.Stats == null) return "no stats";
            var sb = new StringBuilder();
            foreach (var s in iv.Stats)
                sb.Append($"{s.type}{(s.value >= 0 ? "+" : "")}{s.value * 0.5f:0.#}%{(s.isBoosted ? "*" : "")} ");
            return sb.ToString().TrimEnd();
        }
    }
}
