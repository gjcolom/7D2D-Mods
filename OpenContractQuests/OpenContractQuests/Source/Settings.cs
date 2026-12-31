using System;
using System.Globalization;
using System.IO;
using System.Xml.Linq;

namespace OCQ
{
    /// <summary>
    /// Settings, read once at startup from OpenContractQuestsSettings.xml in the mod folder.
    /// The defaults below are only a fallback for a missing or broken file; the XML is the source of truth.
    /// </summary>
    public static class Settings
    {
        public const string FileName = "OpenContractQuestsSettings.xml";

        public static bool KeepClaimedPOIsClear = true;
        public static bool Log = false;
        public static bool RespawnLootInClaimed = false;
        /// <summary>No Reclaim contracts at traders; a Claim also works where a Reclaim would (claimed, failed, abandoned locations).</summary>
        public static bool ClaimsOnly = false;

        public struct StockEntry
        {
            public int FromTraderTier, Count;
            public float PerTier; // may be a fraction (e.g. 0.75): each tier's total is rounded down
            public int Price; // 0: the kind's general price (ClaimContractPrice / ReclaimContractPrice)
            public StockEntry(int fromTier, int count, float perTier, int price = 0) { FromTraderTier = fromTier; Count = count; PerTier = perTier; Price = price; }

            /// <summary>Contracts of this type per restock at the given trader tier (rounded down).</summary>
            public int CountAt(int tier) => tier < FromTraderTier ? 0 : (int)Math.Floor(Count + PerTier * (tier - FromTraderTier) + 0.0001f);
        }

        /// <summary>Claim contracts per restock, indexed by ContractType.</summary>
        public static StockEntry[] Stock;
        /// <summary>Reclaim contracts per restock, indexed by ContractType.</summary>
        public static StockEntry[] ReclaimStock;
        public static int ClaimContractPrice;
        public static int ReclaimContractPrice;

        public static StockEntry StockFor(ContractKind k, ContractType t) =>
            (k == ContractKind.Claim ? Stock : ReclaimStock)[(int)t];
        public static int FailedDays; // 0: use the world's loot respawn days

        /// <summary>Base price of a contract: its stock line's price, or the kind's general price.</summary>
        public static int PriceFor(ContractKind k, ContractType t)
        {
            int p = StockFor(k, t).Price;
            return p > 0 ? p : (k == ContractKind.Claim ? ClaimContractPrice : ReclaimContractPrice);
        }

        /// <summary>Show Locations: at most this many markers, within this many meters of the player.</summary>
        public static int FindCount;
        public static int FindRange;

        /// <summary>Claim Survey: marks within this many meters (0 = the whole world), refresh interval, stock per restock.</summary>
        public static int SurveyRange;
        public static int SurveyRefreshSeconds;
        public static int SurveyStock;

        /// <summary>Days a Failed POI stays Failed: the setting, or the world's loot respawn days (7 if that is off).</summary>
        public static int FailedDaysEffective
        {
            get
            {
                if (FailedDays > 0) return FailedDays;
                int d = GamePrefs.GetInt(EnumGamePrefs.LootRespawnDays);
                return d > 0 ? d : 7;
            }
        }

        static Settings() { ResetDefaults(); }

        static void ResetDefaults()
        {
            KeepClaimedPOIsClear = true;
            Log = false;
            RespawnLootInClaimed = false;
            ClaimsOnly = false;
            Stock = new[]
            {
                new StockEntry(1, 4, 1), // Clear: 4 at tier 1, +1 per tier
                new StockEntry(1, 4, 1), // Fetch/Clear
                new StockEntry(2, 10, 2, 750), // Infested: from tier 2, 10 there, +2 per tier (18 at tier 6, twice Clear); 750
                new StockEntry(2, 1, 0.75f), // Restore Power: 1 at tier 2, 4 at tier 6 (half of Clear, rounded down)
            };
            ReclaimStock = new[]
            {
                new StockEntry(2, 1, 1), // Clear: 1 at tier 2, +1 per tier (5 at tier 6)
                new StockEntry(2, 1, 1), // Fetch/Clear
                new StockEntry(2, 2, 2, 1500), // Infested: 2 at tier 2, +2 per tier (10 at tier 6); 1500
                new StockEntry(2, 1, 0.25f), // Restore Power: 1 at tier 2, 2 at tier 6 (half, rounded down)
            };
            ClaimContractPrice = 500;
            ReclaimContractPrice = 1000;
            FailedDays = 0;
            FindCount = 3;
            FindRange = 1000;
            SurveyRange = 2000;
            SurveyRefreshSeconds = 30;
            SurveyStock = 1;
        }

