using UnityEngine;

namespace OCQ
{
    public enum PoiEventKind : byte
    {
        ClearedByMission = 0,    // a clear-type mission finished its objectives (phase-4 UnlockPOI action)
        CompletedWithoutClear = 1, // a non-clearing mission (vanilla Fetch) finished its objectives there
        MissionFailed = 2,       // a mission there failed or was abandoned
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
                    if (state == PoiState.Contested)
                        ClaimStore.Set(poi, PoiState.Wild, $"the mission that reset it failed or was abandoned, reported by {who}");
                    break;
            }
        }

        /// <summary>Same lookup vanilla uses for a quest's POI position (QuestEventManager.CheckForPOILockouts).</summary>
        public static PrefabInstance FindPoi(Vector3 questPoiPos)
        {
            return GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabFromWorldPos((int)questPoiPos.x, (int)questPoiPos.z);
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
