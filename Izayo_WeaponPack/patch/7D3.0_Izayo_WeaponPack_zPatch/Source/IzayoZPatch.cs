using System;
using System.IO;
using System.Xml.Linq;
using HarmonyLib;
using UnityEngine;

namespace IZYP
{
    public enum LogLevel { Off, Normal, Verbose }

    public sealed class ModApi : IModApi
    {
        public const string Version = "1.5.0";

        public void InitMod(Mod modInstance)
        {
            try
            {
                Settings.Load(modInstance?.Path);
                new Harmony("com.izyp.zpatch").PatchAll();
                Log.Out($"[IZYP] Izayo zPatch DLL v{Version} active (anchor keeper {(Settings.AnchorKeeper ? "on" : "off")}, muzzle brake fill on)");
            }
            catch (Exception ex)
            {
                Log.Error($"[IZYP] Failed to initialize: {ex}");
            }
        }
    }

    /// <summary>Read once at startup from IzayoZPatchSettings.xml in the mod folder.</summary>
    public static class Settings
    {
        public const string FileName = "IzayoZPatchSettings.xml";
        public static LogLevel LogLevel = LogLevel.Verbose;
        public static bool AnchorKeeper = true;

        public static void Load(string modPath)
        {
            string path = Path.Combine(modPath ?? "", FileName);
            if (!File.Exists(path))
            {
                Log.Warning($"[IZYP] {FileName} not found in {modPath}; using built-in defaults (log {LogLevel}, anchor keeper {AnchorKeeper})");
                return;
            }
            try
            {
                XElement root = XDocument.Load(path).Root;
                string v = (string)root.Element("LogLevel")?.Attribute("value");
                if (v != null)
                {
                    if (!Enum.TryParse(v.Trim(), true, out LogLevel level))
                        throw new FormatException($"<LogLevel> must be Verbose, Normal or Off, not '{v}'");
                    LogLevel = level;
                }
                v = (string)root.Element("AnchorKeeper")?.Attribute("value");
                if (v != null) AnchorKeeper = bool.Parse(v.Trim());
                Log.Out($"[IZYP] Settings loaded: log {LogLevel}, anchor keeper {AnchorKeeper}");
            }
            catch (Exception ex)
            {
                LogLevel = LogLevel.Verbose;
                AnchorKeeper = true;
                Log.Error($"[IZYP] Could not read {path}: {ex.Message}. Using built-in defaults.");
            }
        }

        public static void Step(string msg) { if (LogLevel >= LogLevel.Verbose) Log.Out("[IZYP] " + msg); }
        public static void Result(string msg) { if (LogLevel >= LogLevel.Normal) Log.Out("[IZYP] " + msg); }
    }

    /// <summary>
    /// The pack's 7D3.0_Izayo_WeaponRotationAndMoveFix pins guns tagged IZYCL to a camera anchor ("IZY_FPVAnchor").
    /// It only re-attaches when the held item ID or the view changes, so when the game re-creates the model of the
    /// same gun (the M2 Browning on its first shot, or a gun already held when the world loads), the new model stays
    /// on the hand bone and sits crooked. This runs after the pack's code every frame and moves such a model back
    /// onto the anchor, the same way the pack attaches it (zero local position and rotation).
    /// </summary>
    [HarmonyPatch(typeof(GameManager), "Update")]
    [HarmonyPriority(Priority.Last)]
    static class AnchorKeeper
    {
        public const string AnchorName = "IZY_FPVAnchor";
        public const string GroupName = "FPV_GROUP";
        public static readonly FastTags<TagGroup.Global> AnchoredTag = FastTags<TagGroup.Global>.GetTag("IZYCL");
        static bool errorLogged;
        static bool waitLogged;
        static int count;

        static void Postfix()
        {
            if (!Settings.AnchorKeeper) return;
            try
            {
                EntityPlayerLocal p = GameManager.Instance?.World?.GetPrimaryPlayer();
                if (p == null || !p.bFirstPersonView) return;
                ItemClass item = p.inventory?.holdingItem;
                if (item == null || !item.HasAnyTags(AnchoredTag)) { waitLogged = false; return; }

                Transform model = p.inventory.GetHoldingItemTransform();
                Transform cam = p.cameraTransform;
                if (model == null || cam == null) return;

                // The pack's code makes the anchor; if it isn't there yet, leave the first attach to the pack.
                Transform anchor = cam.Find(AnchorName);
                if (anchor == null)
                {
                    if (!waitLogged) { waitLogged = true; Settings.Step($"{item.GetItemName()}: no {AnchorName} under the camera yet, waiting for the pack to create it"); }
                    return;
                }

                // Same node the pack attaches: the parent of the model's FPV_GROUP.
                Transform group = FindChild(model, GroupName);
                Transform target = group != null ? group.parent : null;
                if (target == null || target.parent == anchor) return;

                string from = target.parent != null ? target.parent.name : "<none>";
                target.SetParent(anchor, false);
                target.localPosition = Vector3.zero;
                target.localRotation = Quaternion.identity;
                count++;
                Settings.Result($"Anchor keeper: {item.GetItemName()} model put back on the camera anchor (was under '{from}'); re-attach #{count} this session");
            }
            catch (Exception ex)
            {
                if (!errorLogged) { errorLogged = true; Log.Error($"[IZYP] Anchor keeper failed (logged once): {ex}"); }
            }
        }

