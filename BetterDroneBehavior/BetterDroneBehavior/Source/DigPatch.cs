using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace BDB
{
    /// <summary>
    /// Dig mode: while the owner uses a pickaxe, axe, auger, shovel or chainsaw (buffBDBDigging is active),
    /// the drone flies straight up and hovers DigHoverHeight above the owner, through rock if needed.
    /// Modelled on vanilla's vehicle mode (EntityDrone.onVehicleState: a point 10 m up and back, obstacles
    /// ignored), but driven here so vanilla's vehicle exit teleport doesn't fire at odd moments.
    ///
    /// Why not swing-through (v1.1.0 test): hiding the drone from the melee hit check still left some null
    /// swings. Keeping the drone physically out of reach removes the problem instead of working around it.
    ///
    /// Runs where the drone AI runs: the host / server. The buff comes from the owner's machine (synced).
    /// </summary>
    static class DigMode
    {
        // Physics layers vanilla uses for terrain/blocks in the drone's own obstacle checks.
        const int BlockMask = 1073807360;

        // entityId -> the drone's no-clip value before dig mode, restored on exit.
        static readonly Dictionary<int, bool> active = new Dictionary<int, bool>();

        /// <summary>Owner is digging/chopping, the drone is on Follow orders and free (idle or following).</summary>
        static bool Wants(EntityDrone drone, EntityAlive owner)
        {
            if (!Settings.DigMode || owner == null || owner.Buffs == null) return false;
            if (drone.OrderState != EntityDrone.Orders.Follow) return false;
            if (drone.state != EntityDrone.State.Idle && drone.state != EntityDrone.State.Follow) return false; // heal/stun/shutdown keep priority
            if (drone.IsAttachedToVehicle(owner)) return false; // vanilla vehicle mode handles that
            return owner.Buffs.HasBuff(Settings.DigBuff);
        }

        /// <summary>Prefix for updateState. false = dig mode handled this tick (skip vanilla states).</summary>
        public static bool Tick(EntityDrone drone)
        {
            EntityAlive owner = drone.Owner;
            if (Wants(drone, owner))
            {
                if (!active.ContainsKey(drone.entityId))
                {
                    active[drone.entityId] = drone.IsNoCollisionMode.Value;
                    drone.setNoClip(true);
                    drone.clearCurrentPath();
                    DroneLogic.Trace(drone, "dig mode on: going up");
                }
                if (drone.state == EntityDrone.State.Idle) drone.setState(EntityDrone.State.Follow);
                Hover(drone, owner);
                return false;
            }
            if (active.TryGetValue(drone.entityId, out bool prevNoClip))
            {
                active.Remove(drone.entityId);
                Exit(drone, owner, prevNoClip);
            }
            return true;
        }

        static void Hover(EntityDrone drone, EntityAlive owner)
        {
            Vector3 target = owner.position + Vector3.up * Settings.DigHoverHeight;
            Vector3 delta = target - drone.position;
            float dist = delta.magnitude;
            if (dist > 0.1f)
            {
                // Catch up faster when far away (owner ran off), never above vanilla's max flying speed.
                float speed = Mathf.Min(EntityDrone.cMaxSpeedFlying, Mathf.Max(Settings.DigSpeed, dist));
                drone.move(delta / dist, target, speed, ignoreObsticles: true);
            }
            Vector3 look = owner.getChestPosition() - drone.position;
            if (look.sqrMagnitude > 1e-4f) drone.rotateTo(look.normalized);
        }

        static void Exit(EntityDrone drone, EntityAlive owner, bool prevNoClip)
        {
            drone.setNoClip(prevNoClip);
            drone.clearCurrentPath();
            if (owner != null && IsSolid(drone.world, drone.position))
            {
                drone.TeleportToPosition(SafeSpot(drone.world, owner));
                DroneLogic.Trace(drone, "dig mode off: was inside rock, moved next to owner");
            }
            else
            {
                DroneLogic.Trace(drone, "dig mode off");
            }
        }

        static bool IsSolid(World world, Vector3 pos)
        {
            BlockValue bv = world.GetBlock(World.worldToBlockPos(pos));
            return !bv.isair && bv.Block != null && bv.Block.IsCollideMovement;
        }

        /// <summary>An open spot next to the owner that the owner can see: behind first (where they came from), then above, then the chest.</summary>
        static Vector3 SafeSpot(World world, EntityAlive owner)
        {
            Vector3 chest = owner.getChestPosition();
            Vector3 back = owner.GetLookVector();
            back.y = 0f;
            back = back.sqrMagnitude > 1e-4f ? -back.normalized : Vector3.zero;
            Vector3[] candidates =
            {
                chest + back * 2f, chest + back * 1f, chest + back * 3f,
                chest + Vector3.up * 1f,
                chest + owner.transform.right * 1.5f, chest - owner.transform.right * 1.5f,
            };
            foreach (Vector3 c in candidates)
            {
                if (!IsSolid(world, c) && !EntityDrone.IsPositionBlocked(chest, c, BlockMask)) return c;
            }
            return chest;
        }
    }

    [HarmonyPatch(typeof(EntityDrone), nameof(EntityDrone.updateState))]
    static class Patch_Drone_updateState_Dig
    {
        static bool Prefix(EntityDrone __instance) => DigMode.Tick(__instance);
    }
}
