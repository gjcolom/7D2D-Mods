using System.Collections.Generic;
using HarmonyLib;

namespace OCQ
{
    /// <summary>
    /// Loot Respawn Days refills an emptied loot container in TEFeatureStorage.UpdateTick (server): once the
    /// container is touched, empty, not player-placed/owned and its touched time is that many days old, it
    /// resets the item grid. Within those days a player inside 16 m restarts the timer.
    /// In claimed or contested POIs we skip only the refill (RespawnLootInClaimed = false). Everything before
    /// it runs as in vanilla and the container's timer is not changed, so once the POI is no longer claimed
    /// (or the setting is on) vanilla takes over again on the next tick. The base UpdateTick is empty, so
    /// skipping the method skips nothing else. A mission's POI reset refills containers by its own path.
    /// </summary>
    [HarmonyPatch(typeof(TEFeatureStorage), nameof(TEFeatureStorage.UpdateTick))]
    static class Patch_TEFeatureStorage_UpdateTick
    {
        static readonly HashSet<Vector3i> logged = new HashSet<Vector3i>();

        static bool Prefix(TEFeatureStorage __instance, World _world)
        {
            if (Settings.RespawnLootInClaimed || !ClaimStore.Loaded) return true;
            if (!RefillDue(__instance, _world)) return true;
            Vector3i pos = __instance.ToWorldPos();
            if (!ClaimStore.IsInProtected(pos, out string poiName)) return true;
            if (Settings.Log && logged.Add(pos))
                Log.Out($"[OCQ] Kept loot container at {pos} in {poiName} empty (claimed POI; logged once per container per session)");
            return false;
        }

        /// <summary>Vanilla's refill condition, read only.</summary>
        public static bool RefillDue(TEFeatureStorage s, World world)
        {
            int days = GamePrefs.GetInt(EnumGamePrefs.LootRespawnDays);
            ItemStackGrid g = s.itemGrid;
            if (s.Parent.PlayerPlaced || g == null || !g.Touched || g.PlayerOwned || days <= 0 || !s.IsEmpty()) return false;
            return (GameUtils.WorldTimeToTotalHours(world.worldTime) - GameUtils.WorldTimeToTotalHours(g.WorldTimeTouched)) / 24 >= days;
        }

        public static void ClearLogged() => logged.Clear();
    }
}
