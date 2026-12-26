using System;
using HarmonyLib;

namespace MCRA
{
    public sealed class ModApi : IModApi
    {
        public const string Version = "1.2.0";

        public void InitMod(Mod modInstance)
        {
            try
            {
                Settings.Load(modInstance?.Path);
                new Harmony("com.mcra.craftedbonuses").PatchAll();
                Log.Out($"[MCRA] Crafted Bonuses v{Version} active: crafted weapons/tools roll bonus attributes (world rule + governing-perk bonuses); skill-page pager counts real rows");
            }
            catch (Exception ex)
            {
                Log.Error($"[MCRA] Failed to initialize: {ex}");
            }
        }
    }
}
