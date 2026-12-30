using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ST
{
    public enum LogLevel { Off, Normal, Verbose }

    /// <summary>Read once at startup from SightTunerSettings.xml in the mod folder.</summary>
    public static class Settings
    {
        public const string FileName = "SightTunerSettings.xml";

        public static LogLevel LogLevel = LogLevel.Verbose;
        public static float[] OffsetSteps = { 0.001f, 0.0001f, 0.01f };
        public static int[] FovSteps = { 1, 5 };
        public static bool KeepAfterClose = true;
        public static float PanelX = 40f, PanelY = 120f, PanelScale = 1f;

        public static void Load(string modPath)
        {
            string path = Path.Combine(modPath ?? "", FileName);
            if (!File.Exists(path))
            {
                global::Log.Warning($"[ST] {FileName} not found in {modPath}; using built-in defaults");
                return;
            }
            try
            {
                XElement root = XDocument.Load(path).Root;
                string Val(string name) => (string)root.Element(name)?.Attribute("value");

                string v = Val("LogLevel");
                if (v != null)
                {
                    if (!Enum.TryParse(v.Trim(), true, out LogLevel level))
                        throw new FormatException($"<LogLevel> must be Verbose, Normal or Off, not '{v}'");
                    LogLevel = level;
                }
                if ((v = Val("OffsetSteps")) != null)
                    OffsetSteps = v.Split(',').Select(s => float.Parse(s.Trim(), CultureInfo.InvariantCulture)).ToArray();
                if ((v = Val("FovSteps")) != null)
                    FovSteps = v.Split(',').Select(s => int.Parse(s.Trim(), CultureInfo.InvariantCulture)).ToArray();
                if ((v = Val("KeepAfterClose")) != null) KeepAfterClose = bool.Parse(v.Trim());
                if ((v = Val("PanelX")) != null) PanelX = float.Parse(v, CultureInfo.InvariantCulture);
                if ((v = Val("PanelY")) != null) PanelY = float.Parse(v, CultureInfo.InvariantCulture);
                if ((v = Val("PanelScale")) != null) PanelScale = float.Parse(v, CultureInfo.InvariantCulture);
                if (OffsetSteps.Length == 0 || FovSteps.Length == 0) throw new FormatException("step lists can't be empty");

                global::Log.Out($"[ST] Settings loaded: log {LogLevel}, offset steps {string.Join("/", OffsetSteps.Select(Fmt.F))}, " +
                                $"FOV steps {string.Join("/", FovSteps)}, keep after close {KeepAfterClose}, panel at {PanelX},{PanelY} x{PanelScale}");
            }
            catch (Exception ex)
            {
                LogLevel = LogLevel.Verbose;
                OffsetSteps = new[] { 0.001f, 0.0001f, 0.01f };
                FovSteps = new[] { 1, 5 };
                KeepAfterClose = true;
                PanelX = 40f; PanelY = 120f; PanelScale = 1f;
                global::Log.Error($"[ST] Could not read {path}: {ex.Message}. Using built-in defaults.");
            }
        }

        /// <summary>A step-by-step line (Verbose only).</summary>
        public static void Step(string msg)
        {
            if (LogLevel >= LogLevel.Verbose) global::Log.Out("[ST] " + msg);
        }

        /// <summary>A result line (Normal and Verbose).</summary>
        public static void Result(string msg)
        {
            if (LogLevel >= LogLevel.Normal) global::Log.Out("[ST] " + msg);
        }
    }

    /// <summary>Number formatting shared by the panel and the log (invariant culture, no trailing zeros).</summary>
    public static class Fmt
    {
        public static string F(float f) => f.ToString("0.#####", CultureInfo.InvariantCulture);
        public static string V(UnityEngine.Vector3 v) => $"{F(v.x)},{F(v.y)},{F(v.z)}";
    }
}
