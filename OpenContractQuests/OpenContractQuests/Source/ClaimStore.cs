using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using UnityEngine;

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
    /// Attached parts (prefabs tagged "part": driveways, signs, fields) are never stored: they share the state of
    /// the location they belong to (see Owner), because a mission's rally point resets them together with it.
    /// </summary>
    public static class ClaimStore
    {
        public const string FileName = "OpenContractQuests.xml";

        static readonly Dictionary<Vector3i, Entry> entries = new Dictionary<Vector3i, Entry>();
        static string path;
        static bool loaded;

        // Bounding boxes of claimed/contested POIs, for position lookups (loot containers). Rebuilt on change.
        static readonly List<Box> boxes = new List<Box>();
        static bool boxesDirty = true;

        // Part -> the location it belongs to. Prefab placement doesn't change during a game.
        static readonly Dictionary<PrefabInstance, PrefabInstance> owners = new Dictionary<PrefabInstance, PrefabInstance>();
        static readonly FastTags<TagGroup.Poi> partTag = FastTags<TagGroup.Poi>.Parse("part");

        struct Box
        {
            public Vector3i Min, Size;
            public string Name;
            public bool Contains(Vector3i p) =>
                p.x >= Min.x && p.y >= Min.y && p.z >= Min.z && p.x < Min.x + Size.x && p.y < Min.y + Size.y && p.z < Min.z + Size.z;
        }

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
            boxesDirty = true;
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
                DropStoredParts();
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
            boxes.Clear();
            boxesDirty = true;
            owners.Clear();
        }

        public static bool IsPart(PrefabInstance pi) => pi?.prefab != null && pi.prefab.Tags.Test_AnySet(partTag);

        /// <summary>
        /// The location whose claim state applies here: the POI itself, or for an attached part, the location a
        /// mission's rally point resets it with (vanilla: DynamicPrefabDecorator.GetPrefabsIntersecting, every
        /// smaller prefab overlapping the mission's POI). Among the larger non-part prefabs overlapping the part,
        /// the largest one that can host a mission (has quest tags) wins: town and city block prefabs (tier 0, no
        /// quest tags, e.g. gravestowne_city_blk_01) overlap many parts but are never a mission's location.
        /// Without such a location: the largest overlapping prefab; a part with none stands for itself.
        /// </summary>
        public static PrefabInstance Owner(PrefabInstance pi)
        {
            if (!IsPart(pi)) return pi;
            if (owners.TryGetValue(pi, out PrefabInstance o)) return o;
            o = pi;
            DynamicPrefabDecorator deco = GameManager.Instance.GetDynamicPrefabDecorator();
            if (deco != null)
            {
                Vector3 pad = deco.boundsPad;
                var partBounds = new Bounds();
                partBounds.SetMinMax(pi.boundingBoxPosition, pi.boundingBoxPosition + pi.boundingBoxSize - pad);
                int partArea = pi.boundingBoxSize.x * pi.boundingBoxSize.z;
                int best = 0, bestQuest = 0;
                PrefabInstance any = null, quest = null;
                var b = new Bounds();
                lock (deco.listsLock)
                {
                    foreach (PrefabInstance c in deco.allPrefabs)
                    {
                        if (c == pi || c.prefab == null || IsPart(c) || c.prefab.Tags.Test_AnySet(DynamicPrefabDecorator.streetTileTag)) continue;
                        int area = c.boundingBoxSize.x * c.boundingBoxSize.z;
                        if (area <= partArea) continue;
                        bool hasQuests = !c.prefab.questTags.IsEmpty;
                        if (area <= (hasQuests ? bestQuest : best)) continue;
                        b.SetMinMax(c.boundingBoxPosition, c.boundingBoxPosition + c.boundingBoxSize - pad);
                        if (!b.Intersects(partBounds)) continue;
                        if (hasQuests) { quest = c; bestQuest = area; }
                        else { any = c; best = area; }
                    }
                }
                o = quest ?? any ?? pi;
            }
            owners[pi] = o;
            if (Settings.Log && o != pi)
                Log.Out($"[OCQ] Part {pi.prefab.PrefabName} at {pi.boundingBoxPosition} belongs to {o.prefab?.PrefabName} at {o.boundingBoxPosition}");
            return o;
        }

        /// <summary>Before v0.8.1 a rally point also stored its attached parts (as Contested); they now follow their location.</summary>
        static void DropStoredParts()
        {
            DynamicPrefabDecorator deco = GameManager.Instance.GetDynamicPrefabDecorator();
            if (deco == null || entries.Count == 0) return;
            var drop = new List<Vector3i>();
            lock (deco.listsLock)
                foreach (PrefabInstance pi in deco.allPrefabs)
                    if (IsPart(pi) && entries.ContainsKey(pi.boundingBoxPosition)) drop.Add(pi.boundingBoxPosition);
            if (drop.Count == 0) return;
            foreach (Vector3i k in drop)
            {
                Log.Out($"[OCQ] Dropped stored part {entries[k].Name} at {k} ({entries[k].State}): parts now follow the location they belong to");
                entries.Remove(k);
            }
            Save();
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
            poi = Owner(poi);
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
            poi = Owner(poi);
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
            boxesDirty = true;
            string extra = state == PoiState.Failed ? $", wild again in {Settings.FailedDaysEffective} days" : "";
            Log.Out($"[OCQ] {poi.prefab?.PrefabName ?? poi.name} at {poi.boundingBoxPosition}: {old} -> {state} ({reason}{extra})");
        }

        /// <summary>Testing: a Failed POI's timer runs out now; the next check turns it wild as it would after its days.</summary>
        public static bool ExpireNow(PrefabInstance poi)
        {
            poi = Owner(poi);
            if (poi == null || !entries.TryGetValue(poi.boundingBoxPosition, out Entry e) || e.State != PoiState.Failed) return false;
            e.Until = WorldTime();
            Save();
            return true;
        }

        /// <summary>
        /// Is this world position inside a claimed or contested POI? Cheap: a short list of boxes, rebuilt
        /// (one pass over the world's POIs) only after a state change.
        /// </summary>
        public static bool IsInProtected(Vector3i pos, out string name)
        {
            name = null;
            if (!loaded) return false;
            if (boxesDirty) RebuildBoxes();
            for (int i = 0; i < boxes.Count; i++)
                if (boxes[i].Contains(pos)) { name = boxes[i].Name; return true; }
            return false;
        }

        static void RebuildBoxes()
        {
            DynamicPrefabDecorator deco = GameManager.Instance.GetDynamicPrefabDecorator();
            if (deco == null) return; // stays dirty; tried again next call
            boxes.Clear();
            var wanted = new HashSet<Vector3i>();
            foreach (var kv in entries)
                if (kv.Value.State == PoiState.Claimed || kv.Value.State == PoiState.Contested) wanted.Add(kv.Key);
            if (wanted.Count > 0)
            {
                var all = new List<PrefabInstance>();
                lock (deco.listsLock) all.AddRange(deco.allPrefabs);
                foreach (PrefabInstance pi in all)
                {
                    PrefabInstance owner = Owner(pi); // a part is covered when its location is
                    if (owner != null && wanted.Contains(owner.boundingBoxPosition))
                        boxes.Add(new Box { Min = pi.boundingBoxPosition, Size = pi.boundingBoxSize,
                            Name = owner == pi ? (pi.prefab?.PrefabName ?? pi.name) : $"{owner.prefab?.PrefabName} (part {pi.prefab?.PrefabName})" });
                }
            }
            boxesDirty = false;
        }

        /// <summary>
        /// Claim Survey: the world's locations that have an entry (Claimed, Contested or Failed). One pass over the
        /// world's prefabs; callers use Get() for the current state (which also expires Failed ones).
        /// </summary>
        public static List<PrefabInstance> NonWildLocations()
        {
            var result = new List<PrefabInstance>();
            if (!loaded || entries.Count == 0) return result;
            DynamicPrefabDecorator deco = GameManager.Instance.GetDynamicPrefabDecorator();
            if (deco == null) return result;
            lock (deco.listsLock)
                foreach (PrefabInstance pi in deco.allPrefabs)
                    if (pi != null && !IsPart(pi) && entries.ContainsKey(pi.boundingBoxPosition)) result.Add(pi);
            return result;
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
