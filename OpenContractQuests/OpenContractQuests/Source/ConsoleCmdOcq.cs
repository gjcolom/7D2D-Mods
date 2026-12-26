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
            "ocq wild   - (testing) make the POI you stand in wild";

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

            PrefabInstance poi = GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabAtPosition(player.position);
            if (poi == null || poi.prefab == null) { Out("You are not inside a POI."); return; }

            switch (sub)
            {
                case "claim": ClaimStore.Set(poi, PoiState.Claimed, "console 'ocq claim'"); break;
                case "wild": ClaimStore.Set(poi, PoiState.Wild, "console 'ocq wild'"); break;
                case "": break;
                default: Out(getHelp()); return;
            }

            Prefab p = poi.prefab;
            PoiState state = ClaimStore.Get(poi);
            bool kept = Settings.KeepClaimedPOIsClear && state != PoiState.Wild;
            Out($"POI: {Localization.Get(poi.location.Name)} ({p.PrefabName}), tier {p.DifficultyTier}");
            Out($"Quest tags: {(p.questTags.IsEmpty ? "(none)" : p.questTags.ToString())}");
            Out($"Position: {poi.boundingBoxPosition}, size {poi.boundingBoxSize}");
            Out($"Claim state: {state}{(state != PoiState.Wild && !Settings.KeepClaimedPOIsClear ? " (KeepClaimedPOIsClear is off: vanilla respawns)" : "")}");

            List<SleeperVolume> vols = poi.sleeperVolumes;
            int cleared = 0;
            for (int i = 0; i < vols.Count; i++)
                if (vols[i].wasCleared) cleared++;
            Out($"Sleeper volumes loaded: {vols.Count}, cleared {cleared}");
            for (int i = 0; i < vols.Count; i++)
                Out($"  #{i} {Respawn(vols[i], world, kept)} | {vols[i].GetDescription()}");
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
