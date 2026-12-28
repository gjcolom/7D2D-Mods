using UnityEngine;

namespace OCQ
{
    public enum PoiEventKind : byte
    {
        ClearedByMission = 0,    // a clear-type mission finished its objectives (phase-4 UnlockPOI action)
        CompletedWithoutClear = 1, // a non-clearing mission (vanilla Fetch) finished its objectives there
        MissionFailed = 2,       // a clear-type mission there failed or was abandoned
        NonClearFailed = 3,      // a non-clearing mission (vanilla Fetch) there failed or was abandoned
    }

    /// <summary>
    /// Quest logic runs on the owning player's machine. It reports POI events here;
    /// on the server they are applied directly, on a client they are sent to the server.
    /// </summary>
    public static class PoiEvents
    {
        // A client must be this close to the POI for a "cleared" report to count (the clearing objectives keep you inside).
        const float MaxReportDistance = 200f;

        public static void Report(PoiEventKind kind, Vector3 questPoiPos, EntityPlayer reporter)
        {
            if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
                Apply(kind, questPoiPos, reporter);
            else
                SingletonMonoBehaviour<ConnectionManager>.Instance.SendToServer(
                    NetPackageManager.GetPackage<NetPackageOcqPoiEvent>().Setup(kind, questPoiPos));
        }

        /// <summary>Server only.</summary>
        public static void Apply(PoiEventKind kind, Vector3 questPoiPos, EntityPlayer reporter)
        {
            if (!ClaimStore.Loaded) return;
            PrefabInstance poi = FindPoi(questPoiPos);
            if (poi == null)
            {
                if (Settings.Log) Log.Out($"[OCQ] {kind} at {questPoiPos}: no POI there, ignored");
                return;
            }
            PoiState state = ClaimStore.Get(poi);
            string who = reporter != null ? reporter.EntityName : "?";
            switch (kind)
            {
                case PoiEventKind.ClearedByMission:
                    if (reporter != null && !IsNear(reporter, poi))
                    {
                        Log.Warning($"[OCQ] Ignored 'cleared' report for {poi.prefab?.PrefabName} from {who}: too far from the POI");
                        return;
                    }
                    ClaimStore.Set(poi, PoiState.Claimed, $"mission cleared it, reported by {who}");
                    break;
                case PoiEventKind.CompletedWithoutClear:
                    if (state != PoiState.Wild)
                        ClaimStore.Set(poi, PoiState.Wild, $"a non-clearing mission (Fetch) completed there, reported by {who}");
                    break;
                case PoiEventKind.MissionFailed:
                case PoiEventKind.NonClearFailed:
                    // Only after the mission's rally point reset the POI (Contested).
                    if (state != PoiState.Contested) return;
                    // Party: the POI fails only when the last member still on the mission fails.
                    // Vanilla's quest lock lists everyone on it; the reporter's copy removes itself right after this.
                    if (OthersStillOnIt(poi, reporter))
                    {
                        Log.Out($"[OCQ] {poi.prefab?.PrefabName} : {who}'s mission ended, others are still on it; no change");
                        return;
                    }
                    if (kind == PoiEventKind.MissionFailed)
                        ClaimStore.Set(poi, PoiState.Failed, $"the clear-type mission that reset it failed or was abandoned, reported by {who}");
                    else
                        ClaimStore.Set(poi, PoiState.Wild, $"the Fetch mission that reset it failed or was abandoned, reported by {who}");
                    break;
            }
        }

        static bool OthersStillOnIt(PrefabInstance poi, EntityPlayer reporter)
        {
            QuestLockInstance l = poi.lockInstance;
            if (l == null || !l.IsLocked) return false;
            foreach (int id in l.LockedByEntities)
                if (reporter == null || id != reporter.entityId) return true;
            return false;
        }

        /// <summary>Same lookup vanilla uses for a quest's POI position (QuestEventManager.CheckForPOILockouts).</summary>
        public static PrefabInstance FindPoi(Vector3 questPoiPos)
        {
            return ClaimStore.Owner(GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabFromWorldPos((int)questPoiPos.x, (int)questPoiPos.z));
        }

        static bool IsNear(EntityPlayer p, PrefabInstance poi)
        {
            Vector3 min = poi.boundingBoxPosition.ToVector3();
            Vector3 max = (poi.boundingBoxPosition + poi.boundingBoxSize).ToVector3();
            Vector3 pos = p.position;
            float dx = Mathf.Max(0f, Mathf.Max(min.x - pos.x, pos.x - max.x));
            float dz = Mathf.Max(0f, Mathf.Max(min.z - pos.z, pos.z - max.z));
            return dx * dx + dz * dz <= MaxReportDistance * MaxReportDistance;
        }
    }
}
