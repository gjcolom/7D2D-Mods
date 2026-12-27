using System;

namespace OCQ
{
    public enum ContractMode : byte { Check, Start }

    /// <summary>
    /// The player picked "Start Claim" or "Check Eligibility" on the wheel.
    /// Client: sends the request to the server. Server: runs the check and sends the result back.
    /// In single player (and for the host) it all happens locally.
    /// </summary>
    public static class ContractUse
    {
        public static void Request(EntityPlayerLocal player, ContractMode mode)
        {
            ItemValue held = player.inventory.holdingItemItemValue;
            if (!Contracts.TryGetType(held, out ContractType type)) return;

            if (!held.HasMetadata(Contracts.MetaTraderClass))
            {
                Deny(player, Localization.Get("ocqEligUnstamped"));
                return;
            }

            if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
                Show(player, mode, type, Evaluate(player, mode, type));
            else
                SingletonMonoBehaviour<ConnectionManager>.Instance.SendToServer(
                    NetPackageManager.GetPackage<NetPackageOcqContractRequest>().Setup(mode, type));
        }

        /// <summary>Server side: the check, plus a log line so tests can be read from the log.</summary>
        public static EligibilityInfo Evaluate(EntityPlayer player, ContractMode mode, ContractType type)
        {
            EligibilityInfo info;
            try { info = Eligibility.Check(player, type); }
            catch (Exception ex)
            {
                Log.Error($"[OCQ] Eligibility check failed: {ex}");
                info = new EligibilityInfo { Result = EligibilityResult.NotLoaded };
            }
            string where = info.PoiName == null ? "no location" : $"{info.PoiName} (location tier {info.PoiTier}, mission {Eligibility.QuestId(type, info.PoiTier)})";
            Log.Out($"[OCQ] {(mode == ContractMode.Start ? "Start Claim" : "Check Eligibility")}: {player.EntityName}, {Contracts.TypeName(type)} contract at {where}: {info.Result}");
            return info;
        }

        /// <summary>Client side: tell the player. Failures get the denied buzz.</summary>
        public static void Show(EntityPlayerLocal player, ContractMode mode, ContractType type, EligibilityInfo info)
        {
            if (player == null) return;
            switch (info.Result)
            {
                case EligibilityResult.Ok:
                    string job = Localization.Get(Contracts.TypeKey(type));
                    string place = Localization.Get(info.PoiName);
                    if (mode == ContractMode.Check)
                        GameManager.ShowTooltip(player, string.Format(Localization.Get("ocqEligOk"), job, place, info.MissionTier));
                    else // M2b: the mission itself arrives in M2c
                        GameManager.ShowTooltip(player, string.Format(Localization.Get("ocqStartNotYet"), job, place, info.MissionTier));
                    return;
                case EligibilityResult.NotAtLocation: Deny(player, Localization.Get("ocqEligNotAtLocation")); return;
                case EligibilityResult.WrongSite:
                case EligibilityResult.NoJobForTier: Deny(player, Localization.Get("ocqEligWrongSite")); return;
                case EligibilityResult.AlreadyClaimed: Deny(player, Localization.Get("ocqEligClaimed")); return;
                case EligibilityResult.QuestActive: Deny(player, Localization.Get("ocqEligQuestActive")); return;
                case EligibilityResult.PlayerInside: Deny(player, Localization.Get("ocqEligPlayerInside")); return;
                case EligibilityResult.Bedroll: Deny(player, Localization.Get("ocqEligBedroll")); return;
                case EligibilityResult.LandClaim: Deny(player, Localization.Get("ocqEligLandClaim")); return;
                default: Deny(player, Localization.Get("ocqEligUnavailable")); return;
            }
        }

        static void Deny(EntityPlayerLocal player, string text) =>
            GameManager.ShowTooltip(player, text, string.Empty, "ui_denied");
    }
}