        public static Transform FindChild(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }

    /// <summary>
    /// Every shot changes the toolbelt (wear, the pack's ammo removal), so the game re-checks the held item
    /// (Hand.OnSlotChanged -> Hand.Reconcile). Reconcile re-seats any held model that isn't parented to the right hand
    /// (ItemInventoryData.SeatModel), which re-binds it to the hand animator: the M2's animation restarts from its first
    /// state (v2M2_HOST, drawn from off-screen) and loses IsAiming, on every shot. For a gun the pack keeps on its
    /// camera anchor, an equipped model already on the anchor is where it belongs, so the re-seat is skipped.
    /// The first seat on draw still runs (the model isn't on the anchor yet).
    /// </summary>
    [HarmonyPatch(typeof(ItemInventoryData), nameof(ItemInventoryData.SeatModel))]
    static class SkipReseatOnAnchor
    {
        static bool errorLogged;
        static int skipped;
        static float lastLog = -100f;
        static int sinceLog;

        static bool Prefix(ItemInventoryData __instance)
        {
            if (!Settings.AnchorKeeper) return true;
            try
            {
                if (!(__instance.holdingEntity is EntityPlayerLocal p) || !p.bFirstPersonView) return true;
                if (!__instance.IsEquipped) return true;
                ItemClass item = __instance.item;
                if (item == null || !item.HasAnyTags(AnchorKeeper.AnchoredTag)) return true;
                Transform model = __instance.model;
                Transform cam = p.cameraTransform;
                if (model == null || cam == null) return true;
                Transform group = AnchorKeeper.FindChild(model, AnchorKeeper.GroupName);
                Transform target = group != null ? group.parent : null;
                Transform parent = target != null ? target.parent : null;
                if (parent == null || parent.name != AnchorKeeper.AnchorName || parent.parent != cam) return true;

                skipped++;
                sinceLog++;
                // One line per second at most while firing.
                if (Time.time - lastLog >= 1f)
                {
                    Settings.Step($"Kept {item.GetItemName()} on the camera anchor: skipped the game's re-seat into the hand x{sinceLog} ({skipped} this session)");
                    lastLog = Time.time;
                    sinceLog = 0;
                }
                return false;
            }
            catch (Exception ex)
            {
                if (!errorLogged) { errorLogged = true; Log.Error($"[IZYP] Re-seat check failed, leaving it to the game (logged once): {ex}"); }
                return true;
            }
        }
    }

    /// <summary>
    /// M2 Browning undeploy. Once deployed (buff IZYGun_M2setup_Ready: fires, can't move) the only way back was to swap
    /// items. Holding R now opens the wheel with a single "Undeploy" entry (run icon) while deployed; it removes the ready
    /// buff (the pack's own remove step fixes the third-person look and gives movement back) and switches the first-person
    /// rig back to the carried one, the reverse of what the pack's setup timer does. Not deployed: the wheel is unchanged.
    /// </summary>
    [HarmonyPatch(typeof(ItemActionAttack), nameof(ItemActionAttack.SetupRadial))]
    static class M2Undeploy
    {
        const string M2Tag = "M2HB";
        const string ReadyBuff = "IZYGun_M2setup_Ready";
        const int UndeployCommand = 100;   // ammo entries use their magazine index (0..n)
        static readonly FastTags<TagGroup.Global> M2Tags = FastTags<TagGroup.Global>.GetTag(M2Tag);

        static bool IsDeployedM2(EntityPlayerLocal p) =>
            p != null && p.inventory?.holdingItem != null && p.inventory.holdingItem.HasAnyTags(M2Tags) && p.Buffs.HasBuff(ReadyBuff);

