using System;
using System.Globalization;
using System.IO;
using System.Xml.Linq;

namespace BDB
{
    /// <summary>
    /// Tuning values, read once at startup from BetterDroneBehaviorSettings.xml in the mod folder.
    /// The defaults below are only a fallback for a missing or broken file; the XML is the source of truth.
    /// </summary>
    public static class Settings
    {
        public const string FileName = "BetterDroneBehaviorSettings.xml";

        public static string CombatBuff = "buffBDBCombatActivity";
        public static bool CountAiming = true;
        public static bool WakeWhenInTheWay = true;
        public static bool NoEarlyStopInTheWay = true;
        public static bool IgnoreLookAtInCombat = true;
        public static float InTheWayAngle = 70f;
        public static float ResumeGap = 5f;
        public static bool Log = false;

        public static void Load(string modPath)
        {
            string path = Path.Combine(modPath ?? "", FileName);
            if (!File.Exists(path))
            {
                global::Log.Warning($"[BDB] {FileName} not found in {modPath}; using built-in defaults");
                return;
            }
            try
            {
                XElement root = XDocument.Load(path).Root;
                CombatBuff = S(root, "CombatBuff", CombatBuff);
                CountAiming = B(root, "CountAiming", CountAiming);
                WakeWhenInTheWay = B(root, "WakeWhenInTheWay", WakeWhenInTheWay);
                NoEarlyStopInTheWay = B(root, "NoEarlyStopInTheWay", NoEarlyStopInTheWay);
                IgnoreLookAtInCombat = B(root, "IgnoreLookAtInCombat", IgnoreLookAtInCombat);
                InTheWayAngle = Math.Max(0f, Math.Min(180f, F(root, "InTheWayAngle", InTheWayAngle)));
                ResumeGap = Math.Max(0f, F(root, "ResumeGap", ResumeGap));
                Log = B(root, "Log", Log);
                global::Log.Out($"[BDB] Settings loaded: buff '{CombatBuff}', aiming {CountAiming}, wake {WakeWhenInTheWay}, " +
                                $"no early stop {NoEarlyStopInTheWay}, ignore look-at {IgnoreLookAtInCombat}, angle {InTheWayAngle}, resume gap {ResumeGap} m");
            }
            catch (Exception ex)
            {
                global::Log.Error($"[BDB] Could not read {path}: {ex.Message}. Using built-in defaults.");
                CombatBuff = "buffBDBCombatActivity"; CountAiming = true; WakeWhenInTheWay = true; NoEarlyStopInTheWay = true;
                IgnoreLookAtInCombat = true; InTheWayAngle = 70f; ResumeGap = 5f; Log = false;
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

        static string S(XElement root, string name, string def) => Value(root, name) ?? def;
        static bool B(XElement root, string name, bool def) { string v = Value(root, name); return v == null ? def : bool.Parse(v); }
        static float F(XElement root, string name, float def) { string v = Value(root, name); return v == null ? def : float.Parse(v, CultureInfo.InvariantCulture); }
    }
}
