using System;
using HarmonyLib;

namespace OCQ
{
    public sealed class ModApi : IModApi
    {
        public const string Version = "0.7.0";

        public void InitMod(Mod modInstance)
        {
            try
            {
                Settings.Load(modInstance?.Path);
                new Harmony("com.ocq.opencontractquests").PatchAll();
                ModEvents.GameStartDone.RegisterHandler((ref ModEvents.SGameStartDoneData _) => { Contracts.ApplyPrices(); ClaimStore.Load(); });
                ModEvents.WorldShuttingDown.RegisterHandler((ref ModEvents.SWorldShuttingDownData _) => { ClaimStore.Unload(); Patch_TEFeatureStorage_UpdateTick.ClearLogged(); });
                Log.Out($"[OCQ] Open Contract Quests v{Version} active (M4: claimed loot stays looted)");
            }
            catch (Exception ex)
            {
                Log.Error($"[OCQ] Failed to initialize: {ex}");
            }
        }
    }
}
