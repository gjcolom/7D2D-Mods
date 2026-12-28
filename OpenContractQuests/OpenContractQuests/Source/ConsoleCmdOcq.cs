using System.Collections.Generic;
using UnityEngine;

namespace OCQ
{
    /// <summary>
    /// Debug command "ocq". Runs on the server (in single player that is the local game),
    /// so it sees the real sleeper state and the claimed-POI list.
    /// </summary>
    public class ConsoleCmdOcq : ConsoleCmdAbstract
    {
        public override string[] getCommands() => new[] { "ocq" };

        public override string getDescription() => "Open Contract Quests: show or set the claim state of POIs";

        public override string getHelp() =>
            "ocq        - the POI you are standing in: name, tier, quest tags, claim state, sleeper volumes\n" +
            "ocq list   - all claimed and contested POIs\n" +
            "ocq claim  - (testing) mark the POI you stand in as claimed\n" +
            "ocq wild   - (testing) make the POI you stand in wild\n" +
            "ocq failed - (testing) mark the POI you stand in as failed (normal timer)\n" +
            "ocq contested - (testing) mark the POI you stand in as contested (with nobody on it: stuck in progress)\n" +
            "ocq expire - (testing) a failed POI's timer runs out now; the next check turns it wild\n" +
            "ocq stock  - contracts in the nearest trader's stock, with their stamps\n" +
            "ocq restock - (testing) make the nearest trader restock the next time it is opened";

        public override void Execute(List<string> _params, CommandSenderInfo _senderInfo)
        {
            World world = GameManager.Instance.World;
            if (world == null) { Out("No world loaded."); return; }
            if (!ClaimStore.Loaded) { Out("The claimed-POI list is not loaded (not the server?)."); return; }

            string sub = _params.Count > 0 ? _params[0].ToLowerInvariant() : "";
            if (sub == "list")
            {
                Out($"Claimed/contested POIs: {ClaimStore.Count}");
                foreach (string line in ClaimStore.Describe()) Out("  " + line);
                return;
            }

            EntityPlayer player = _senderInfo.RemoteClientInfo != null
                ? world.GetEntity(_senderInfo.RemoteClientInfo.entityId) as EntityPlayer
                : world.GetPrimaryPlayer();
            if (player == null) { Out("Run this as a player in game."); return; }

            if (sub == "stock" || sub == "restock") { TraderCmd(sub, player, world); return; }

            PrefabInstance found = GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabAtPosition(player.position);
            PrefabInstance poi = ClaimStore.Owner(found);
            if (poi == null || poi.prefab == null) { Out("You are not inside a POI."); return; }
            if (found != poi) Out($"Standing on part {found.prefab.PrefabName}, which belongs to {poi.prefab.PrefabName}.");

            switch (sub)
            {
                case "claim": ClaimStore.Set(poi, PoiState.Claimed, "console 'ocq claim'"); break;
                case "wild": ClaimStore.Set(poi, PoiState.Wild, "console 'ocq wild'"); break;
                case "failed": ClaimStore.Set(poi, PoiState.Failed, "console 'ocq failed'"); break;
                case "contested": ClaimStore.Set(poi, PoiState.Contested, "console 'ocq contested'"); break;
                case "expire":
                    Out(ClaimStore.ExpireNow(poi) ? "Failure time set to now." : "This POI is not failed.");
                    break;
                case "": break;
                default: Out(getHelp()); return;
            }

            Prefab p = poi.prefab;
            PoiState state = ClaimStore.Get(poi);
            bool kept = Settings.KeepClaimedPOIsClear && ClaimStore.IsProtected(poi);
            Out($"POI: {Localization.Get(poi.location.Name)} ({p.PrefabName}), tier {p.DifficultyTier}");
            Out($"Quest tags: {(p.questTags.IsEmpty ? "(none)" : p.questTags.ToString())}");
            Out($"Position: {poi.boundingBoxPosition}, size {poi.boundingBoxSize}");
            Out($"Claim state: {state}{(ClaimStore.IsProtected(poi) && !Settings.KeepClaimedPOIsClear ? " (KeepClaimedPOIsClear is off: vanilla respawns)" : "")}");

            LootReadout(poi, world, ClaimStore.IsProtected(poi));

            List<SleeperVolume> vols = poi.sleeperVolumes;
            int cleared = 0;
            for (int i = 0; i < vols.Count; i++)
                if (vols[i].wasCleared) cleared++;
            Out($"Sleeper volumes loaded: {vols.Count}, cleared {cleared}");
            for (int i = 0; i < vols.Count; i++)
                Out($"  #{i} {Respawn(vols[i], world, kept)} | {vols[i].GetDescription()}");
        }

