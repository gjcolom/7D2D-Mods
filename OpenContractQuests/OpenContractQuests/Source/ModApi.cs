using System;
using HarmonyLib;

namespace OCQ
{
    public sealed class ModApi : IModApi
    {
        public const string Version = "0.5.0";

        public void InitMod(Mod modInstance)
        {
            try
            {
                Settings.Load(modInstance?.Path);
                new Harmony("com.ocq.opencontractquests").PatchAll();
                ModEvents.GameStartDone.RegisterHandler((ref ModEvents.SGameStartDoneData _) => { Contracts.ApplyPrices(); ClaimStore.Load(); });
                ModEvents.WorldShuttingDown.RegisterHandler((ref ModEvents.SWorldShuttingDownData _) => ClaimStore.Unload());
                Log.Out($"[OCQ] Open Contract Quests v{Version} active (M2c: contracts start quests)");
            }
            catch (Exception ex)
            {
                Log.Error($"[OCQ] Failed to initialize: {ex}");
            }
        }
    }
}
