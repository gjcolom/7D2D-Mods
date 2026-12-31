using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace OCQ
{
    public struct SurveyLocation
    {
        public string PoiName; // prefab name (log only)
        public Vector3i Pos;   // bounding box
        public Vector3i Size;
        public PoiState State; // Claimed, Contested or Failed (wild locations are never sent)
    }

    /// <summary>
    /// Action0 of the Claim Survey (items.xml: Class "OCQ.ClaimSurvey, OpenContractQuests").
    /// Hold R: Show All, Hide All, and one on/off toggle per mark type. A quick tap of R (released before the wheel
    /// shows) switches between Show All and Hide All: vanilla's "special action" (-1, or -2 with Shift).
    /// </summary>
    public class ItemActionClaimSurvey : ItemAction
    {
        const int CmdShowAll = 0, CmdHideAll = 1, CmdToggleBase = 10; // CmdToggleBase + (int)PoiState

        public override void ExecuteAction(ItemActionData _actionData, bool _bReleased) { }

        public override bool HasRadial() => true;

        public override void SetupRadial(XUiC_Radial _xuiRadialWindow, EntityPlayerLocal _epl)
        {
            _xuiRadialWindow.ResetRadialEntries();
            _xuiRadialWindow.CreateRadialEntry(CmdShowAll, "ui_game_symbol_map", "UIAtlas", "", Localization.Get("ocqSurveyShowAll"));
            _xuiRadialWindow.CreateRadialEntry(CmdHideAll, "ui_game_symbol_map", new Color(0.45f, 0.45f, 0.45f), "UIAtlas", "", Localization.Get("ocqSurveyHideAll"));
            foreach (PoiState s in SurveyMarkers.Types)
            {
                bool on = SurveyMarkers.IsOn(s);
                _xuiRadialWindow.CreateRadialEntry(CmdToggleBase + (int)s, SurveyMarkers.Sprite(s), SurveyMarkers.WheelColor(s, on), "UIAtlas", "",
                    string.Format(Localization.Get(on ? "ocqSurveyTypeOn" : "ocqSurveyTypeOff"), Localization.Get(SurveyMarkers.TypeKey(s))), on);
            }
            _xuiRadialWindow.SetCommonData(GUI_2.UIUtils.GetButtonIconForAction(_epl.playerInput.Activate), HandleRadial,
                new XUiC_Radial.RadialContextHoldingSlotIndex(_epl.inventory.holdingItemIdx), -1, true,
                XUiC_Radial.RadialValidSameHoldingSlotIndex);
        }

        static void HandleRadial(XUiC_Radial _sender, int _commandIndex, XUiC_Radial.RadialContextAbs _context)
        {
            EntityPlayerLocal player = _sender.xui.playerUI.entityPlayer;
            try
            {
                if (_commandIndex < 0) SurveyMarkers.QuickToggle(player);
                else if (_commandIndex == CmdShowAll) SurveyMarkers.ShowAll(player);
                else if (_commandIndex == CmdHideAll) SurveyMarkers.Hide("Hide All", true);
                else SurveyMarkers.ToggleType(player, (PoiState)(_commandIndex - CmdToggleBase));
            }
            catch (Exception ex)
            {
                Log.Error($"[OCQ] Claim Survey: wheel command {_commandIndex} failed: {ex}");
            }
        }
    }

    /// <summary>Claim Survey, server side: every non-wild location within the survey range (0 = the whole world).</summary>
    public static class SurveyFinder
    {
        // Per player: the last answer's summary, so an unchanged refresh logs one short line.
        static readonly Dictionary<int, string> lastLogged = new Dictionary<int, string>();

        public static List<SurveyLocation> Find(EntityPlayer player)
        {
            var found = new List<SurveyLocation>();
            if (player == null || !ClaimStore.Loaded) return found;
            int range = Settings.SurveyRange;
            var dist = new List<float>();
            foreach (PrefabInstance pi in ClaimStore.NonWildLocations())
            {
                float dx = pi.boundingBoxPosition.x + pi.boundingBoxSize.x * 0.5f - player.position.x;
                float dz = pi.boundingBoxPosition.z + pi.boundingBoxSize.z * 0.5f - player.position.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (range > 0 && d > range) continue;
                PoiState st = ClaimStore.Get(pi); // also turns an expired Failed location wild
                if (st == PoiState.Wild) continue;
                found.Add(new SurveyLocation { PoiName = pi.prefab?.PrefabName ?? pi.name, Pos = pi.boundingBoxPosition, Size = pi.boundingBoxSize, State = st });
                dist.Add(d);
            }

            int c = 0, co = 0, f = 0;
            var list = new StringBuilder();
            for (int i = 0; i < found.Count; i++)
            {
                if (found[i].State == PoiState.Claimed) c++; else if (found[i].State == PoiState.Contested) co++; else f++;
                list.Append(i == 0 ? "" : ", ").Append($"{found[i].PoiName} {found[i].State} ({dist[i]:0} m)");
            }
            string within = range > 0 ? $"within {range} m" : "anywhere (unlimited range)";
            string summary = $"{found.Count} {within}: {c} claimed, {co} contested, {f} failed";
            string detail = list.ToString();
            if (lastLogged.TryGetValue(player.entityId, out string prev) && prev == summary + detail)
                Log.Out($"[OCQ] Claim Survey: {player.EntityName}: {summary} (unchanged)");
            else
                Log.Out($"[OCQ] Claim Survey: {player.EntityName}: {summary}{(found.Count > 0 ? ": " + detail : "")}");
            lastLogged[player.entityId] = summary + detail;
            return found;
        }

        public static void Forget() => lastLogged.Clear();
    }

    /// <summary>
    /// Claim Survey, client side: icon-only marks (map, compass, on screen with live distance) for Claimed,
    /// Contested and Failed locations. They stay up while a Claim Survey is carried and refresh every
    /// RefreshSeconds; cleared by Hide All, when no survey is carried, and on leaving the world.
    /// The per-type toggles last for the session (not saved). Separate from Show Locations.
    /// </summary>
    public static class SurveyMarkers
    {
        public const string ItemName = "ocqClaimSurvey";
        public static readonly PoiState[] Types = { PoiState.Claimed, PoiState.Contested, PoiState.Failed };

        static readonly bool[] on = { true, true, true, true }; // indexed by PoiState; Wild unused
        static readonly List<NavObject> navs = new List<NavObject>();
        static List<SurveyLocation> last = new List<SurveyLocation>();
        static bool active, awaitingFirst;
        static float nextCarryCheck, nextRefresh;

        public static bool IsOn(PoiState s) => on[(int)s];

        public static string NavClass(PoiState s) => s == PoiState.Claimed ? "ocq_survey_claimed" : s == PoiState.Contested ? "ocq_survey_contested" : "ocq_survey_failed";
        public static string Sprite(PoiState s) => s == PoiState.Claimed ? "ocq_flag" : s == PoiState.Contested ? "ui_game_symbol_run_and_gun" : "ui_game_symbol_x";
        public static string TypeKey(PoiState s) => "ocqSurveyType" + s; // ocqSurveyTypeClaimed, ...

        /// <summary>The mark's colour on the wheel, from its nav class (Config/nav_objects.xml); dimmed when off.</summary>
        public static Color WheelColor(PoiState s, bool isOn)
        {
            Color c = Color.white;
            if (NavObjectClass.NavObjectClassList != null)
                foreach (NavObjectClass nc in NavObjectClass.NavObjectClassList)
                    if (nc?.NavObjectClassName == NavClass(s) && nc.MapSettings != null) { c = nc.MapSettings.Color; break; }
            return isOn ? c : new Color(c.r * 0.4f, c.g * 0.4f, c.b * 0.4f, c.a);
        }

        public static void QuickToggle(EntityPlayerLocal player)
        {
            if (active) Hide("quick tap", true);
            else ShowAll(player);
        }

        public static void ShowAll(EntityPlayerLocal player)
        {
            foreach (PoiState s in Types) on[(int)s] = true;
            Request(player, "Show All");
        }

        public static void ToggleType(EntityPlayerLocal player, PoiState s)
        {
            if (s != PoiState.Claimed && s != PoiState.Contested && s != PoiState.Failed) return;
            on[(int)s] = !on[(int)s];
            if (Settings.Log) Log.Out($"[OCQ] Claim Survey: {s} marks {(on[(int)s] ? "on" : "off")} (claimed {on[1]}, contested {on[2]}, failed {on[3]})");
            if (active) Draw(player, false);
            else Request(player, $"{s} turned {(on[(int)s] ? "on" : "off")}");
        }

        /// <summary>Asks the server for the non-wild locations in range (directly when this is the server).</summary>
        static void Request(EntityPlayerLocal player, string why)
        {
            if (player == null) return;
            active = true;
            awaitingFirst = why != null;
            nextRefresh = Time.time + Settings.SurveyRefreshSeconds;
            nextCarryCheck = Time.time + 1f;
            if (Settings.Log && why != null) Log.Out($"[OCQ] Claim Survey: requesting marks ({why})");
            if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
                Receive(player, Settings.SurveyRange, SurveyFinder.Find(player));
            else
                SingletonMonoBehaviour<ConnectionManager>.Instance.SendToServer(NetPackageManager.GetPackage<NetPackageOcqSurveyRequest>());
        }

        /// <summary>The server's answer. Ignored if the marks were hidden while it was on its way.</summary>
        public static void Receive(EntityPlayerLocal player, int range, List<SurveyLocation> found)
        {
            if (player == null || !active) return;
            last = found ?? new List<SurveyLocation>();
            Draw(player, awaitingFirst, range);
            awaitingFirst = false;
        }

        static void Draw(EntityPlayerLocal player, bool tell, int range = -1)
        {
            RemoveNavs();
            int[] shown = new int[4];
            foreach (SurveyLocation l in last)
            {
                if (!on[(int)l.State]) continue;
                Vector3 centre = l.Pos.ToVector3() + l.Size.ToVector3() * 0.5f;
                NavObject nav = NavObjectManager.Instance.RegisterNavObject(NavClass(l.State), centre);
                if (nav == null) continue;
                nav.name = "";                 // icon only: no names (user)
                nav.usingLocalizationId = false;
                navs.Add(nav);
                shown[(int)l.State]++;
            }
            if (Settings.Log)
                Log.Out($"[OCQ] Claim Survey: {navs.Count} marks shown (claimed {shown[1]}, contested {shown[2]}, failed {shown[3]}; " +
                        $"{last.Count} received, types on: claimed {on[1]}, contested {on[2]}, failed {on[3]})");
            if (!tell) return;
            if (range < 0) range = Settings.SurveyRange;
            string within = range > 0 ? string.Format(Localization.Get("ocqSurveyWithin"), LocationMarkers.RangeText(range)) : Localization.Get("ocqSurveyAnywhere");
            GameManager.ShowTooltip(player, navs.Count > 0
                ? string.Format(Localization.Get("ocqSurveyFound"), navs.Count, within)
                : string.Format(Localization.Get("ocqSurveyNone"), within));
        }

        static void RemoveNavs()
        {
            foreach (NavObject nav in navs)
                if (nav != null) NavObjectManager.Instance?.UnRegisterNavObject(nav);
            navs.Clear();
        }

        /// <summary>Removes the marks and stops refreshing. tell: show "Survey marks hidden." to the player.</summary>
        public static void Hide(string reason, bool tell)
        {
            bool was = active;
            RemoveNavs();
            last = new List<SurveyLocation>();
            active = false;
            awaitingFirst = false;
            if (was && reason != null && Settings.Log) Log.Out($"[OCQ] Claim Survey: marks cleared ({reason})");
            if (was && tell)
            {
                EntityPlayerLocal p = GameManager.Instance?.World?.GetPrimaryPlayer();
                if (p != null) GameManager.ShowTooltip(p, Localization.Get("ocqSurveyHidden"));
            }
        }

        /// <summary>Every frame: once a second, clear if no survey is carried; every RefreshSeconds, ask again.</summary>
        public static void Update()
        {
            if (!active) return;
            float now = Time.time;
            if (now >= nextCarryCheck)
            {
                nextCarryCheck = now + 1f;
                EntityPlayerLocal player = GameManager.Instance?.World?.GetPrimaryPlayer();
                if (player == null) { Hide("no player", false); return; }
                ItemValue iv = ItemClass.GetItem(ItemName);
                if (iv == null || iv.IsEmpty() || player.inventory.GetItemCount(iv) + player.bag.GetItemCount(iv) <= 0)
                {
                    Hide("no Claim Survey carried", false);
                    return;
                }
                if (now >= nextRefresh) Request(player, null);
            }
        }
    }

    /// <summary>Client -> server: the Claim Survey marks for this player.</summary>
    public class NetPackageOcqSurveyRequest : NetPackage
    {
        public override NetPackageDirection PackageDirection => NetPackageDirection.ToServer;

        public override void read(PooledBinaryReader _reader) { }

        public override void write(PooledBinaryWriter _writer) { base.write(_writer); }

        public override void ProcessPackage(World _world, GameManager _callbacks)
        {
            if (_world == null || Sender == null) return;
            if (!(_world.GetEntity(Sender.entityId) is EntityPlayer player)) return;
            List<SurveyLocation> found = SurveyFinder.Find(player);
            SingletonMonoBehaviour<ConnectionManager>.Instance.SendPackage(
                NetPackageManager.GetPackage<NetPackageOcqSurveyResult>().Setup(Settings.SurveyRange, found),
                _onlyClientsAttachedToAnEntity: false, player.entityId);
        }
    }

    /// <summary>Server -> client: the non-wild locations in range.</summary>
    public class NetPackageOcqSurveyResult : NetPackage
    {
        int range;
        List<SurveyLocation> found = new List<SurveyLocation>();

        public override NetPackageDirection PackageDirection => NetPackageDirection.ToClient;

        public NetPackageOcqSurveyResult Setup(int _range, List<SurveyLocation> _found) { range = _range; found = _found; return this; }

        public override void read(PooledBinaryReader _reader)
        {
            range = _reader.ReadInt32();
            int n = _reader.ReadInt32();
            found = new List<SurveyLocation>(n);
            for (int i = 0; i < n; i++)
                found.Add(new SurveyLocation
                {
                    PoiName = _reader.ReadString(),
                    Pos = StreamUtils.ReadVector3i(_reader),
                    Size = StreamUtils.ReadVector3i(_reader),
                    State = (PoiState)_reader.ReadByte(),
                });
        }

        public override void write(PooledBinaryWriter _writer)
        {
            base.write(_writer);
            BinaryWriter w = _writer;
            w.Write(range);
            w.Write(found.Count);
            foreach (SurveyLocation l in found)
            {
                w.Write(l.PoiName ?? "");
                StreamUtils.Write(_writer, l.Pos);
                StreamUtils.Write(_writer, l.Size);
                w.Write((byte)l.State);
            }
        }

        public override void ProcessPackage(World _world, GameManager _callbacks)
        {
            SurveyMarkers.Receive(_world?.GetPrimaryPlayer(), range, found);
        }
    }
}
