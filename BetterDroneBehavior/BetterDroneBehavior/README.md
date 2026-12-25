# Better Drone Behavior

**What it fixes:** the drone parks wherever it is when it gets within 5 m of you, often right in front of your gun.

**How it works now:**
- **While you use a weapon or tool** (shoot, swing, power attack, aim down sights, mine or chop):
  - If the drone is in front of you, it moves to one of vanilla's follow spots behind you.
  - It doesn't park while it is still in front of you.
  - Your crosshair on the drone doesn't freeze it in place.
- **About 4 s after your last action,** it behaves normally again. It holds still when you look at it, so you can interact.
- **Dig mode:** while you use a pickaxe, axe, auger, shovel or chainsaw, the drone flies straight up and hovers about 8 m above you, through rock if needed (like when you drive). About 3 s after you stop it comes back. If it ended up inside rock, it is placed at an open spot next to you. This stops it from swallowing your swings in tight spaces (its invisible interaction box is 2.5 m wide).
- **Follow distance:** it stops at 5 m and starts following again above 10 m (vanilla: 7 m). With enemies near, vanilla uses 10 m, so that becomes 10/15 m.
- **Unchanged:**
  - The stun and heal mods: they act first, then hand back to these rules.
  - Stay orders.
  - Vehicles, underwater, and pathfinding.

## Install
Copy the folder into `Mods/`. **EAC must be off** (Harmony DLL).

**Multiplayer:** the drone AI runs on the host/server, so the host needs the mod. The XML part (the buffs) is sent to joining players automatically. If testing shows clients' drones don't react, everyone installs it.

## Settings
- **`BetterDroneBehaviorSettings.xml`:** every behavior has an on/off switch (dig mode: `DigMode`, plus its hover height and speed). You can also set the "in front of you" angle (70°) and the resume gap (5 m). Set `Log` to `true` to see `[BDB]` lines whenever the mod moves the drone.
- **How long it keeps repositioning after your last action:** this is the buff duration in `Config/buffs.xml` (`buffBDBCombatActivity`, 4 s; dig mode: `buffBDBDigging`, 3 s).
- **Which tools trigger dig mode:** the tag list in `Config/entityclasses.xml` (`miningTool,axe,shovel,chainsaw`).

The log shows `[BDB] Settings loaded: ...` and `[BDB] Better Drone Behavior v1.1.0 active` at startup.

## Hooks
Harmony patches on `EntityDrone`:
- `idleState`: a prefix, plus a transpiler that swaps `FollowDistance + 2` for the resume gap.
- `followState`: a postfix.
- `onInterruptState`: a prefix.

If an update changes `idleState`, the log says `[BDB] idleState: expected 1 ...`.

Dig mode: a prefix on `EntityDrone.updateState`. While the dig buff is active it moves the drone itself (obstacles ignored, like vanilla's vehicle mode) and skips the normal states. Heal, stun, stay orders and vehicles keep priority.

## Build
From `Source/`, run `dotnet build -c Release`, then delete `Source/obj` and `Source/bin`.
