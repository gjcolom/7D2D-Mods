using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace NewIzzyGuns
{
    public sealed class ModApi : IModApi
    {
        public const string Version = "0.4.0";

        public void InitMod(Mod modInstance)
        {
            try
            {
                new Harmony("com.newizzyguns").PatchAll(typeof(ModApi).Assembly);
                Log.Out($"[NewIzzyGuns] v{Version} active");
                if (ModManager.GetMod("IzzyMini_Assets") == null)
                    Log.Error("[NewIzzyGuns] The folder 7D3.0_IzzyMini_Assets is missing: the new guns will have no models or sounds.");
            }
            catch (Exception ex)
            {
                Log.Error($"[NewIzzyGuns] Failed to initialize: {ex}");
            }
        }
    }

    // The game replaces a held gun's animator controller with its own when it seats the gun in the hand.
    // Izayo's IzayoUtils puts the original back, but the version in the older packs only does so for guns
    // tagged IZY. This does the same for the newer guns (tag CustomController), so both can be installed.
    internal static class AnimatorKeeper
    {
        private static readonly FastTags<TagGroup.Global> Tag = FastTags<TagGroup.Global>.GetTag("CustomController");
        private static readonly List<KeyValuePair<Animator, RuntimeAnimatorController>> pending =
            new List<KeyValuePair<Animator, RuntimeAnimatorController>>();
        private static int pendingFrame;
        private static bool logged;

        internal static List<KeyValuePair<Animator, RuntimeAnimatorController>> Capture(EntityAlive entity, Transform model)
        {
            ItemClass held = entity?.inventory?.holdingItem;
            if (model == null || held == null || !held.HasAnyTags(Tag)) return null;
            var list = new List<KeyValuePair<Animator, RuntimeAnimatorController>>();
            foreach (Animator a in model.GetComponentsInChildren<Animator>(true))
                if (a != null && a.runtimeAnimatorController != null)
                    list.Add(new KeyValuePair<Animator, RuntimeAnimatorController>(a, a.runtimeAnimatorController));
            return list;
        }

        internal static void Restore(List<KeyValuePair<Animator, RuntimeAnimatorController>> captured, EntityAlive entity)
        {
            if (captured == null || captured.Count == 0) return;
            int n = Apply(captured);
            if (n > 0 && !logged)
            {
                logged = true;
                Log.Out($"[NewIzzyGuns] Kept the animations of {entity.inventory.holdingItem.GetItemName()} ({n}) (logged once per session)");
            }
            // Once more next frame, in case the game assigns its own again after seating.
            pending.AddRange(captured);
            pendingFrame = Time.frameCount + 1;
        }

        internal static void Tick()
        {
            if (pending.Count == 0 || Time.frameCount < pendingFrame) return;
            try { Apply(pending); }
            finally { pending.Clear(); }
        }

        private static int Apply(List<KeyValuePair<Animator, RuntimeAnimatorController>> list)
        {
            int n = 0;
            foreach (var p in list)
            {
                if (p.Key == null || p.Value == null || p.Key.runtimeAnimatorController == p.Value) continue;
                p.Key.runtimeAnimatorController = p.Value;
                p.Key.Rebind();
                p.Key.Update(0f);
                n++;
            }
            return n;
        }
    }

    [HarmonyPatch(typeof(AvatarMultiBodyController), nameof(AvatarMultiBodyController.SetInRightHand))]
    internal static class MultiBodySeat
    {
        private static void Prefix(AvatarMultiBodyController __instance, Transform _transform, ref List<KeyValuePair<Animator, RuntimeAnimatorController>> __state)
            => __state = AnimatorKeeper.Capture(__instance.Entity, _transform);
        private static void Postfix(AvatarMultiBodyController __instance, List<KeyValuePair<Animator, RuntimeAnimatorController>> __state)
            => AnimatorKeeper.Restore(__state, __instance.Entity);
    }

    [HarmonyPatch(typeof(LegacyAvatarController), nameof(LegacyAvatarController.SetInRightHand))]
    internal static class LegacySeat
    {
        private static void Prefix(LegacyAvatarController __instance, Transform _transform, ref List<KeyValuePair<Animator, RuntimeAnimatorController>> __state)
            => __state = AnimatorKeeper.Capture(__instance.Entity, _transform);
        private static void Postfix(LegacyAvatarController __instance, List<KeyValuePair<Animator, RuntimeAnimatorController>> __state)
            => AnimatorKeeper.Restore(__state, __instance.Entity);
    }

    [HarmonyPatch(typeof(GameManager), "Update")]
    internal static class NextFrame
    {
        private static void Postfix() => AnimatorKeeper.Tick();
    }
}
