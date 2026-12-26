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
                global::Log.Out($"[OCQ] Settings loaded: keep claimed POIs clear {KeepClaimedPOIsClear}, log {Log}");
            }
            catch (Exception ex)
            {
                global::Log.Error($"[OCQ] Could not read {path}: {ex.Message}. Using built-in defaults.");
                KeepClaimedPOIsClear = true; Log = false;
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
    }
}
