using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace BDB
{
    public sealed class ModApi : IModApi
    {
        public const string Version = "1.0.0";

        public void InitMod(Mod modInstance)
        {
            try
            {
                Settings.Load(modInstance?.Path);
                new Harmony("com.bdb.betterdronebehavior").PatchAll();
                Log.Out($"[BDB] Better Drone Behavior v{Version} active");
            }
            catch (Exception ex)
            {
                Log.Error($"[BDB] Failed to initialize: {ex}");
            }
        }
    }

    /// <summary>Shared checks. All of this runs where the drone AI runs: the host / server.</summary>
    static class DroneLogic
    {
        /// <summary>Owner is shooting / swinging / aiming / using a tool, and the drone is on Follow orders.</summary>
        public static bool InCombat(EntityDrone drone)
        {
            EntityAlive owner = drone.Owner;
            if (owner == null || drone.OrderState != EntityDrone.Orders.Follow) return false;
            if (owner.Buffs != null && owner.Buffs.HasBuff(Settings.CombatBuff)) return true;
            return Settings.CountAiming && owner.AimingGun;
        }

        /// <summary>Drone is in front of the owner: within InTheWayAngle of the owner's horizontal look direction.</summary>
        public static bool InTheWay(EntityDrone drone)
        {
            EntityAlive owner = drone.Owner;
            if (owner == null) return false;
            Vector3 look = owner.GetLookVector();
            look.y = 0f;
            Vector3 toDrone = drone.position - owner.getChestPosition();
            toDrone.y = 0f;
            if (look.sqrMagnitude < 1e-4f || toDrone.sqrMagnitude < 1e-4f) return false;
            return Vector3.Angle(look, toDrone) < Settings.InTheWayAngle;
        }

        static float lastLog;
        public static void Trace(EntityDrone drone, string what)
        {
            if (!Settings.Log || Time.time - lastLog < 0.5f) return;
            lastLog = Time.time;
            Log.Out($"[BDB] drone {drone.entityId}: {what} (state {drone.GetState()}, dist {Vector3.Distance(drone.position, drone.Owner.getChestPosition()):0.0} m)");
        }
    }

    /// <summary>
    /// Idle: (1) in combat and in front of the owner → go back to Follow, which flies to the nearest of the
    /// vanilla spots behind the owner. (2) Resume-following distance = stop distance + ResumeGap (vanilla: + 2).
    /// </summary>
    [HarmonyPatch(typeof(EntityDrone), "idleState")]
    static class Patch_idleState
    {
        static bool Prefix(EntityDrone __instance)
        {
            if (Settings.WakeWhenInTheWay && DroneLogic.InCombat(__instance) && DroneLogic.InTheWay(__instance))
            {
                __instance.setState(EntityDrone.State.Follow);
                DroneLogic.Trace(__instance, "in the way, repositioning");
                return false;
            }
            return true;
        }

        static readonly FieldInfo fFollowDistance = AccessTools.Field(typeof(EntityDrone), "FollowDistance");

        // Replace "FollowDistance + 2f" with ResumeDistance(FollowDistance).
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            int hits = 0;
            for (int i = 0; i < code.Count - 2; i++)
            {
                if (code[i].opcode == OpCodes.Ldfld && Equals(code[i].operand, fFollowDistance)
                    && code[i + 1].opcode == OpCodes.Ldc_R4 && (float)code[i + 1].operand == 2f
                    && code[i + 2].opcode == OpCodes.Add)
                {
                    code[i + 1] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patch_idleState), nameof(ResumeDistance))).MoveLabelsFrom(code[i + 1]);
                    code[i + 2] = new CodeInstruction(OpCodes.Nop).MoveLabelsFrom(code[i + 2]);
                    hits++;
                }
            }
            if (hits != 1) Log.Error($"[BDB] idleState: expected 1 'FollowDistance + 2' but found {hits}; resume distance stays vanilla");
            return code;
        }

        static float ResumeDistance(float followDistance) => followDistance + Settings.ResumeGap;
    }

    /// <summary>
    /// Follow: vanilla switches to Idle as soon as the drone is within the stop distance, wherever it is.
    /// In combat, keep following while the drone is still in front of the owner.
    /// </summary>
    [HarmonyPatch(typeof(EntityDrone), "followState")]
    static class Patch_followState
    {
        static void Prefix(EntityDrone __instance, out EntityDrone.State __state) => __state = __instance.GetState();

        static void Postfix(EntityDrone __instance, EntityDrone.State __state)
        {
            if (!Settings.NoEarlyStopInTheWay || __state != EntityDrone.State.Follow || __instance.GetState() != EntityDrone.State.Idle) return;
            if (DroneLogic.InCombat(__instance) && DroneLogic.InTheWay(__instance))
            {
                __instance.setState(EntityDrone.State.Follow);
                DroneLogic.Trace(__instance, "still in the way, keep moving");
            }
        }
    }

    /// <summary>
    /// Vanilla parks the drone when the owner looks at it. In combat that is exactly when it blocks the shot,
    /// so skip the check while in combat. Out of combat it works as normal (so you can interact with it).
    /// </summary>
    [HarmonyPatch(typeof(EntityDrone), "onInterruptState")]
    static class Patch_onInterruptState
    {
        static bool Prefix(EntityDrone __instance, ref bool __result)
        {
            if (Settings.IgnoreLookAtInCombat && DroneLogic.InCombat(__instance))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
}
