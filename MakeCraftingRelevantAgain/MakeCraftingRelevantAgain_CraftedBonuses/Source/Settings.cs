using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;

namespace MCRA
{
    public sealed class PerkLevelSettings
    {
        public int Level;
        public int Guaranteed;
        public float ExtraChance;
        public float Center;
    }

    /// <summary>
    /// Tuning values, read once at startup from CraftedBonusesSettings.xml in the mod folder.
    /// The defaults below are only a fallback for a missing or broken file; the XML is the source of truth.
    /// </summary>
    public static class Settings
    {
        public const string FileName = "CraftedBonusesSettings.xml";

        public static float WorldChanceScale = 1f / 3f;
        public static float CraftedCeiling = 0.8f;
        public static float Spread = 0.15f;
        public static bool StackOnNaturalBoost = true;
        public static bool Log = true;

        /// <summary>Indexed by perk level; the highest entry is the cap.</summary>
        public static PerkLevelSettings[] Levels = DefaultLevels();

        /// <summary>Recipe name → perks to use instead of the recipe's perkX tags.</summary>
        public static Dictionary<string, string[]> PerkOverrides = new Dictionary<string, string[]>(StringComparer.Ordinal);

        public static int MaxLevel => Levels.Length - 1;

        static PerkLevelSettings[] DefaultLevels() => new[]
        {
            new PerkLevelSettings { Level = 0, Guaranteed = 0, ExtraChance = 0f,    Center = 0.50f },
            new PerkLevelSettings { Level = 1, Guaranteed = 1, ExtraChance = 0f,    Center = 0.60f },
            new PerkLevelSettings { Level = 2, Guaranteed = 1, ExtraChance = 0.25f, Center = 0.68f },
            new PerkLevelSettings { Level = 3, Guaranteed = 1, ExtraChance = 0.50f, Center = 0.75f },
            new PerkLevelSettings { Level = 4, Guaranteed = 2, ExtraChance = 0.25f, Center = 0.83f },
            new PerkLevelSettings { Level = 5, Guaranteed = 2, ExtraChance = 0.50f, Center = 0.90f },
        };

        public static void Load(string modPath)
        {
            string path = Path.Combine(modPath ?? "", FileName);
            if (!File.Exists(path))
            {
                global::Log.Warning($"[MCRA] {FileName} not found in {modPath}; using built-in defaults");
                return;
            }
            try
            {
                XElement root = XDocument.Load(path).Root;
                WorldChanceScale = Clamp01(F(root, "WorldChanceScale", WorldChanceScale), "WorldChanceScale");
                CraftedCeiling = Clamp01(F(root, "CraftedCeiling", CraftedCeiling), "CraftedCeiling");
                Spread = Clamp01(F(root, "Spread", Spread), "Spread");
                StackOnNaturalBoost = B(root, "StackOnNaturalBoost", StackOnNaturalBoost);
                Log = B(root, "Log", Log);

                XElement levels = root.Element("PerkLevels");
                if (levels != null)
                {
                    var map = new SortedDictionary<int, PerkLevelSettings>();
                    foreach (XElement e in levels.Elements("Level"))
                    {
                        var l = new PerkLevelSettings
                        {
                            Level = int.Parse(Attr(e, "level"), CultureInfo.InvariantCulture),
                            Guaranteed = Math.Max(0, int.Parse(Attr(e, "guaranteed"), CultureInfo.InvariantCulture)),
                            ExtraChance = Clamp01(float.Parse(Attr(e, "extra_chance"), CultureInfo.InvariantCulture), "extra_chance"),
                            Center = Clamp01(float.Parse(Attr(e, "center"), CultureInfo.InvariantCulture), "center"),
                        };
                        map[l.Level] = l;
                    }
                    int max = -1;
                    foreach (int k in map.Keys) max = Math.Max(max, k);
                    if (max < 0 || map.Count != max + 1 || !map.ContainsKey(0))
                        throw new FormatException("PerkLevels must list every level from 0 up, with no gaps");
                    var arr = new PerkLevelSettings[max + 1];
                    foreach (var kv in map) arr[kv.Key] = kv.Value;
                    Levels = arr;
                }

                XElement overrides = root.Element("PerkOverrides");
                if (overrides != null)
                {
                    PerkOverrides.Clear();
                    foreach (XElement e in overrides.Elements("Recipe"))
                    {
                        string name = Attr(e, "name");
                        var perks = new List<string>();
                        foreach (string p in Attr(e, "perks").Split(','))
                            if (p.Trim().Length > 0) perks.Add(p.Trim());
                        PerkOverrides[name] = perks.ToArray();
                    }
                }

                global::Log.Out($"[MCRA] Settings loaded: world chance x{WorldChanceScale:0.###}, crafted ceiling {CraftedCeiling:0.##}, spread {Spread:0.##}, " +
                                $"stack {StackOnNaturalBoost}, perk levels 0-{MaxLevel}, {PerkOverrides.Count} perk overrides");
            }
            catch (Exception ex)
            {
                global::Log.Error($"[MCRA] Could not read {path}: {ex.Message}. Using built-in defaults.");
                WorldChanceScale = 1f / 3f; CraftedCeiling = 0.8f; Spread = 0.15f; StackOnNaturalBoost = true; Log = true;
                Levels = DefaultLevels();
                PerkOverrides.Clear();
            }
        }

        static string Attr(XElement e, string name)
        {
            string v = (string)e.Attribute(name);
            if (v == null) throw new FormatException($"<{e.Name.LocalName}> is missing '{name}'");
            return v;
        }

        static float F(XElement root, string name, float def)
        {
            XElement e = root.Element(name);
            return e == null ? def : float.Parse(Attr(e, "value"), CultureInfo.InvariantCulture);
        }

        static bool B(XElement root, string name, bool def)
        {
            XElement e = root.Element(name);
            return e == null ? def : bool.Parse(Attr(e, "value"));
        }

        static float Clamp01(float v, string name)
        {
            if (v < 0f || v > 1f) global::Log.Warning($"[MCRA] {name}={v} is outside 0-1; clamped");
            return Math.Max(0f, Math.Min(1f, v));
        }
    }
}
