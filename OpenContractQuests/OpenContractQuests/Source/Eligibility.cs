using UnityEngine;

namespace OCQ
{
    public enum EligibilityResult : byte
    {
        Ok,
        NotLoaded,        // server's claim list not loaded (should not happen in a running game)
        NotAtLocation,    // not standing inside a POI
        WrongSite,        // tier 0, no sleepers, or the POI doesn't take this mission type
        NoJobForTier,     // no vanilla quest of this type at this tier (e.g. tier 1 Fetch/Clear until M2c adds it)
        AlreadyClaimed,   // Claim on a claimed or contested POI
        QuestActive,      // vanilla quest lock: someone is running a mission there
        PlayerInside,     // another player (not in your party) is inside
        Bedroll,
        LandClaim,
    }

    public struct EligibilityInfo
    {
        public EligibilityResult Result;
        public string PoiName;   // prefab name; clients localize it
        public int PoiTier;
        public int MissionTier;
    }

    /// <summary>
    /// Can this contract start a mission at the POI the player stands in? Runs on the server.
    /// Uses vanilla's own rules where they exist: the quest's tags (built the way the trader builds them),
    /// ValidPrefabForQuest's sleeper requirement, and CheckForPOILockouts (quest lock, player inside,
    /// bedroll or land claim too close).
    /// </summary>
    public static class Eligibility
    {
        public static EligibilityInfo Check(EntityPlayer player, ContractType type)
        {
            var info = new EligibilityInfo();
            if (!ClaimStore.Loaded) { info.Result = EligibilityResult.NotLoaded; return info; }

            PrefabInstance poi = GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabAtPosition(player.position);
            if (poi == null || poi.prefab == null) { info.Result = EligibilityResult.NotAtLocation; return info; }

            info.PoiName = poi.prefab.PrefabName;
            info.PoiTier = poi.prefab.DifficultyTier;
            info.MissionTier = MissionTier(type, info.PoiTier);

            if (info.PoiTier < 1 || info.PoiTier > 5 || !poi.prefab.SleeperVolumeList.AnyUsedEntry)
            { info.Result = EligibilityResult.WrongSite; return info; }

            QuestClass qc = QuestClass.GetQuest(QuestId(type, info.PoiTier));
            if (qc == null) { info.Result = EligibilityResult.NoJobForTier; return info; }

            Quest q = qc.CreateQuest();
            q.SetupTags();
            if (!poi.prefab.GetQuestTag(q.QuestTags)) { info.Result = EligibilityResult.WrongSite; return info; }

            if (ClaimStore.Get(poi) != PoiState.Wild) { info.Result = EligibilityResult.AlreadyClaimed; return info; }

            var pos2 = new Vector2(poi.boundingBoxPosition.x, poi.boundingBoxPosition.z);
            switch (QuestEventManager.Current.CheckForPOILockouts(player.entityId, pos2, out ulong _))
            {
                case QuestEventManager.POILockoutReasonTypes.QuestLock: info.Result = EligibilityResult.QuestActive; return info;
                case QuestEventManager.POILockoutReasonTypes.PlayerInside: info.Result = EligibilityResult.PlayerInside; return info;
                case QuestEventManager.POILockoutReasonTypes.Bedroll: info.Result = EligibilityResult.Bedroll; return info;
                case QuestEventManager.POILockoutReasonTypes.LandClaim: info.Result = EligibilityResult.LandClaim; return info;
            }

            info.Result = EligibilityResult.Ok;
            return info;
        }

        /// <summary>Infested missions run one tier above the POI (vanilla: tierN_clear_infested uses tier N-1 POIs).</summary>
        public static int MissionTier(ContractType type, int poiTier) => type == ContractType.Infested ? poiTier + 1 : poiTier;

        public static string QuestId(ContractType type, int poiTier)
        {
            int t = MissionTier(type, poiTier);
            switch (type)
            {
                case ContractType.Clear: return $"tier{t}_clear";
                case ContractType.FetchClear: return $"tier{t}_fetch_clear";
                case ContractType.Infested: return $"tier{t}_clear_infested";
                default: return $"tier{t}_restore_power";
            }
        }
    }
}