        public static void Load(string modPath)
        {
            string path = Path.Combine(modPath ?? "", FileName);
            if (!File.Exists(path))
            {
                global::Log.Warning($"[OCQ] {FileName} not found in {modPath}; using built-in defaults");
                return;
            }
            try
            {
                XElement root = XDocument.Load(path).Root;
                KeepClaimedPOIsClear = B(root, "KeepClaimedPOIsClear", KeepClaimedPOIsClear);
                Log = B(root, "Log", Log);
                RespawnLootInClaimed = B(root, "RespawnLootInClaimed", RespawnLootInClaimed);
                ClaimsOnly = B(root, "ClaimsOnly", ClaimsOnly);
                ClaimContractPrice = I(root, "ClaimContractPrice", ClaimContractPrice, 1);
                ReclaimContractPrice = I(root, "ReclaimContractPrice", ReclaimContractPrice, 1);
                FailedDays = I(root, "FailedLocationDays", FailedDays, 0);
                ReadStock(root.Element("ClaimContractStock"), Stock);
                ReadStock(root.Element("ReclaimContractStock"), ReclaimStock);
                XElement find = root.Element("FindLocations");
                if (find != null)
                {
                    FindCount = Att(find, "count", FindCount, 1);
                    FindRange = Att(find, "range", FindRange, 1);
                }
                XElement survey = root.Element("ClaimSurvey");
                if (survey != null)
                {
                    SurveyRange = Att(survey, "range", SurveyRange, 0);
                    SurveyRefreshSeconds = Att(survey, "refreshSeconds", SurveyRefreshSeconds, 5);
                    SurveyStock = Att(survey, "stock", SurveyStock, 0);
                }
                global::Log.Out($"[OCQ] Settings loaded: keep claimed POIs clear {KeepClaimedPOIsClear}, respawn loot in claimed POIs {RespawnLootInClaimed}, claims only {ClaimsOnly}, log {Log}, claim contract price {ClaimContractPrice}, reclaim contract price {ReclaimContractPrice}, failed location days {(FailedDays > 0 ? FailedDays.ToString() : "loot respawn days")}, find locations {FindCount} within {FindRange} m, " +
                    $"claim survey range {(SurveyRange > 0 ? SurveyRange + " m" : "unlimited")} refresh {SurveyRefreshSeconds} s stock {SurveyStock}, " +
                    $"claim stock {S(Stock)}; reclaim stock {S(ReclaimStock)}");
            }
            catch (Exception ex)
            {
                global::Log.Error($"[OCQ] Could not read {path}: {ex.Message}. Using built-in defaults.");
                ResetDefaults();
            }
        }

        static string Value(XElement root, string name)
        {
            XElement e = root.Element(name);
            if (e == null) return null;
            string v = (string)e.Attribute("value");
            if (v == null) throw new FormatException($"<{name}> is missing 'value'");
            return v;
        }

        static bool B(XElement root, string name, bool def) { string v = Value(root, name); return v == null ? def : bool.Parse(v); }

        static int I(XElement root, string name, int def, int min)
        {
            string v = Value(root, name);
            if (v == null) return def;
            int n = int.Parse(v);
            if (n < min) throw new FormatException($"<{name}> must be at least {min}");
            return n;
        }

        static float AttF(XElement e, string att, float def, float min)
        {
            string v = (string)e.Attribute(att);
            if (v == null) return def;
            float n = float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (n < min) throw new FormatException($"<{e.Name} {att}> must be at least {min}");
            return n;
        }

        static int Att(XElement e, string att, int def, int min)
        {
            string v = (string)e.Attribute(att);
            if (v == null) return def;
            int n = int.Parse(v);
            if (n < min) throw new FormatException($"<{e.Name} {att}> must be at least {min}");
            return n;
        }

        static void ReadStock(XElement stock, StockEntry[] into)
        {
            if (stock == null) return;
            string[] names = { "Clear", "FetchClear", "Infested", "RestorePower" };
            for (int i = 0; i < names.Length; i++)
            {
                XElement e = stock.Element(names[i]);
                if (e == null) continue;
                into[i] = new StockEntry(Att(e, "fromTraderTier", into[i].FromTraderTier, 1),
                    Att(e, "count", into[i].Count, 0), AttF(e, "perTier", into[i].PerTier, 0f), Att(e, "price", into[i].Price, 0));
            }
        }

        static string S(StockEntry[] a)
        {
            var parts = new string[a.Length];
            for (int i = 0; i < a.Length; i++)
                parts[i] = $"{Contracts.TypeName((ContractType)i)} {a[i].Count} from trader tier {a[i].FromTraderTier} +{a[i].PerTier.ToString(CultureInfo.InvariantCulture)}/tier{(a[i].Price > 0 ? $" price {a[i].Price}" : "")}";
            return string.Join(", ", parts);
        }
    }
}