        /// <summary>Emptied loot containers in the POI's loaded chunks, and how many are past Loot Respawn Days.</summary>
        static void LootReadout(PrefabInstance poi, World world, bool claimed)
        {
            Vector3i min = poi.boundingBoxPosition, size = poi.boundingBoxSize;
            int emptied = 0, due = 0;
            for (int cx = World.toChunkXZ(min.x); cx <= World.toChunkXZ(min.x + size.x - 1); cx++)
                for (int cz = World.toChunkXZ(min.z); cz <= World.toChunkXZ(min.z + size.z - 1); cz++)
                {
                    if (!(world.GetChunkSync(cx, cz) is Chunk c)) continue;
                    var list = c.GetTileEntities().list;
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (!(list[i] is TileEntityComposite tec)) continue;
                        TEFeatureStorage st = tec.GetFeature<TEFeatureStorage>();
                        if (st == null || tec.PlayerPlaced || st.itemGrid == null || !st.itemGrid.Touched || st.itemGrid.PlayerOwned || !st.IsEmpty()) continue;
                        Vector3i p = tec.ToWorldPos();
                        if (p.x < min.x || p.y < min.y || p.z < min.z || p.x >= min.x + size.x || p.y >= min.y + size.y || p.z >= min.z + size.z) continue;
                        emptied++;
                        if (Patch_TEFeatureStorage_UpdateTick.RefillDue(st, world)) due++;
                    }
                }
            int days = GamePrefs.GetInt(EnumGamePrefs.LootRespawnDays);
            string rule = days <= 0 ? "Loot Respawn Days is off: nothing refills"
                : claimed && !Settings.RespawnLootInClaimed ? $"claimed: never refill (vanilla would after {days} days)"
                : claimed ? $"claimed, but RespawnLootInClaimed is on: refill after {days} days"
                : $"refill after {days} days, as in vanilla";
            Out($"Emptied loot containers: {emptied}, {due} past the respawn time ({rule})");
        }

        static void TraderCmd(string sub, EntityPlayer player, World world)
        {
            EntityTrader trader = null;
            float best = 30f * 30f;
            foreach (Entity e in world.Entities.list)
            {
                if (!(e is EntityTrader t) || t.TraderData == null) continue;
                float d = (t.position - player.position).sqrMagnitude;
                if (d < best) { best = d; trader = t; }
            }
            if (trader == null) { Out("No trader within 30 m."); return; }

            TraderData data = trader.TraderData;
            Out($"Trader: {trader.LocalizedEntityName} (entity {trader.entityId}) at {Contracts.MapCoords(trader.position)}, " +
                $"quest faction {trader.NPCInfo?.QuestFaction}, your trader tier {player.QuestJournal.GetCurrentFactionTier(trader.NPCInfo?.QuestFaction ?? 0)}");
            if (sub == "restock")
            {
                data.lastInventoryUpdate = 0;
                Out("Restock set: close the trader window if open, then talk to the trader and open the shop.");
                return;
            }
            int n = 0;
            for (int i = 0; i < data.PrimaryInventory.Count; i++)
            {
                ItemValue iv = data.PrimaryInventory[i].Item.itemValue;
                if (!Contracts.IsContract(iv)) continue;
                n++;
                iv.TryGetMetadata(Contracts.MetaTraderId, out int id);
                Out($"  {Localization.Get(iv.ItemClass.GetItemName())} x{data.PrimaryInventory[i].Item.count}, stamped trader entity {id}: {Contracts.IssuedByText(iv)}");
            }
            Out($"Contracts in stock: {n}");
        }

        static string Respawn(SleeperVolume v, World world, bool kept)
        {
            if (!v.wasCleared) return "not cleared";
            if (kept) return "cleared, respawn: never (claimed)";
            if (v.respawnTime == ulong.MaxValue || v.respawnTime >= uint.MaxValue) return "cleared, respawn: never (vanilla)";
            if (world.worldTime >= v.respawnTime) return "cleared, respawn: due on next entry";
            ulong left = v.respawnTime - world.worldTime;
            return $"cleared, respawn in {left / 24000}d {left % 24000 / 1000}h (vanilla timer)";
        }

        // Also written to the game log, so test results can be read from the log file afterwards.
        static void Out(string s)
        {
            SingletonMonoBehaviour<SdtdConsole>.Instance.Output("[OCQ] " + s);
            Log.Out("[OCQ] ocq: " + s);
        }
    }
}
