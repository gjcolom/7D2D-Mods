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
        // Toolbelt slot of the contract the request was made with; the offer only opens if it is still held.
        static int requestSlot = -1;

        public static void Request(EntityPlayerLocal player, ContractMode mode)
        {
            requestSlot = player.inventory.holdingItemIdx;
            ItemValue held = player.inventory.holdingItemItemValue;
            if (!Contracts.TryGetContract(held, out ContractKind kind, out ContractType type)) return;

            if (!held.HasMetadata(Contracts.MetaTraderClass))
            {
                Deny(player, Localization.Get("ocqEligUnstamped"));
                return;
            }
            if (PendingJobBlocks(player, mode, kind, type, held)) return;

            if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
                Show(player, mode, kind, type, Evaluate(player, mode, kind, type));
            else
                SingletonMonoBehaviour<ConnectionManager>.Instance.SendToServer(
                    NetPackageManager.GetPackage<NetPackageOcqContractRequest>().Setup(mode, kind, type));
        }

        /// <summary>Server side: the check, plus a log line so tests can be read from the log.</summary>
        public static EligibilityInfo Evaluate(EntityPlayer player, ContractMode mode, ContractKind kind, ContractType type)
        {
            EligibilityInfo info;
            try { info = Eligibility.Check(player, kind, type); }
            catch (Exception ex)
            {
                Log.Error($"[OCQ] Eligibility check failed: {ex}");
                info = new EligibilityInfo { Result = EligibilityResult.NotLoaded };
            }
            string where = info.PoiName == null ? "no location" : $"{info.PoiName} (location tier {info.PoiTier}, mission {Eligibility.QuestId(type, info.PoiTier)})";
            string lockInfo = info.Result == EligibilityResult.Cooldown ? $" until {GameUtils.WorldTimeToString(info.LockedUntil)}" : "";
            if (info.LockDetail != null) lockInfo += $" ({info.LockDetail})";
            Log.Out($"[OCQ] {ModeName(mode, kind)}: {player.EntityName}, {Contracts.Name(kind, type)} contract at {where}: {info.Result}{lockInfo}");
            return info;
        }

        /// <summary>Client side: tell the player. Failures get the denied buzz.</summary>
        public static void Show(EntityPlayerLocal player, ContractMode mode, ContractKind kind, ContractType type, EligibilityInfo info)
        {
            if (player == null) return;
            switch (info.Result)
            {
                case EligibilityResult.Ok:
                    string job = Localization.Get(Contracts.TypeKey(type));
                    string place = Localization.Get(info.PoiName);
                    if (mode == ContractMode.Check)
                        GameManager.ShowTooltip(player, string.Format(Localization.Get("ocqEligOk"), job, place, info.MissionTier));
                    else
                        ContractQuest.Offer(player, kind, type, info, requestSlot);
                    return;
                case EligibilityResult.NeedsReclaim: Deny(player, Localization.Get("ocqEligNeedsReclaim")); return;
                case EligibilityResult.NotClaimed: Deny(player, Localization.Get("ocqEligNotClaimed")); return;
                case EligibilityResult.NotAtLocation: Deny(player, Localization.Get("ocqEligNotAtLocation")); return;
                case EligibilityResult.WrongSite:
                case EligibilityResult.NoJobForTier: Deny(player, Localization.Get("ocqEligWrongSite")); return;
                case EligibilityResult.AlreadyClaimed: Deny(player, Localization.Get("ocqEligClaimed")); return;
                case EligibilityResult.QuestActive: Deny(player, Localization.Get("ocqEligQuestActive")); return;
                case EligibilityResult.Cooldown:
                {
                    // Vanilla's own text and format (ObjectiveRallyPoint): "Quest not available until 14:32."
                    var t = GameUtils.WorldTimeToElements(info.LockedUntil);
                    Deny(player, string.Format(Localization.Get("ttQuestLockedUntil"), $"{t.Hours:00}:{t.Minutes + 1:00}"));
                    return;
                }
                case EligibilityResult.PlayerInside: Deny(player, Localization.Get("ocqEligPlayerInside")); return;
                case EligibilityResult.Bedroll: Deny(player, Localization.Get("ocqEligBedroll")); return;
                case EligibilityResult.LandClaim: Deny(player, Localization.Get("ocqEligLandClaim")); return;
                default: Deny(player, Localization.Get("ocqEligUnavailable")); return;
            }
        }

        /// <summary>
        /// One unfinished job per trader, like vanilla: a quest from the contract's trader that is still in
        /// progress blocks a new contract from that trader. Quests with only the turn-in left don't block, so contracts can
        /// be run back to back and turned in together. Same quests vanilla's job board counts (own, not shared,
        /// not "special"). Checked on the player's machine: it holds the player's up-to-date quest states.
        /// </summary>
        public static bool PendingJobBlocks(EntityPlayerLocal player, ContractMode mode, ContractKind kind, ContractType type, ItemValue held)
        {
            if (!held.TryGetMetadata(Contracts.MetaTraderId, out int traderId)) return false;
            Quest pending = FindPendingJob(player, traderId);
            if (pending == null) return false;
            Log.Out($"[OCQ] {ModeName(mode, kind)}: {player.EntityName}, {Contracts.Name(kind, type)} contract: PendingJob (quest {pending.ID} for trader {traderId} still in progress)");
            Deny(player, string.Format(Localization.Get("ocqPendingJob"), Contracts.TraderName(held)));
            return true;
        }

        static string ModeName(ContractMode mode, ContractKind kind) =>
            mode == ContractMode.Check ? "Check Eligibility" : "Start " + Contracts.KindName(kind);

        public static Quest FindPendingJob(EntityPlayer player, int traderId)
        {
            var quests = player?.QuestJournal?.quests;
            if (quests == null) return null;
            foreach (Quest q in quests)
                if (q.CurrentState == Quest.QuestState.InProgress && q.SharedOwnerID == -1
                    && string.IsNullOrEmpty(q.QuestClass?.QuestType) && q.CheckIsQuestGiver(traderId)
                    && !OnlyTurnInLeft(q))
                    return q;
            return null;
        }

        /// <summary>
        /// The job is done and only the trip back is left. Vanilla keeps a quest InProgress through its last
        /// phase ("return to the trader", "talk to the trader") and only marks it ReadyForTurnIn on arrival,
        /// so the phase's remaining objectives decide.
        /// </summary>
        static bool OnlyTurnInLeft(Quest q)
        {
            bool turnInPhase = false;
            foreach (BaseObjective o in q.Objectives)
            {
                if (o.Phase != q.CurrentPhase) continue;
                if (o is ObjectiveReturnToNPC || o is ObjectiveInteractWithNPC) { turnInPhase = true; continue; }
                if (!o.Optional && !o.Complete && !o.AlwaysComplete) return false;
            }
            return turnInPhase;
        }

        public static void Deny(EntityPlayerLocal player, string text) =>
            GameManager.ShowTooltip(player, text, string.Empty, "ui_denied");
    }
}
