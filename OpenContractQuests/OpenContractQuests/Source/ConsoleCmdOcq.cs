using System.Collections.Generic;
using UnityEngine;

namespace OCQ
{
    /// <summary>
    /// Debug command "ocq": describes the POI the player is standing in.
    /// Runs on the server (in single player that is the local game), so it sees the real sleeper state.
    /// </summary>
    public class ConsoleCmdOcq : ConsoleCmdAbstract
    {
        public override string[] getCommands() => new[] { "ocq" };

        public override string getDescription() => "Open Contract Quests: show the POI you are standing in";

        public override string getHelp() =>
            "ocq - name, tier, quest tags and sleeper volume states of the POI you are standing in";

        public override void Execute(List<string> _params, CommandSenderInfo _senderInfo)
        {
            World world = GameManager.Instance.World;
            if (world == null) { Out("No world loaded."); return; }

            EntityPlayer player = null;
            if (_senderInfo.RemoteClientInfo != null)
                player = world.GetEntity(_senderInfo.RemoteClientInfo.entityId) as EntityPlayer;
            else
                player = world.GetPrimaryPlayer();
            if (player == null) { Out("Run this as a player in game."); return; }

            PrefabInstance poi = GameManager.Instance.GetDynamicPrefabDecorator()?.GetPrefabAtPosition(player.position);
            if (poi == null || poi.prefab == null) { Out("You are not inside a POI."); return; }

            Prefab p = poi.prefab;
            Out($"POI: {Localization.Get(poi.location.Name)} ({p.PrefabName}), tier {p.DifficultyTier}");
            Out($"Quest tags: {(p.questTags.IsEmpty ? "(none)" : p.questTags.ToString())}");
            Out($"Position: {poi.boundingBoxPosition}, size {poi.boundingBoxSize}");
            Out("Claim state: wild (claim tracking arrives in M1)");

            List<SleeperVolume> vols = poi.sleeperVolumes;
            int cleared = 0;
            for (int i = 0; i < vols.Count; i++)
                if (vols[i].wasCleared) cleared++;
            Out($"Sleeper volumes loaded: {vols.Count}, cleared {cleared}");
            for (int i = 0; i < vols.Count; i++)
                Out($"  #{i} {vols[i].GetDescription()}");
        }

        // Also written to the game log, so test results can be read from the log file afterwards.
        static void Out(string s)
        {
            SingletonMonoBehaviour<SdtdConsole>.Instance.Output("[OCQ] " + s);
            Log.Out("[OCQ] ocq: " + s);
        }
    }
}
