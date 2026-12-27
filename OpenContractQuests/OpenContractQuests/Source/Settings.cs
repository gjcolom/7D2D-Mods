using System;
using System.IO;
using System.Xml.Linq;

namespace OCQ
{
    /// <summary>
    /// Settings, read once at startup from OpenContractQuestsSettings.xml in the mod folder.
    /// The defaults below are only a fallback for a missing or broken file; the XML is the source of truth.
    /// Later milestones add their toggles here (VanillaPOIMissions, ProtectClaimedFromChunkReset).
    /// </summary>
    public static class Settings
    {
        public const string FileName = "OpenContractQuestsSettings.xml";

        public static bool KeepClaimedPOIsClear = true;
        public static bool Log = false;

        public struct StockEntry
        {
            public int FromTraderTier, Count, PerTier;
            public StockEntry(int fromTier, int count, int perTier) { FromTraderTier = fromTier; Count = count; PerTier = perTier; }

            /// <summary>Contracts of this type per restock at the given trader tier.</summary>
            public int CountAt(int tier) => tier < FromTraderTier ? 0 : Count + PerTier * (tier - FromTraderTier);
        }

        /// <summary>Claim contracts per restock, indexed by ContractType.</summary>
        public static StockEntry[] Stock;
        public static int ClaimContractPrice;
        public static int FailedDays; // 0: use the world's loot respawn days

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
            Stock = new[]
            {
                new StockEntry(1, 4, 1), // Clear: 4 at tier 1, +1 per tier
                new StockEntry(1, 4, 1), // Fetch/Clear
                new StockEntry(2, 5, 1), // Infested: from tier 2, 5 there, +1 per tier
                new StockEntry(2, 5, 1), // Restore Power
            };
            ClaimContractPrice = 500;
            FailedDays = 0;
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
                ClaimContractPrice = I(root, "ClaimContractPrice", ClaimContractPrice, 1);
                FailedDays = I(root, "FailedLocationDays", FailedDays, 0);
                XElement stock = root.Element("ClaimContractStock");
                if (stock != null)
                {
                    string[] names = { "Clear", "FetchClear", "Infested", "RestorePower" };
                    for (int i = 0; i < names.Length; i++)
                    {
                        XElement e = stock.Element(names[i]);
                        if (e == null) continue;
                        Stock[i] = new StockEntry(Att(e, "fromTraderTier", Stock[i].FromTraderTier, 1),
                            Att(e, "count", Stock[i].Count, 0), Att(e, "perTier", Stock[i].PerTier, 0));
                    }
                }
                global::Log.Out($"[OCQ] Settings loaded: keep claimed POIs clear {KeepClaimedPOIsClear}, log {Log}, claim contract price {ClaimContractPrice}, failed location days {(FailedDays > 0 ? FailedDays.ToString() : "loot respawn days")}, " +
                    $"stock Clear {S(0)}, Fetch/Clear {S(1)}, Infested {S(2)}, Restore Power {S(3)}");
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

        static int Att(XElement e, string att, int def, int min)
        {
            string v = (string)e.Attribute(att);
            if (v == null) return def;
            int n = int.Parse(v);
            if (n < min) throw new FormatException($"<{e.Name} {att}> must be at least {min}");
            return n;
        }

        static string S(int i) => $"{Stock[i].Count} from trader tier {Stock[i].FromTraderTier} +{Stock[i].PerTier}/tier";
    }
}
