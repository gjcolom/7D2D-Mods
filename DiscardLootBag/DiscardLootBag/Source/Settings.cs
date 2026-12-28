using System;
using System.IO;
using System.Xml.Linq;

namespace DLB
{
    public enum LogLevel { Off, Normal, Verbose }

    /// <summary>Read once at startup from DiscardLootBagSettings.xml in the mod folder.</summary>
    public static class Settings
    {
        public const string FileName = "DiscardLootBagSettings.xml";

        public static LogLevel LogLevel = LogLevel.Verbose;

        public static void Load(string modPath)
        {
            string path = Path.Combine(modPath ?? "", FileName);
            if (!File.Exists(path))
            {
                global::Log.Warning($"[DLB] {FileName} not found in {modPath}; using built-in defaults (log {LogLevel})");
                return;
            }
            try
            {
                XElement root = XDocument.Load(path).Root;
                string v = (string)root.Element("LogLevel")?.Attribute("value");
                if (v != null)
                {
                    if (!Enum.TryParse(v.Trim(), true, out LogLevel level))
                        throw new FormatException($"<LogLevel> must be Verbose, Normal or Off, not '{v}'");
                    LogLevel = level;
                }
                global::Log.Out($"[DLB] Settings loaded: log {LogLevel}");
            }
            catch (Exception ex)
            {
                LogLevel = LogLevel.Verbose;
                global::Log.Error($"[DLB] Could not read {path}: {ex.Message}. Using built-in defaults (log {LogLevel}).");
            }
        }

        /// <summary>A step-by-step line (Verbose only).</summary>
        public static void Step(string msg)
        {
            if (LogLevel >= LogLevel.Verbose) global::Log.Out("[DLB] " + msg);
        }

        /// <summary>A result line (Normal and Verbose).</summary>
        public static void Result(string msg)
        {
            if (LogLevel >= LogLevel.Normal) global::Log.Out("[DLB] " + msg);
        }
    }
}