        // Prefix, not postfix: vanilla's setup has one ammo entry, so its SetCommonData runs that entry at once and
        // closes the wheel (isOpenRequested = false) before a postfix could fill it. While deployed we build the
        // wheel ourselves and skip vanilla; otherwise vanilla runs untouched.
        static bool Prefix(XUiC_Radial _xuiRadialWindow, EntityPlayerLocal _epl)
        {
            try
            {
                if (!IsDeployedM2(_epl)) return true;
                // Two or more entries are required: with one entry XUiC_Radial.SetCommonData runs it at once
                // without showing the wheel. The ammo entries are the same ones vanilla builds; picking one does nothing.
                _xuiRadialWindow.ResetRadialEntries();
                _xuiRadialWindow.CreateRadialEntry(UndeployCommand, "ui_game_symbol_run", "UIAtlas", "", Localization.Get("izypM2Undeploy"));
                int ammoEntries = 0;
                string[] mags = _epl.inventory.GetHoldingGun()?.MagazineItemNames ?? new string[0];
                for (int i = 0; i < mags.Length; i++)
                {
                    ItemClass ic = ItemClass.GetItemClass(mags[i]);
                    if (ic == null) continue;
                    int count = _xuiRadialWindow.xui.PlayerInventory.GetItemCount(ic.Id);
                    _xuiRadialWindow.CreateRadialEntry(i, ic.GetIconName(), count > 0 ? "ItemIconAtlas" : "ItemIconAtlasGreyscale",
                        count.ToString(), ic.GetLocalizedItemName(), _epl.inventory.holdingItemItemValue.SelectedAmmoTypeIndex == i);
                    ammoEntries++;
                }
                // Nothing preselected; "special action" mode makes a quick R tap send -1/-2 (ignored below) instead of
                // running the first entry. Releasing with the wheel open and nothing highlighted closes it with no action.
                _xuiRadialWindow.SetCommonData(GUI_2.UIUtils.GetButtonIconForAction(_epl.playerInput.Reload), OnCommand, null, -1, true, StillValid);
                Settings.Step($"Wheel requested with {_epl.inventory.holdingItem.GetItemName()} deployed: Undeploy + {ammoEntries} ammo entry/entries " +
                              "(quick tap = nothing; wheel shows after a short hold)");
                if (!_xuiRadialWindow.isOpenRequested)
                    Settings.Result("Wheel setup: the wheel is NOT pending open after setup (it will not show)");
                return false;
            }
            catch (Exception ex)
            {
                Log.Error($"[IZYP] Undeploy wheel setup failed, falling back to the game's wheel: {ex}");
                return true;
            }
        }

        static bool StillValid(XUiC_Radial _sender, XUiC_Radial.RadialContextAbs _context) => IsDeployedM2(_sender.xui.playerUI.entityPlayer);

        static void OnCommand(XUiC_Radial _sender, int _commandIndex, XUiC_Radial.RadialContextAbs _context)
        {
            EntityPlayerLocal p = _sender.xui.playerUI.entityPlayer;
            try
            {
                if (_commandIndex < 0) { Settings.Result("R tapped (released before the wheel showed): ignored, M2 stays deployed"); return; }
                if (_commandIndex != UndeployCommand) { Settings.Result($"Ammo entry {_commandIndex} picked: no action (the M2 feeds from inventory), M2 stays deployed"); return; }
                if (!IsDeployedM2(p)) { Settings.Step("Undeploy picked, but the M2 is no longer deployed; nothing to do"); return; }
                p.Buffs.RemoveBuff(ReadyBuff);   // only flags the buff; the buff system drops it on its next update

                Transform model = p.inventory.GetHoldingItemTransform();
                int changed = 0;
                if (model != null)
                {
                    changed += SetActive(model, "Cont_01", false);   // deployed first-person rig
                    changed += SetActive(model, "Cont_02", true);    // carried first-person rig
                    changed += SetActive(model, "M2_Stand3rdPV", false);
                }
                Settings.Result($"Undeployed {p.inventory.holdingItem.GetItemName()}: ready buff removal requested, " +
                                $"{changed} rig part(s) switched, model {(model != null ? "found" : "NOT found")}");
                GameManager.Instance.StartCoroutine(ConfirmBuffGone(p));
            }
            catch (Exception ex)
            {
                Log.Error($"[IZYP] Undeploy failed: {ex}");
            }
        }

        static System.Collections.IEnumerator ConfirmBuffGone(EntityPlayerLocal p)
        {
            yield return new WaitForSeconds(1f);
            if (p == null) yield break;
            bool still = p.Buffs.HasBuff(ReadyBuff);
            Settings.Result($"Undeploy check 1 s later: ready buff {(still ? "STILL PRESENT (undeploy did not take)" : "gone (can move again)")}");
        }

        static int SetActive(Transform root, string name, bool active)
        {
            Transform t = AnchorKeeper.FindChild(root, name);
            if (t == null) { Settings.Step($"  rig part {name} not found"); return 0; }
            if (t.gameObject.activeSelf == active) return 0;
            t.gameObject.SetActive(active);
            Settings.Step($"  {name} -> {(active ? "shown" : "hidden")}");
            return 1;
        }
    }
}
