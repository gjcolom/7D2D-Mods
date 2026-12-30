using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace ST
{
    /// <summary>
    /// "stune watch": diagnostic logging for the local player's held gun. Logs every aim on/off change with the code that
    /// caused it, and every change of the held model's animator state (clip names per layer, bool parameters).
    /// Off by default; only logs while switched on.
    /// </summary>
    public static class Watch
    {
        public static bool On;

        static bool lastAim;
        static bool aimKnown;
        static int lastItemType = -1;
        static readonly Dictionary<int, string> lastAnimState = new Dictionary<int, string>();
        static float startTime;

        public static void Set(bool on)
        {
            On = on;
            aimKnown = false;
            lastItemType = -1;
            lastAnimState.Clear();
            startTime = Time.time;
            global::Log.Out($"[ST] Watch {(on ? "ON: logging aim changes and held-gun animator states" : "OFF")}");
        }

        static string T => $"t+{Time.time - startTime:0.00}s";

        /// <summary>Who changed the aim flag: the first few game methods above the setter.</summary>
        static string Caller()
        {
            var frames = new StackTrace(2, false).GetFrames() ?? Array.Empty<StackFrame>();
            var names = new List<string>();
            foreach (StackFrame f in frames)
            {
                var m = f.GetMethod();
                if (m == null) continue;
                string n = (m.DeclaringType != null ? m.DeclaringType.Name + "." : "") + m.Name;
                if (n.Contains("Harmony") || n.StartsWith("Watch.") || n.Contains("DMD<")) continue;
                names.Add(n);
                if (names.Count >= 6) break;
            }
            return string.Join(" < ", names);
        }

        /// <summary>From the AimingGun setter patch.</summary>
        public static void AimSet(EntityAlive e, bool before, bool value)
        {
            if (!On || !(e is EntityPlayerLocal p)) return;
            bool after = p.AimingGun;
            if (before == after && before == value) return; // no-op sets (the game re-sets the same value often)
            global::Log.Out($"[ST] [watch {T}] AIM {(before ? "on" : "off")} -> {(after ? "on" : "off")} (set {value}) by {Caller()}");
            lastAim = after;
            aimKnown = true;
        }

        /// <summary>Every frame while a gun with an aim action is held (from the OnHoldingUpdate postfix).</summary>
        public static void Poll(ItemActionData actionData)
        {
            if (!On) return;
            try
            {
                if (!(actionData?.invData?.holdingEntity is EntityPlayerLocal p)) return;
                ItemValue iv = actionData.invData.itemValue;
                if (iv.type != lastItemType)
                {
                    lastItemType = iv.type;
                    lastAnimState.Clear();
                    aimKnown = false;
                    global::Log.Out($"[ST] [watch {T}] Holding {actionData.invData.item.GetItemName()}");
                }

                bool aim = p.AimingGun;
                if (!aimKnown || aim != lastAim)
                {
                    if (aimKnown) global::Log.Out($"[ST] [watch {T}] AIM {(lastAim ? "on" : "off")} -> {(aim ? "on" : "off")} (seen by poll, not via the setter)");
                    else global::Log.Out($"[ST] [watch {T}] AIM is {(aim ? "on" : "off")}");
                    lastAim = aim;
                    aimKnown = true;
                }

                Transform root = p.inventory.GetHoldingItemTransform();
                if (root == null) return;
                foreach (Animator a in root.GetComponentsInChildren<Animator>(false))
                {
                    if (a == null || !a.isActiveAndEnabled || a.runtimeAnimatorController == null) continue;
                    string state = Describe(a);
                    int id = a.GetInstanceID();
                    if (lastAnimState.TryGetValue(id, out string prev) && prev == state) continue;
                    lastAnimState[id] = state;
                    global::Log.Out($"[ST] [watch {T}] ANIM {Path(a.transform, root)} [{a.runtimeAnimatorController.name}] aim={(aim ? "on" : "off")}: {state}");
                }
            }
            catch (Exception ex)
            {
                global::Log.Error($"[ST] Watch failed, switching it off: {ex}");
                On = false;
            }
        }

        /// <summary>Current clip(s) per layer, any transition, and the bool parameters that are true.</summary>
        static string Describe(Animator a)
        {
            var sb = new StringBuilder();
            for (int l = 0; l < a.layerCount; l++)
            {
                var clips = a.GetCurrentAnimatorClipInfo(l);
                string names = clips.Length == 0 ? "-" : string.Join("+", clips.Select(c => c.clip != null ? c.clip.name : "?").Distinct());
                if (l > 0) sb.Append(" | ");
                sb.Append($"L{l}({a.GetLayerWeight(l):0.#}) {names}");
                if (a.IsInTransition(l))
                {
                    var next = a.GetNextAnimatorClipInfo(l);
                    if (next.Length > 0) sb.Append(" -> " + string.Join("+", next.Select(c => c.clip != null ? c.clip.name : "?").Distinct()));
                }
            }
            var bools = new List<string>();
            foreach (AnimatorControllerParameter par in a.parameters)
                if (par.type == AnimatorControllerParameterType.Bool && a.GetBool(par.nameHash)) bools.Add(par.name);
            sb.Append("; true: " + (bools.Count == 0 ? "-" : string.Join(",", bools)));
            return sb.ToString();
        }

        static string Path(Transform t, Transform stop)
        {
            string path = t.name;
            for (Transform c = t.parent; c != null && c != stop; c = c.parent) path = c.name + "/" + path;
            return path;
        }
    }

    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.AimingGun), MethodType.Setter)]
    static class Patch_EntityAlive_AimingGun_Set
    {
        static void Prefix(EntityAlive __instance, out bool __state)
        {
            __state = Watch.On && __instance is EntityPlayerLocal && __instance.AimingGun;
        }

        static void Postfix(EntityAlive __instance, bool value, bool __state)
        {
            if (Watch.On) Watch.AimSet(__instance, __state, value);
        }
    }
}
