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
        AlreadyClaimed,   // Claim on a claimed POI
        NeedsReclaim,     // Claim on a failed POI, or a contested one nobody is on (a Reclaim works there)
        QuestActive,      // vanilla quest lock: someone is running a mission there
        Cooldown,         // vanilla quest lock: a mission there just ended (2 in-game hours)
        PlayerInside,     // another player (not in your party) is inside
        Bedroll,
        LandClaim,
        NotClaimed,       // Reclaim on a wild location (a Claim contract works there)
    }

    public struct EligibilityInfo
    {
        public EligibilityResult Result;
        public string PoiName;   // prefab name; clients localize it
        public int PoiTier;
        public int MissionTier;
        public Vector3i PoiPos;  // bounding box: the quest's POIPosition / POISize
        public Vector3i PoiSize;
        public ulong LockedUntil; // Cooldown: world time when new missions are allowed again
        public string LockDetail; // server log only, not sent: who holds vanilla's quest lock
    }

    /// <summary>
    /// Can this contract start a mission at the POI the player stands in? Runs on the server.
    /// Uses vanilla's own rules where they exist: the quest's tags (built the way the trader builds them),
    /// ValidPrefabForQuest's sleeper requirement, and CheckForPOILockouts (quest lock, player inside,
    /// bedroll or land claim too close).
    /// </summary>
    public static class Eligibility
    {
        public static EligibilityInfo Check(EntityPlayer player, ContractKind kind, ContractType type)
        {
            var info = new EligibilityInfo();
            if (!ClaimStore.Loaded) { info.Result = EligibilityResult.NotLoaded; return info; }

            PrefabInstance poi = GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabAtPosition(player.position);
            poi = ClaimStore.Owner(poi); // standing on an attached part (driveway, sign, field) counts as its location
            if (poi == null || poi.prefab == null) { info.Result = EligibilityResult.NotAtLocation; return info; }
            return CheckPoi(player, poi, kind, type);
        }

        /// <summary>
        /// The same check for a given POI, wherever the player is (Show Locations). "Another player inside"
        /// is a snapshot; Start checks again on the spot.
        /// </summary>
        public static EligibilityInfo CheckPoi(EntityPlayer player, PrefabInstance poi, ContractKind kind, ContractType type)
        {
            var info = new EligibilityInfo();
            if (!ClaimStore.Loaded) { info.Result = EligibilityResult.NotLoaded; return info; }
            if (poi?.prefab == null) { info.Result = EligibilityResult.NotAtLocation; return info; }

            info.PoiName = poi.prefab.PrefabName;
            info.PoiPos = poi.boundingBoxPosition;
            info.PoiSize = poi.boundingBoxSize;
            info.PoiTier = poi.prefab.DifficultyTier;
            info.MissionTier = MissionTier(type, info.PoiTier);

            if (info.PoiTier < 1 || info.PoiTier > 5 || !poi.prefab.SleeperVolumeList.AnyUsedEntry)
            { info.Result = EligibilityResult.WrongSite; return info; }

            QuestClass qc = QuestClass.GetQuest(QuestId(type, info.PoiTier));
            if (qc == null) { info.Result = EligibilityResult.NoJobForTier; return info; }

            Quest q = qc.CreateQuest();
            q.SetupTags();
            if (!poi.prefab.GetQuestTag(q.QuestTags)) { info.Result = EligibilityResult.WrongSite; return info; }

            // Message priority (DESIGN.md): what can never change comes first (tier 0, no sleepers, wrong mission type,
            // above); then the claim state, which a bedroll or land-claim message must not hide (removing those
            // wouldn't make a claimed location claimable); then the temporary reasons, so the player is never told
            // to come back later in vain.
            PoiState state = ClaimStore.Get(poi);
            bool jobActive = poi.lockInstance != null && poi.lockInstance.IsLocked; // vanilla: someone is on a mission there
            if (kind == ContractKind.Claim && Settings.ClaimsOnly)
            {
                // ClaimsOnly: a Claim works wherever a Claim or a Reclaim would. Only a mission in progress stops it.
                if (state == PoiState.Contested && jobActive)
                { info.Result = EligibilityResult.QuestActive; info.LockDetail = LockDetail(poi); return info; }
            }
            else if (kind == ContractKind.Claim)
            {
                if (state == PoiState.Claimed) { info.Result = EligibilityResult.AlreadyClaimed; return info; }
                if (state == PoiState.Failed) { info.Result = EligibilityResult.NeedsReclaim; return info; }
                if (state == PoiState.Contested)
                {
                    info.Result = jobActive ? EligibilityResult.QuestActive : EligibilityResult.NeedsReclaim;
                    if (jobActive) info.LockDetail = LockDetail(poi);
                    return info;
                }
            }
            else
            {
                // Reclaim: claimed, failed, or contested with nobody on it (a mission there ended without
                // resolving it). The location must be claimed before a bedroll or land claim matters.
                if (state == PoiState.Wild) { info.Result = EligibilityResult.NotClaimed; return info; }
                if (state == PoiState.Contested && jobActive)
                { info.Result = EligibilityResult.QuestActive; info.LockDetail = LockDetail(poi); return info; }
            }

            // Bedroll or land claim: lasting while it is there. Vanilla checks it last, after the temporary ones.
            switch (poi.CheckForAnyPlayerHome(GameManager.Instance.World))
            {
                case GameUtils.EPlayerHomeType.Bedroll: info.Result = EligibilityResult.Bedroll; return info;
                case GameUtils.EPlayerHomeType.Landclaim: info.Result = EligibilityResult.LandClaim; return info;
            }

            // Temporary: a job in progress, the 2-hour cooldown after one, another player inside.
            var pos2 = new Vector2(poi.boundingBoxPosition.x, poi.boundingBoxPosition.z);
            switch (QuestEventManager.Current.CheckForPOILockouts(player.entityId, pos2, out ulong until))
            {
                case QuestEventManager.POILockoutReasonTypes.QuestLock:
                    // Same split as vanilla's rally point: no end time = people are on it; an end time = cooldown.
                    info.LockedUntil = until;
                    info.LockDetail = LockDetail(poi);
                    info.Result = until == 0 ? EligibilityResult.QuestActive : EligibilityResult.Cooldown;
                    return info;
                case QuestEventManager.POILockoutReasonTypes.PlayerInside: info.Result = EligibilityResult.PlayerInside; return info;
                case QuestEventManager.POILockoutReasonTypes.Bedroll: info.Result = EligibilityResult.Bedroll; return info;
                case QuestEventManager.POILockoutReasonTypes.LandClaim: info.Result = EligibilityResult.LandClaim; return info;
            }

            info.Result = EligibilityResult.Ok;
            return info;
        }

        static string LockDetail(PrefabInstance poi) => poi.lockInstance == null ? null :
            $"lock held by entities [{string.Join(", ", poi.lockInstance.LockedByEntities)}], locked {poi.lockInstance.IsLocked}";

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
