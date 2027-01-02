using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;

// The M2 Browning is aimed by hanging its whole model on the camera instead of holding it in the hand.
// In Izayo's pack a separate mod does that (7D3.0_Izayo_WeaponRotationAndMoveFix, tag IZYCL); this replaces it.
// Anchor, re-seat and undeploy logic come from our zPatch 1.4.2, where they were tested.
namespace NewIzzyGuns
{
    internal static class CameraAnchor
    {
        private const string AnchorName = "IZY_FPVAnchor";
        private static readonly FastTags<TagGroup.Global> Tag = FastTags<TagGroup.Global>.GetTag("IZYCL");
        private static Transform cachedModel, cachedRoot;
        private static bool errorLogged, attachLogged, handLogged;

        private static bool IsAnchored(ItemClass item) => item != null && item.HasAnyTags(Tag);

        internal static Transform FindChild(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        // The node that goes on the camera: the parent of the first person part.
        private static Transform RootOf(Transform model)
        {
            if (cachedModel == model && cachedRoot != null) return cachedRoot;
            Transform group = FindChild(model, "FPV_GROUP");
            cachedModel = model;
            cachedRoot = group != null ? group.parent : null;
            return cachedRoot;
        }

        internal static void Tick()
        {
            try
            {
                EntityPlayerLocal p = GameManager.Instance?.World?.GetPrimaryPlayer();
                ItemInventoryData held = p?.inventory?.holdingItemData;
                // Not before the game has put the gun in the hand itself, or it would never finish drawing it.
                if (held == null || !IsAnchored(held.item) || !held.IsEquipped) return;
                Transform model = held.model, cam = p.cameraTransform;
                if (model == null || cam == null || !model.gameObject.activeSelf) return;
                Transform root = RootOf(model);
                if (root == null) return;
                bool onCamera = root.parent != null && root.parent.name == AnchorName;

                if (!p.bFirstPersonView)
                {
                    // Left first person with the gun still on the camera: give it back to the hand.
                    if (!onCamera || root != model) return;
                    p.SetHoldingItemTransform(model);
                    if (!handLogged) { handLogged = true; Log.Out($"[NewIzzyGuns] {held.item.GetItemName()}: third person, moved from the camera to the hand (logged once per session)"); }
                    return;
                }

                if (onCamera && root.parent.parent == cam) return;
                Transform anchor = cam.Find(AnchorName);
                if (anchor == null)
                {
                    anchor = new GameObject(AnchorName).transform;
                    anchor.SetParent(cam, false);
                }
                root.SetParent(anchor, false);
                root.localPosition = Vector3.zero;
                root.localRotation = Quaternion.identity;
                if (!attachLogged) { attachLogged = true; Log.Out($"[NewIzzyGuns] {held.item.GetItemName()}: placed on the camera (logged once per session)"); }
            }
            catch (Exception ex)
            {
                if (!errorLogged) { errorLogged = true; Log.Error($"[NewIzzyGuns] Camera anchor failed (logged once): {ex}"); }
            }
        }

        // Every shot changes the toolbelt (wear, ammo), and the game then re-seats any held model that isn't in the
        // hand. That would restart the M2's animation on every shot, so leave it where it belongs.
        internal static bool KeepOnCamera(ItemInventoryData data)
        {
            if (!(data.holdingEntity is EntityPlayerLocal p) || !p.bFirstPersonView || !data.IsEquipped || !IsAnchored(data.item)) return false;
            Transform model = data.model;
            if (model == null || !model.gameObject.activeSelf) return false;
            Transform anchor = RootOf(model)?.parent;
            return anchor != null && anchor.name == AnchorName && anchor.parent == p.cameraTransform;
        }
    }

    [HarmonyPatch(typeof(GameManager), "Update")]
    [HarmonyPriority(Priority.Last)]
    internal static class CameraAnchorTick
    {
        private static void Postfix() => CameraAnchor.Tick();
    }

    [HarmonyPatch(typeof(ItemInventoryData), nameof(ItemInventoryData.SeatModel))]
    internal static class SkipReseat
    {
        private static bool errorLogged;

        private static bool Prefix(ItemInventoryData __instance)
        {
            try { return !CameraAnchor.KeepOnCamera(__instance); }
            catch (Exception ex)
            {
                if (!errorLogged) { errorLogged = true; Log.Error($"[NewIzzyGuns] Re-seat check failed, leaving it to the game (logged once): {ex}"); }
                return true;
            }
        }
    }

