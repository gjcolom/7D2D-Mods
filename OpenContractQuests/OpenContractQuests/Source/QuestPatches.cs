using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace OCQ
{
    /// <summary>
    /// Phase-4 "UnlockPOI" action: runs once every objective of the mission is done (unlike Quest.CloseQuest,
    /// which also unlocks the POI when a mission fails). Runs on the quest owner's machine.
    /// Clear-type missions (Clear, Fetch/Clear, Infested, Restore Power) claim the POI;
    /// other missions that reset the POI (vanilla Fetch) make a claimed POI wild.
    /// </summary>
    [HarmonyPatch(typeof(QuestActionUnlockPOI), nameof(QuestActionUnlockPOI.PerformAction))]
    static class Patch_QuestActionUnlockPOI_PerformAction
    {
        static void Postfix(Quest ownerQuest)
        {
            if (ownerQuest == null || !ownerQuest.GetPositionData(out Vector3 pos, Quest.PositionDataTypes.POIPosition)) return;
            EntityPlayer player = ownerQuest.OwnerJournal?.OwnerPlayer;
            bool clearType = ownerQuest.QuestTags.Test_AnySet(QuestEventManager.clearTag);
            if (Settings.Log) Log.Out($"[OCQ] UnlockPOI action: quest {ownerQuest.ID}, clear-type {clearType}, POI {pos}");
            PoiEvents.Report(clearType ? PoiEventKind.ClearedByMission : PoiEventKind.CompletedWithoutClear, pos, player);
        }
    }

    /// <summary>A mission failed or was abandoned. Only matters if its rally point had reset the POI (Contested).</summary>
    [HarmonyPatch(typeof(Quest), nameof(Quest.CloseQuest))]
    static class Patch_Quest_CloseQuest
    {
        static void Prefix(Quest __instance, Quest.QuestState finalState)
        {
            if (finalState != Quest.QuestState.Failed && finalState != Quest.QuestState.Cancelled) return;
            if (__instance?.OwnerJournal == null) return;
            if (!__instance.GetPositionData(out Vector3 pos, Quest.PositionDataTypes.POIPosition)) return;
            if (Settings.Log) Log.Out($"[OCQ] Quest {__instance.ID} ended as {finalState}, POI {pos}");
            bool clearType = __instance.QuestTags.Test_AnySet(QuestEventManager.clearTag);
            PoiEvents.Report(clearType ? PoiEventKind.MissionFailed : PoiEventKind.NonClearFailed, pos, __instance.OwnerJournal.OwnerPlayer);
        }
    }

    /// <summary>
    /// Server: a mission's rally point was activated and its POI is about to be reset.
    /// Contested until the mission clears it (Claimed) or fails (clear-type: Failed; Fetch: Wild):
    /// any mission on a claimed POI, and clear-type missions on wild or failed POIs.
    /// </summary>
    [HarmonyPatch(typeof(QuestEventManager), nameof(QuestEventManager.QuestLockPOI))]
    static class Patch_QuestEventManager_QuestLockPOI
    {
        static void Prefix(Vector3 prefabPos, FastTags<TagGroup.Global> questTags)
        {
            if (!ClaimStore.Loaded) return;
            List<PrefabInstance> pois = GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabsFromWorldPosInside(prefabPos, questTags);
            if (pois == null) return;
            bool clearType = questTags.Test_AnySet(QuestEventManager.clearTag);
            // Only the mission's own location: the one with the quest's tag whose box holds the mission's position
            // (vanilla's GetPrefabsFromWorldPosInside rule). The rest of the list is what the rally point resets with it:
            // attached parts share its state through ClaimStore.Owner; other overlapping locations keep their own.
            foreach (PrefabInstance poi in pois)
            {
                if (poi?.prefab == null || ClaimStore.IsPart(poi) || !poi.prefab.GetQuestTag(questTags) || !Contains(poi, prefabPos)) continue;
                PoiState s = ClaimStore.Get(poi);
                if (s == PoiState.Claimed || (clearType && (s == PoiState.Wild || s == PoiState.Failed)))
                    ClaimStore.Set(poi, PoiState.Contested, "a mission's rally point reset it");
            }
        }

        static bool Contains(PrefabInstance poi, Vector3 pos)
        {
            Vector3 pad = GameManager.Instance.GetDynamicPrefabDecorator().boundsPad;
            var b = new Bounds();
            b.SetMinMax(poi.boundingBoxPosition, poi.boundingBoxPosition + poi.boundingBoxSize - pad);
            return b.Contains(pos + pad);
        }
    }
}
