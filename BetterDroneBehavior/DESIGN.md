# Better Drone Behavior: design notes

## Problem (vanilla 3.5 code, `EntityDrone`)
- **Where it flies:** `followState` uses `GetGroupPositions(owner, 5)`. That gives 5 spots, all in the owner's rear half: straight behind, plus back-left and back-right at two angles. The drone flies to the one **nearest to itself**.
- **When it stops:** Follow → Idle as soon as the drone is within `FollowDistance` (5 m; 10 m when enemies are near) of the owner, or within 0.5 m of its spot. Where it is relative to your aim doesn't matter.
- **When it moves again:** Idle → Follow only when the owner is farther than `FollowDistance + 2`. Idle ignores which way you face.
- **Look-at freeze:** `onInterruptState`: when the owner's crosshair is on the drone, it goes Idle (so you can interact). That also happens when it blocks your shot.
- **The "flee the view" nudge** in `steerFollow` only runs during Follow, at 5–24 m.
- **Who runs it:** the drone AI runs only where `!world.IsRemote()`, i.e. the host/server. Stun and heal tasks switch to the Attack and Heal states, then back to Idle.

## Decision (user, 2026-12-24)
Use what vanilla already has, plus the smallest changes on top:
- **Combat marker:** a hidden buff, 4 s, refreshed by `onSelfPrimaryActionStart`/`onSelfSecondaryActionStart` (weapon/tool/melee items), `onSelfRangedBurstShotStart` and `onSelfAimingGunStart`. These are appended to `playerMale`; `playerFemale` inherits them. Holding aim also counts (`AimingGun`).
- **Changes in combat:**
  - If the drone is in front of you (within 70°), idle → Follow.
  - Follow doesn't stop early while the drone is still in front.
  - The look-at freeze is skipped.
- **Hysteresis:** stop at 5 m, resume above 10 m (`ResumeGap` 5, which replaces vanilla's +2).
- **Fallback if it plays badly:** keep only the "nudge" part. Switch off `NoEarlyStopInTheWay`/`IgnoreLookAtInCombat` in the settings, or revert to vanilla.
- **Configurable:** every value is in `BetterDroneBehaviorSettings.xml` and `Config/buffs.xml` (user rule: no hardcoding).

## Status
v1.0.0 is built and installed 2026-12-24. **User-tested in single player on 2026-12-24: "a massive improvement".** The full version is kept, not the nudge-only fallback. Release zip: `archive/BetterDroneBehavior_v1.0.0.zip` (repo root).

**v1.1.0 (2026-12-25): dig mode.** User report: digging straight down in a small hole, the drone gets behind but still causes "null" swings.
- Cause: `ItemActionDynamic.GetExecuteActionTarget` sweeps for an entity first; if one is touched it becomes the target and the block behind is never checked. The drone's root `BoxCollider` (the E-interaction box) is 2.5 × 2 × 2 m (`EntityDrone.PostInit`), so in a 1×1 shaft it covers the swing path. Allied drones take no damage, so the swing does nothing. (Vanilla lets bullets pass allied drones in `ItemActionRanged`, not melee.)
- **First attempt, rejected by the user's test:** swing-through (allied drones moved to layer 2 during the melee hit check). With a shovel some swings were still nullified; cause not identified (logging was off). Removed.
- **User's design, built instead:** like vehicle mode, while using a pickaxe, axe, auger, shovel or chainsaw the drone goes up until the player stops.
  - Trigger: `buffBDBDigging` (3 s), added on `onSelfPrimaryActionStart` and `onSelfRangedBurstShotStart` (auger and chainsaw are Ranged actions) when holding any of `miningTool,axe,shovel,chainsaw`. Claw hammer and nailgun share `perkMiner69r` but are excluded on purpose.
  - Movement: prefix on `updateState`; target = owner position + 8 m up; `move(..., ignoreObsticles: true)` as vehicle mode does (`move` only ignores blocks when `ownerIsOnVehicle` or that flag is set). Vanilla's `onVehicleState` itself is not reused because its exit teleports to a rear follow spot, which can be inside rock.
  - No-clip is forced on during dig mode and the previous value restored on exit (vanilla drones are normally no-clip already).
  - Exit: if the drone is inside a solid block, teleport to the first open spot next to the owner (behind 1–3 m, above, sides), checked by block and line of sight; fallback the chest.
  - Only in Follow orders and Idle/Follow state; heal, stun, Stay and vehicles keep priority. Host-only again.
- Status: **user-tested 2026-12-25 on the Linux PC: "dig mode works".** Release zip `releases/BetterDroneBehavior_v1.1.0.zip`. Also installed on the Windows PC (seen 2026-12-26).

Not yet checked:
- the host-only multiplayer path (a client's buff reaching the server);
- how the drone handles walls behind you.
