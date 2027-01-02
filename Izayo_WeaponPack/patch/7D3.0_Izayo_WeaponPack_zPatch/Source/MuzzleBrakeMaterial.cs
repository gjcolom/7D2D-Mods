using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

// Self-contained on purpose: this file can be copied into another mod's DLL as is (it only needs PatchAll).
namespace IzzyMuzzleBrake
{
    // Some Izayo models have a muzzle brake or choke whose material slot is empty, which Unity draws in bright
    // magenta. XML cannot assign a material, so give those parts one when the gun is put in a hand.
    internal static class MissingMaterials
    {
        private static readonly FastTags<TagGroup.Global> Tag = FastTags<TagGroup.Global>.GetTag("CustomController");
        // A material already on the same gun that was made for its muzzle brake (AR-57).
        private const string PreferredName = "muzzle_brake_Base_color";
        private static readonly HashSet<string> logged = new HashSet<string>();
        private static Material plainMetal;

        internal static void Fix(EntityAlive entity, Transform model)
        {
            ItemClass held = entity?.inventory?.holdingItem;
            if (model == null || held == null || !held.HasAnyTags(Tag)) return;
            try
            {
                Renderer[] all = model.GetComponentsInChildren<Renderer>(true);
                int filled = 0;
                string used = null;
                // Inactive ones too: the part is only switched on once its mod is installed.
                foreach (Renderer r in all)
                {
                    if (!r.name.StartsWith("muzzleB_", StringComparison.Ordinal) && !r.name.StartsWith("choke_", StringComparison.Ordinal)) continue;
                    Material[] mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null) continue;
                        Material m = Pick(all);
                        if (m == null) return;
                        mats[i] = m;
                        changed = true;
                        filled++;
                        used = m.name;
                    }
                    if (changed) r.sharedMaterials = mats;
                }
                if (filled > 0 && logged.Add(held.GetItemName()))
                    Log.Out($"[IzzyMuzzleBrake] {held.GetItemName()}: filled {filled} empty material slot(s) with '{used}' (logged once per gun)");
            }
            catch (Exception ex)
            {
                if (logged.Add("error")) Log.Warning($"[IzzyMuzzleBrake] Failed: {ex.Message}");
            }
        }

        private static Material Pick(Renderer[] all)
        {
            Material donor = null;
            foreach (Renderer r in all)
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null) continue;
                    if (m.name.StartsWith(PreferredName, StringComparison.Ordinal)) return m;
                    // An opaque Standard material with a metal map: its shader variant is certain to be available.
                    if (donor == null && m.shader.name == "Standard" && m.renderQueue < 2450 && m.IsKeywordEnabled("_METALLICGLOSSMAP")) donor = m;
                }
            if (plainMetal == null && donor != null) plainMetal = MakePlainMetal(donor);
            return plainMetal;
        }

        // Plain dark metal: the donor's shader setup with its pictures replaced by flat colours, because they
        // were painted for another part.
        private static Material MakePlainMetal(Material donor)
        {
            var m = new Material(donor) { name = "IzzyMuzzleBrake_PlainMetal" };
            foreach (string p in new[] { "_MainTex", "_BumpMap", "_OcclusionMap", "_ParallaxMap", "_DetailAlbedoMap", "_DetailNormalMap", "_DetailMask", "_EmissionMap" })
                if (m.HasProperty(p)) m.SetTexture(p, null);
            if (m.HasProperty("_MetallicGlossMap")) m.SetTexture("_MetallicGlossMap", Flat(new Color(0.85f, 0f, 0f, 0.45f)));
            if (m.HasProperty("_GlossMapScale")) m.SetFloat("_GlossMapScale", 1f);
            if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(0.13f, 0.13f, 0.14f, 1f));
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            return m;
        }

        private static Texture2D Flat(Color c)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            t.SetPixels(new[] { c, c, c, c });
            t.Apply(false, true);
            return t;
        }
    }

    [HarmonyPatch(typeof(AvatarMultiBodyController), nameof(AvatarMultiBodyController.SetInRightHand))]
    internal static class MultiBodySeat
    {
        private static void Postfix(AvatarMultiBodyController __instance, Transform _transform) => MissingMaterials.Fix(__instance.Entity, _transform);
    }

    [HarmonyPatch(typeof(LegacyAvatarController), nameof(LegacyAvatarController.SetInRightHand))]
    internal static class LegacySeat
    {
        private static void Postfix(LegacyAvatarController __instance, Transform _transform) => MissingMaterials.Fix(__instance.Entity, _transform);
    }
}