    // While the M2 is deployed, holding R opens a wheel with "Undeploy". Otherwise the wheel is the game's own.
    [HarmonyPatch(typeof(ItemActionAttack), nameof(ItemActionAttack.SetupRadial))]
    internal static class M2Undeploy
    {
        private const string ReadyBuff = "IZYGun_M2setup_Ready";
        private const int UndeployCommand = 100;   // ammo entries use their own index (0..n)
        private static readonly FastTags<TagGroup.Global> Tag = FastTags<TagGroup.Global>.GetTag("M2HB");

        private static bool IsDeployed(EntityPlayerLocal p) =>
            p?.inventory?.holdingItem != null && p.inventory.holdingItem.HasAnyTags(Tag) && p.Buffs.HasBuff(ReadyBuff);

        // A prefix, because the game's own setup has a single ammo entry, and it runs a single entry at once without
        // showing the wheel. For the same reason the wheel also lists the ammo; picking that does nothing.
        private static bool Prefix(XUiC_Radial _xuiRadialWindow, EntityPlayerLocal _epl)
        {
            try
            {
                if (!IsDeployed(_epl)) return true;
                _xuiRadialWindow.ResetRadialEntries();
                _xuiRadialWindow.CreateRadialEntry(UndeployCommand, "ui_game_symbol_run", "UIAtlas", "", Localization.Get("nigM2Undeploy"));
                string[] mags = _epl.inventory.GetHoldingGun()?.MagazineItemNames ?? new string[0];
                for (int i = 0; i < mags.Length; i++)
                {
                    ItemClass ammo = ItemClass.GetItemClass(mags[i]);
                    if (ammo == null) continue;
                    int count = _xuiRadialWindow.xui.PlayerInventory.GetItemCount(ammo.Id);
                    _xuiRadialWindow.CreateRadialEntry(i, ammo.GetIconName(), count > 0 ? "ItemIconAtlas" : "ItemIconAtlasGreyscale",
                        count.ToString(), ammo.GetLocalizedItemName(), _epl.inventory.holdingItemItemValue.SelectedAmmoTypeIndex == i);
                }
                // Nothing preselected, and a quick tap of R sends a negative command, which is ignored below.
                _xuiRadialWindow.SetCommonData(GUI_2.UIUtils.GetButtonIconForAction(_epl.playerInput.Reload), OnCommand, null, -1, true,
                    (sender, context) => IsDeployed(sender.xui.playerUI.entityPlayer));
                return false;
            }
            catch (Exception ex)
            {
                Log.Error($"[NewIzzyGuns] Undeploy wheel failed, using the game's wheel: {ex}");
                return true;
            }
        }

        private static void OnCommand(XUiC_Radial _sender, int _commandIndex, XUiC_Radial.RadialContextAbs _context)
        {
            try
            {
                EntityPlayerLocal p = _sender.xui.playerUI.entityPlayer;
                if (_commandIndex != UndeployCommand || !IsDeployed(p)) return;
                p.Buffs.RemoveBuff(ReadyBuff);   // also gives movement back and resets the third person parts
                Transform model = p.inventory.GetHoldingItemTransform();
                if (model != null)
                {
                    Show(model, "Cont_01", false);   // deployed, first person
                    Show(model, "Cont_02", true);    // carried, first person
                    Show(model, "M2_Stand3rdPV", false);
                }
                Log.Out("[NewIzzyGuns] M2 undeployed");
                GameManager.Instance.StartCoroutine(Confirm(p));
            }
            catch (Exception ex)
            {
                Log.Error($"[NewIzzyGuns] Undeploy failed: {ex}");
            }
        }

        private static IEnumerator Confirm(EntityPlayerLocal p)
        {
            yield return new WaitForSeconds(1f);
            if (p != null && p.Buffs.HasBuff(ReadyBuff) && p.inventory.holdingItem.HasAnyTags(Tag))
                Log.Warning("[NewIzzyGuns] M2 still counts as deployed 1 s after undeploying");
        }

        private static void Show(Transform model, string part, bool active) => CameraAnchor.FindChild(model, part)?.gameObject.SetActive(active);
    }
}
