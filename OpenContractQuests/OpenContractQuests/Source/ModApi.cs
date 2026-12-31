using System;
using HarmonyLib;

namespace OCQ
{
    public sealed class ModApi : IModApi
    {
        public const string Version = "0.8.4";

        public void InitMod(Mod modInstance)
        {
            try
            {
                Settings.Load(modInstance?.Path);
                new Harmony("com.ocq.opencontractquests").PatchAll();
                ModEvents.GameStartDone.RegisterHandler((ref ModEvents.SGameStartDoneData _) => { Contracts.ApplyPrices(); ClaimStore.Load(); });
                ModEvents.WorldShuttingDown.RegisterHandler((ref ModEvents.SWorldShuttingDownData _) => { LocationMarkers.Clear(null); ClaimStore.Unload(); Patch_TEFeatureStorage_UpdateTick.ClearLogged(); });
                ModEvents.GameUpdate.RegisterHandler((ref ModEvents.SGameUpdateData _) => LocationMarkers.Update());
                Log.Out($"[OCQ] Open Contract Quests v{Version} active (M5: Show Locations, Infested prices, text pass; parts follow their location; ClaimsOnly; trader tab)");
            }
            catch (Exception ex)
            {
                Log.Error($"[OCQ] Failed to initialize: {ex}");
            }
        }
    }
}
