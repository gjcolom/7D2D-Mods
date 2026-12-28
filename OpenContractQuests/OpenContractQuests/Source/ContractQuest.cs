using System;
using HarmonyLib;
using UnityEngine;

namespace OCQ
{
    /// <summary>
    /// Start Claim passed the server check: build the vanilla quest for that tier with the POI preset and the
    /// selling trader as quest giver, and show vanilla's quest offer window. Accept uses up the contract
    /// (vanilla's item-offer behavior), Decline keeps it. Runs on the player's machine.
    /// </summary>
    public static class ContractQuest
    {
        // Quest variable holding the selling trader's entity id. The offer window sets QuestGiverID to -1 for
        // item offers (passing a giver would make it play the giver's voice through a trader dialog that isn't
        // open), so the patch on QuestJournal.AddQuest restores it from here. Clone() copies quest variables.
        public const string VarGiverId = "ocqGiverId";

        public static void Offer(EntityPlayerLocal player, ContractKind kind, ContractType type, EligibilityInfo info, int slot)
        {
            // The contract must still be the held item it was when the request went out.
            ItemValue held = player.inventory.holdingItemItemValue;
            if (player.inventory.holdingItemIdx != slot || !Contracts.TryGetContract(held, out ContractKind heldKind, out ContractType heldType) || heldKind != kind || heldType != type)
                return;
            if (!held.TryGetMetadata(Contracts.MetaTraderId, out int traderId) || !Contracts.TryGetTraderPos(held, out Vector3 traderPos))
            {
                ContractUse.Deny(player, Localization.Get("ocqEligUnstamped"));
                return;
            }
            // Re-checked here: a job may have been accepted while the server was answering.
            if (ContractUse.PendingJobBlocks(player, ContractMode.Start, kind, type, held)) return;
            held.TryGetMetadata(Contracts.MetaFaction, out int faction);

            string questId = Eligibility.QuestId(type, info.PoiTier);
            QuestClass qc = QuestClass.GetQuest(questId);
            if (qc == null) { Log.Warning($"[OCQ] Quest {questId} not found"); return; }

            // Same steps as EntityTrader.PopulateQuestList, with the POI preset instead of a random pick.
            Quest q = qc.CreateQuest();
            q.QuestGiverID = traderId;
            q.QuestFaction = (byte)(faction > 0 ? faction : q.QuestFaction);
            q.SetPositionData(Quest.PositionDataTypes.QuestGiver, traderPos);
            TraderArea area = GameManager.Instance.World.GetTraderAreaAt(new Vector3i(traderPos));
            q.SetPositionData(Quest.PositionDataTypes.TraderPosition, area != null ? (Vector3)area.Position : traderPos);
            q.SetPositionData(Quest.PositionDataTypes.POIPosition, info.PoiPos.ToVector3());
            q.SetPositionData(Quest.PositionDataTypes.POISize, info.PoiSize.ToVector3());
            q.DataVariables["POIName"] = Localization.Get(info.PoiName);
            q.DataVariables["POINameKey"] = info.PoiName;
            q.DataVariables[VarGiverId] = traderId.ToString();
            q.QuestPrefab = ClaimStore.Owner(GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabFromWorldPos(info.PoiPos.x, info.PoiPos.z));
            q.SetupTags();
            if (!q.SetupPosition(null, player))
            {
                Log.Warning($"[OCQ] Quest {questId}: could not set its position at {info.PoiName}");
                return;
            }

            XUiC_ItemStack slotControl = null;
            XUiC_Toolbelt toolbelt = LocalPlayerUI.GetUIForPlayer(player)?.xui.FindWindowGroupByName("toolbelt")?.GetChildByType<XUiC_Toolbelt>();
            if (toolbelt == null || !toolbelt.TryGetSlotControl(slot, out slotControl) || slotControl == null)
            {
                Log.Warning("[OCQ] Could not find the contract's toolbelt slot");
                return;
            }
            XUiC_QuestOfferWindow window = XUiC_QuestOfferWindow.OpenQuestOfferWindow(LocalPlayerUI.GetUIForPlayer(player).xui, q);
            window.ItemStackController = slotControl;
            slotControl.QuestLock = true;
        }
    }

    /// <summary>Gives an accepted contract quest its selling trader back as quest giver (see ContractQuest.VarGiverId).</summary>
    [HarmonyPatch(typeof(QuestJournal), nameof(QuestJournal.AddQuest))]
    static class Patch_QuestJournal_AddQuest
    {
        static void Prefix(QuestJournal __instance, Quest q)
        {
            if (q?.DataVariables == null || !q.DataVariables.TryGetValue(ContractQuest.VarGiverId, out string s) || !int.TryParse(s, out int id)) return;
            q.QuestGiverID = id;
            q.DataVariables.TryGetValue("POINameKey", out string poi);
            Log.Out($"[OCQ] Contract quest accepted: {q.ID} at {poi}, quest giver entity {id}, player {__instance.OwnerPlayer?.EntityName}");
            if (__instance.OwnerPlayer is EntityPlayerLocal) LocationMarkers.Clear("contract quest accepted");
        }
    }
}
