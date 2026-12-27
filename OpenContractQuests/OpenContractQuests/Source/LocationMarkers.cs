using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace OCQ
{
    public struct FoundLocation
    {
        public string PoiName; // prefab name; clients localize it
        public Vector3i Pos;   // bounding box
        public Vector3i Size;
    }

    /// <summary>
    /// Show Locations, server side: the nearest POIs (up to FindCount, within FindRange of the player) where the
    /// held contract passes the full eligibility check.
    /// </summary>
    public static class LocationFinder
    {
        public static List<FoundLocation> Find(EntityPlayer player, ContractKind kind, ContractType type)
        {
            var found = new List<FoundLocation>();
            DynamicPrefabDecorator deco = GameManager.Instance.GetDynamicPrefabDecorator();
            if (deco == null || player == null) return found;

            // Distance first (cheap), from the player to the POI's centre; the full check only for the nearest.
            float range = Settings.FindRange, r2 = range * range;
            var near = new List<KeyValuePair<float, PrefabInstance>>();
            lock (deco.listsLock)
            {
                foreach (PrefabInstance pi in deco.allPrefabs)
                {
                    if (pi?.prefab == null || pi.prefab.DifficultyTier < 1) continue;
                    float dx = pi.boundingBoxPosition.x + pi.boundingBoxSize.x * 0.5f - player.position.x;
                    float dz = pi.boundingBoxPosition.z + pi.boundingBoxSize.z * 0.5f - player.position.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 <= r2) near.Add(new KeyValuePair<float, PrefabInstance>(d2, pi));
                }
            }
            near.Sort((a, b) => a.Key.CompareTo(b.Key));

            var parts = new List<string>();
            int checkedCount = 0;
            foreach (var kv in near)
            {
                if (found.Count >= Settings.FindCount) break;
                checkedCount++;
                EligibilityInfo info;
                try { info = Eligibility.CheckPoi(player, kv.Value, kind, type); }
                catch (Exception ex) { Log.Error($"[OCQ] Show Locations: check failed at {kv.Value.prefab.PrefabName}: {ex}"); continue; }
                if (info.Result != EligibilityResult.Ok) continue;
                found.Add(new FoundLocation { PoiName = info.PoiName, Pos = info.PoiPos, Size = info.PoiSize });
                parts.Add($"{info.PoiName} ({Mathf.Sqrt(kv.Key):0} m)");
            }
            Log.Out($"[OCQ] Show Locations: {player.EntityName}, {Contracts.Name(kind, type)} contract: {found.Count} within {Settings.FindRange} m " +
                $"({near.Count} locations in range, {checkedCount} checked){(parts.Count > 0 ? ": " + string.Join(", ", parts) : "")}");
            return found;
        }
    }

    /// <summary>
    /// Show Locations, client side: one set of map/compass/on-screen markers at a time, tinted like the contract.
    /// Cleared on Hide, on accepting a contract quest, when the player no longer holds a contract of that kind
    /// and type, and on leaving the world. Markers are local to this player.
    /// </summary>
    public static class LocationMarkers
    {
        public const string NavClass = "ocq_location"; // Config/nav_objects.xml

        static readonly List<NavObject> navs = new List<NavObject>();
        static bool active;
        static ContractKind activeKind;
        static ContractType activeType;
        static float nextCheck;

        public static bool IsShowing(ContractKind kind, ContractType type) => active && kind == activeKind && type == activeType;

        /// <summary>Wheel: Show Locations / Hide Locations.</summary>
        public static void Toggle(EntityPlayerLocal player)
        {
            ItemValue held = player.inventory.holdingItemItemValue;
            if (!Contracts.TryGetContract(held, out ContractKind kind, out ContractType type)) return;
            if (IsShowing(kind, type)) { Clear("hidden"); return; }
            if (!held.HasMetadata(Contracts.MetaTraderClass))
            {
                ContractUse.Deny(player, Localization.Get("ocqEligUnstamped"));
                return;
            }
            if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
                Show(player, kind, type, Settings.FindRange, LocationFinder.Find(player, kind, type));
            else
                SingletonMonoBehaviour<ConnectionManager>.Instance.SendToServer(
                    NetPackageManager.GetPackage<NetPackageOcqFindRequest>().Setup(kind, type));
        }

        public static void Show(EntityPlayerLocal player, ContractKind kind, ContractType type, int range, List<FoundLocation> found)
        {
            if (player == null) return;
            Clear(null);
            string within = RangeText(range);
            if (found.Count == 0)
            {
                ContractUse.Deny(player, string.Format(Localization.Get("ocqFindNone"), within));
                return;
            }
            Color tint = ItemClass.GetItemClass(Contracts.ItemName(kind, type))?.CustomIconTint ?? Color.white;
            string labelKey = (kind == ContractKind.Claim ? "ocqMarkerClaim" : "ocqMarkerReclaim") + type; // e.g. ocqMarkerClaimRestorePower
            foreach (FoundLocation f in found)
            {
                Vector3 centre = f.Pos.ToVector3() + f.Size.ToVector3() * 0.5f;
                NavObject nav = NavObjectManager.Instance.RegisterNavObject(NavClass, centre);
                if (nav == null) continue;
                nav.name = string.Format(Localization.Get(labelKey), Localization.Get(f.PoiName));
                nav.usingLocalizationId = false;
                nav.UseOverrideColor = true;
                nav.UseOverrideFontColor = true;
                nav.OverrideColor = tint;
                navs.Add(nav);
            }
            active = navs.Count > 0;
            activeKind = kind;
            activeType = type;
            nextCheck = Time.time + 1f;
            GameManager.ShowTooltip(player, string.Format(Localization.Get("ocqFindFound"), navs.Count, within));
            if (Settings.Log) Log.Out($"[OCQ] Show Locations: {navs.Count} markers shown ({Contracts.Name(kind, type)})");
        }

        public static void Clear(string reason)
        {
            bool had = navs.Count > 0;
            foreach (NavObject nav in navs)
                if (nav != null) NavObjectManager.Instance?.UnRegisterNavObject(nav);
            navs.Clear();
            active = false;
            if (had && reason != null && Settings.Log) Log.Out($"[OCQ] Show Locations: markers cleared ({reason})");
        }

        /// <summary>Every second while markers are up: clear them if no contract of that kind and type is carried.</summary>
        public static void Update()
        {
            if (!active || Time.time < nextCheck) return;
            nextCheck = Time.time + 1f;
            EntityPlayerLocal player = GameManager.Instance?.World?.GetPrimaryPlayer();
            if (player == null) { Clear("no player"); return; }
            // Any trader's stamp counts: the count compares item types only.
            ItemValue iv = ItemClass.GetItem(Contracts.ItemName(activeKind, activeType));
            if (iv == null || iv.IsEmpty() || player.inventory.GetItemCount(iv) + player.bag.GetItemCount(iv) <= 0)
                Clear("no matching contract carried");
        }

        /// <summary>"1 km", "1.5 km", "800 m".</summary>
        public static string RangeText(int meters) => meters >= 1000
            ? (meters / 1000f).ToString("0.#", CultureInfo.InvariantCulture) + " km"
            : meters + " m";
    }

    /// <summary>Client -> server: Show Locations for the held contract.</summary>
    public class NetPackageOcqFindRequest : NetPackage
    {
        ContractKind kind;
        ContractType type;

        public override NetPackageDirection PackageDirection => NetPackageDirection.ToServer;

        public NetPackageOcqFindRequest Setup(ContractKind _kind, ContractType _type) { kind = _kind; type = _type; return this; }

        public override void read(PooledBinaryReader _reader)
        {
            kind = (ContractKind)_reader.ReadByte();
            type = (ContractType)_reader.ReadByte();
        }

        public override void write(PooledBinaryWriter _writer)
        {
            base.write(_writer);
            BinaryWriter w = _writer;
            w.Write((byte)kind);
            w.Write((byte)type);
        }

        public override void ProcessPackage(World _world, GameManager _callbacks)
        {
            if (_world == null || Sender == null) return;
            if (!(_world.GetEntity(Sender.entityId) is EntityPlayer player)) return;
            List<FoundLocation> found = LocationFinder.Find(player, kind, type);
            SingletonMonoBehaviour<ConnectionManager>.Instance.SendPackage(
                NetPackageManager.GetPackage<NetPackageOcqFindResult>().Setup(kind, type, Settings.FindRange, found),
                _onlyClientsAttachedToAnEntity: false, player.entityId);
        }
    }

    /// <summary>Server -> client: the locations to mark.</summary>
    public class NetPackageOcqFindResult : NetPackage
    {
        ContractKind kind;
        ContractType type;
        int range;
        List<FoundLocation> found = new List<FoundLocation>();

        public override NetPackageDirection PackageDirection => NetPackageDirection.ToClient;

        public NetPackageOcqFindResult Setup(ContractKind _kind, ContractType _type, int _range, List<FoundLocation> _found)
        {
            kind = _kind;
            type = _type;
            range = _range;
            found = _found;
            return this;
        }

        public override void read(PooledBinaryReader _reader)
        {
            kind = (ContractKind)_reader.ReadByte();
            type = (ContractType)_reader.ReadByte();
            range = _reader.ReadInt32();
            int n = _reader.ReadByte();
            found = new List<FoundLocation>(n);
            for (int i = 0; i < n; i++)
                found.Add(new FoundLocation
                {
                    PoiName = _reader.ReadString(),
                    Pos = StreamUtils.ReadVector3i(_reader),
                    Size = StreamUtils.ReadVector3i(_reader),
                });
        }

        public override void write(PooledBinaryWriter _writer)
        {
            base.write(_writer);
            BinaryWriter w = _writer;
            w.Write((byte)kind);
            w.Write((byte)type);
            w.Write(range);
            int n = Math.Min(found.Count, 255);
            w.Write((byte)n);
            for (int i = 0; i < n; i++)
            {
                w.Write(found[i].PoiName ?? "");
                StreamUtils.Write(_writer, found[i].Pos);
                StreamUtils.Write(_writer, found[i].Size);
            }
        }

        public override void ProcessPackage(World _world, GameManager _callbacks)
        {
            LocationMarkers.Show(_world?.GetPrimaryPlayer(), kind, type, range, found);
        }
    }
}
