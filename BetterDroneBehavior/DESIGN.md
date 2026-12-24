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
v1.0.0 is built and installed 2026-12-24. **User-tested in single player on 2026-12-24: "a massive improvement".** The full version is kept, not the nudge-only fallback. Release zip: `releases/BetterDroneBehavior_v1.0.0.zip`.

Not yet checked:
- the host-only multiplayer path (a client's buff reaching the server);
- how the drone handles walls behind you.
