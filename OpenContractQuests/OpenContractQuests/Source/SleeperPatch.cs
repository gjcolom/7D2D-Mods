using HarmonyLib;

namespace OCQ
{
    /// <summary>
    /// The only place a cleared sleeper volume respawns: UpdatePlayerTouched resets it once worldTime passes
    /// respawnTime (set from Loot Respawn Days when it was cleared). In claimed POIs we skip that reset.
    /// Vanilla's timers are left untouched, so turning the setting off or the POI going wild restores
    /// vanilla behavior at once. A mission's POI reset (DespawnAndReset) clears wasCleared, so mission
    /// spawning is never blocked.
    /// </summary>
    [HarmonyPatch(typeof(SleeperVolume), nameof(SleeperVolume.UpdatePlayerTouched))]
    static class Patch_SleeperVolume_UpdatePlayerTouched
    {
        static bool Prefix(SleeperVolume __instance, World _world)
        {
            if (!Settings.KeepClaimedPOIsClear || !ClaimStore.Loaded) return true;
            if (!__instance.wasCleared || __instance.isSpawned || _world.worldTime < __instance.respawnTime) return true;
            if (!ClaimStore.IsProtected(__instance.prefabInstance)) return true;
            if (Settings.Log) Log.Out($"[OCQ] Kept sleeper volume {__instance.BoxMin} in {__instance.prefabInstance?.prefab?.PrefabName} clear (claimed POI)");
            return false;
        }
    }
}
