using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;

namespace OCQ
{
    public enum PoiState : byte
    {
        Wild = 0,      // not in the list: vanilla behavior
        Claimed = 1,   // cleared through a mission; cleared sleeper volumes don't respawn
        Contested = 2, // a mission's rally point reset it; clearing it claims it, failing a clear-type mission makes it Failed
        Failed = 3,    // a clear-type mission failed after resetting it: vanilla respawns, only a Reclaim works; wild again after the respawn time
    }

    /// <summary>
    /// Server-side list of claimed POIs, keyed by the POI's bounding-box position.
    /// Saved as OpenContractQuests.xml in the world's save folder, rewritten on every change (changes are rare).
    /// </summary>
    public static class ClaimStore
    {
        public const string FileName = "OpenContractQuests.xml";

        static readonly Dictionary<Vector3i, Entry> entries = new Dictionary<Vector3i, Entry>();
        static string path;
        static bool loaded;

        class Entry
        {
            public PoiState State;
            public string Name;
            public ulong Until; // Failed only: world time when it turns wild again
        }

        public static bool Loaded => loaded;
        public static int Count => entries.Count;

        public static void Load()
        {
            entries.Clear();
            loaded = false;
            if (!SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer) return;
            path = Path.Combine(GameIO.GetSaveGameDir(), FileName);
            loaded = true;
            if (!File.Exists(path))
            {
                Log.Out($"[OCQ] No claimed-POI file yet ({path}); starting empty");
                return;
            }
            try
            {
                foreach (XElement e in XDocument.Load(path).Root.Elements("poi"))
                {
                    var key = new Vector3i((int)e.Attribute("x"), (int)e.Attribute("y"), (int)e.Attribute("z"));
                    if (!Enum.TryParse((string)e.Attribute("state"), out PoiState st) || st == PoiState.Wild) continue;
                    ulong.TryParse((string)e.Attribute("until") ?? "0", out ulong until);
                    entries[key] = new Entry { State = st, Name = (string)e.Attribute("name") ?? "", Until = until };
                }
                Log.Out($"[OCQ] Loaded {entries.Count} claimed POIs from {path}");
            }
            catch (Exception ex)
            {
                Log.Error($"[OCQ] Could not read {path}: {ex.Message}. Starting empty; the file is left untouched until the next change.");
            }
        }

        public static void Unload()
        {
            entries.Clear();
            loaded = false;
            path = null;
        }

        static void Save()
        {
            if (!loaded || path == null) return;
            try
            {
                var root = new XElement("OpenContractQuests");
                foreach (var kv in entries)
                {
                    var el = new XElement("poi",
                        new XAttribute("x", kv.Key.x), new XAttribute("y", kv.Key.y), new XAttribute("z", kv.Key.z),
                        new XAttribute("state", kv.Value.State.ToString()), new XAttribute("name", kv.Value.Name ?? ""));
                    if (kv.Value.State == PoiState.Failed) el.Add(new XAttribute("until", kv.Value.Until));
                    root.Add(el);
                }
                string tmp = path + ".tmp";
                new XDocument(root).Save(tmp);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception ex)
            {
                Log.Error($"[OCQ] Could not save {path}: {ex.Message}");
            }
        }

        public static PoiState Get(PrefabInstance poi)
        {
            if (poi == null || !entries.TryGetValue(poi.boundingBoxPosition, out Entry e)) return PoiState.Wild;
            if (e.State == PoiState.Failed && WorldTime() >= e.Until)
            {
                entries.Remove(poi.boundingBoxPosition);
                Save();
                Log.Out($"[OCQ] {e.Name} at {poi.boundingBoxPosition}: Failed -> Wild (failure time passed)");
                return PoiState.Wild;
            }
            return e.State;
        }

        /// <summary>Claimed or contested: cleared sleeper volumes in it stay clear. Failed POIs respawn as in vanilla.</summary>
        public static bool IsProtected(PrefabInstance poi)
        {
            PoiState s = Get(poi);
            return s == PoiState.Claimed || s == PoiState.Contested;
        }

        public static void Set(PrefabInstance poi, PoiState state, string reason)
        {
            if (poi == null || !loaded) return;
            PoiState old = Get(poi);
            if (old == state) return;
            ulong until = 0;
            if (state == PoiState.Wild) entries.Remove(poi.boundingBoxPosition);
            else
            {
                if (state == PoiState.Failed) until = WorldTime() + (ulong)Settings.FailedDaysEffective * 24000UL;
                entries[poi.boundingBoxPosition] = new Entry { State = state, Name = poi.prefab?.PrefabName ?? poi.name, Until = until };
            }
            Save();
            string extra = state == PoiState.Failed ? $", wild again in {Settings.FailedDaysEffective} days" : "";
            Log.Out($"[OCQ] {poi.prefab?.PrefabName ?? poi.name} at {poi.boundingBoxPosition}: {old} -> {state} ({reason}{extra})");
        }

        static ulong WorldTime() => GameManager.Instance.World?.worldTime ?? 0;

        public static IEnumerable<string> Describe()
        {
            foreach (var kv in entries)
            {
                string s = $"{kv.Value.Name} at {kv.Key}: {kv.Value.State}";
                if (kv.Value.State == PoiState.Failed)
                {
                    ulong now = WorldTime();
                    ulong left = kv.Value.Until > now ? kv.Value.Until - now : 0;
                    s += $" (wild again in {left / 24000}d {left % 24000 / 1000}h)";
                }
                yield return s;
            }
        }
    }
}
