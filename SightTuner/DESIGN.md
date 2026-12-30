# Sight Tuner — design

Our own **troubleshooting mod** (the user's idea, 2026-12-29). Not a gameplay mod. It is not shipped inside the zPatch or any pack release. **Status: v1.0.0 user-tested 2026-12-29 (works on a vanilla pistol; no effect on the Izayo M2, see below). v1.1.0 adds `stune watch`, built and installed, untested.** Planned mod folder: `SightTuner/SightTuner/`. It is a Harmony DLL, so EasyAntiCheat must be off, as with our other DLL mods.

## Problem
Some modded guns (first case: the Izayo M2 Browning) aim with the sight out of line with the camera. The fix is XML values on the gun, but each guess costs a game restart. Sight Tuner lets you adjust those values live in game, see the result immediately, and get the final XML line from the log.

## Decisions (user, 2026-12-29)
- **Name:** Sight Tuner. Kept as its own mod, used for troubleshooting.
- **Opened from the console:** a command opens and closes an in-game panel.
- **Aim is forced on (ADS)** for the held weapon while the panel is up, so the sight can be watched while values change.
- **Look:** a plain debug panel (Unity IMGUI), not a game-style XUi window.
- **Tunes the FOV too**, besides the sight position.
- **Controls:** buttons to nudge each value in each direction (up, down, left, right…), plus a text field per value showing it, which also lets you type a value.

## What it tunes (grounded in the game code, V 3.5.0 b16)
All values sit on the gun's aim action (`Action1`, class `Zoom`, `ItemActionZoom`).

| Panel value | XML property | Game behaviour |
|---|---|---|
| Sight position X / Y / Z | `SightsCameraOffset` (or `ScopeCameraOffset` when a scope is fitted) | Read when the gun is equipped or its mods change. While aiming, each frame `ItemActionZoom` copies it to `vp_FPWeapon.AimingPositionOffset` (the gun's aim position relative to the camera). |
| Aim zoom (world FOV) | `Zoom_max_out` (and `Zoom_max_in`, the scroll-zoom limit; equal on guns without a zoom range) | Read on equip into `MaxZoomOut`/`MaxZoomIn`/`CurrentZoom`; the world camera's `fieldOfView` is set from `CurrentZoom` when aiming. Whole numbers. |
| Weapon render FOV | `WeaponCameraFOV` (optional; default is the game's weapon FOV) | **Re-read from the XML every frame** while aiming into `vp_FPWeapon.RenderingFieldOfView`. It controls how big and in what perspective the gun model is drawn, so it directly affects sight alignment. Whole numbers. |

Because the game rewrites the sight position and weapon render FOV every frame while aiming, Sight Tuner applies its values in a **Harmony postfix on `ItemActionZoom.OnHoldingUpdate`**, right after the game's own update. Aim zoom is set on the aim action's data and on the camera.

Axes (to confirm in game on the first test): X = left/right, Y = up/down, Z = toward/away from the camera.

## Forced aim
- `EntityAlive.AimingGun` is the aim state (an animator flag). Setting it does what right-click does: the aim pose, the camera FOV change, and `AimingSet` on the aim action.
- The game only changes it on aim-button press/release (`ItemActionZoom.ExecuteAction`) or in its own menus (inventory, map, sprint...). While a cursor window is open, `PlayerMoveController` skips player input entirely.
- Plan: when the panel opens, set aim on; **re-assert it every frame** while the panel is up (covers the console closing, etc.); set it off when the panel closes.
- If the held item has no `ItemActionZoom`, or the held item changes, the panel says so and forces nothing until a tunable gun is held again.
- To verify on the first test: pack guns use their own animator controller (`CustomController`); they are expected to follow the same aim flag, since right-click uses it.

## Panel (proposal)
- Header: held item name; which offset is active (iron sights or scope); where the current value comes from (the gun's XML, or a mod's `item_property_overrides`, e.g. a scope).
- One row per value: Sight X, Sight Y, Sight Z, Aim zoom, Weapon FOV. Each row: nudge buttons (◀ ▶ for X, ▲ ▼ for Y, toward/away for Z, − + for FOVs) and a text field showing the value; typing a value and pressing Enter applies it.
- Step size selector for the offsets (default 0.0001 / 0.001 / 0.01) and for the FOVs (1 / 5).
- **Reset:** back to the gun's values from the XML.
- **Log XML:** writes the finished lines for the patch to the log, e.g. `<property name="SightsCameraOffset" value="-.0004,-.031,0"/>`, saying which property goes on the item and which belongs in a mod override.
- Mouse cursor free while the panel is up, so the buttons can be clicked. Mouse look is frozen, which keeps the view still while tuning. **Build detail to verify:** how an IMGUI panel frees the cursor and blocks look input in this game version (e.g. the window manager's cursor-window state).

## Behaviour
- **Console command:** `sighttuner` (short alias to be chosen). Toggles the panel. `sighttuner off` closes it.
- Tuned values are kept **per item name for the session** (until Reset or game exit), so re-equipping or changing mods doesn't lose them. *Open question below:* whether they stay applied after the panel closes.
- Client-side only: nothing is sent to a server or saved to the item. In multiplayer it only changes your own view.

## Logging (always on, per the logging rule)
- Every line is prefixed `[ST]`.
- Panel open/close, with item name and starting values.
- Every value change: old → new.
- Reset, and the Log XML output.
- Warnings: no aim action on the held item, item changed while tuning.
- `SightTunerSettings.xml`: `LogLevel` (Verbose / Normal / Off, default Verbose), the step sizes, and the panel position.

## Answers (user, 2026-12-29)
1. Keeping tuned values after the panel closes is **an option**: a panel toggle "Keep tuned values after closing (this session)", default from `KeepAfterClose` in the settings (true). Off: values are dropped on close and the gun gets its XML values back.
2. `sighttuner` and `st` were both fine with the user, but **`st` is already the game's `settime`** (ConsoleCmdSetTime), so the short form is **`stune`** (checked unused).

## Built (v1.0.0, 2026-12-29)
- Panel = a `GUIWindow` subclass (the game's own IMGUI window class, like the F1 console), opened non-modal with `alwaysUsesMouseCursor = true`. The window manager then reports a cursor window open: `GameManager` shows the cursor and `PlayerMoveController` skips player input (`IsCursorWindowOpen`), so the aim button can't release the forced aim. Esc doesn't close non-modal windows in the game, so the panel closes itself on Esc (`PermanentActions.Cancel`).
- Forced aim: `GUIWindow.Update` (called each frame for open windows) sets `AimingGun = true` when it is off and `IsAimingGunPossible()`; it counts re-asserts and logs them on close, when aim is released.
- Values are applied by a postfix on `ItemActionZoom.OnHoldingUpdate`: offset into the aim data (`SightsCameraOffset`/`ScopeCameraOffset`), zoom into `MaxZoomOut/MaxZoomIn/CurrentZoom`, and while aiming into `vp_FPWeapon.AimingPositionOffset/RenderingFieldOfView` (+ `Refresh()`) and the camera `fieldOfView` (not for overlay scopes, not during the game's FOV lerp).
- Tuned per **setup key** = item name + the mods that supply any of the aim values (a scoped gun is tuned separately). XML baseline read the same way the game does (mods, cosmetic mods, then the item; `WeaponCameraFOV` mods only).
- Dropped values (Reset, keep-off close, `sighttuner drop`) are put back to the XML values the next time that setup is held.
- Log XML writes `set`/`append` lines depending on where each changed value comes from: item Action1, missing on the item, a mod's item override, or a mod's `*` override. Weapon FOV with no mod: explains it can't be set on the item.
- **Weapon FOV finding:** `WeaponCameraFOV` is only read through `ItemValue.GetPropertyOverride` (mod overrides); no vanilla config uses it. A gun's own XML can't set it.

## Test plan (v1.0.0)
1. Log: `[ST] Settings loaded`, `[ST] Sight Tuner v1.0.0 active (console: sighttuner / stune)`, no errors.
2. Hold a vanilla gun, F1, `stune`, close the console: panel shows, cursor free, gun goes to aim and stays there. Log: panel opened, held gun with XML values and sources, aim forced on.
3. Nudge each axis: the gun moves live; note which way + goes (X/Y/Z). Type a value + Enter. Change the step size.
4. Aim zoom out ±: the world zooms. Weapon FOV ±: the gun model changes size.
5. Log XML: lines appear. Reset: back to XML values.
6. Close (button and Esc): aim released. With keep on, right-click aim uses the tuned values; with keep off, the XML values.
7. M2 Browning: does forced aim work on a pack gun (custom animator)? Tune its sight.
8. Fit a scope: the panel shows a separate setup (ScopeCameraOffset).

## Not in scope
- Sight rotation: the game's aim offset is position only. A gun tilted by its animation can be lined up in the middle but not squared.
- Model or animation fixes (asset files).
- Writing XML files itself: it only logs the lines; we put them into a patch by hand.

## Test result v1.0.0 (user, 2026-12-29)
- Pistol: nudges moved the gun as intended.
- **M2 Browning: values applied (log shows X -0.0004 → 0.0596, Y -0.033 → 0.037, aim held, 0 re-asserts) but nothing moved.** The M2 isn't positioned by `vp_FPWeapon.AimingPositionOffset`. Its model has two complete rigs with their own animators (`Cont_02` carried, `Cont_01` deployed after the 12.4 s `IZYGun_M2setup_Timer`), kept by the pack's IzayoUtils DLL (`RestoreCustomWeaponAnimatorController`).
- The user's screenshots: aligned when deployed and aimed; after firing (right-click held) the gun drops to an awkward pose and stays; the same pose shows with the pause menu open (aim off). Two hypotheses: (1) firing switches the aim flag off; (2) the deployed rig's animator leaves its aim pose after firing while aim stays on.

## v1.1.0: `stune watch` (user OK 2026-12-29)
- Harmony prefix/postfix on the `EntityAlive.AimingGun` setter (the only writer of the aim animator flag in the game code; `AvatarController.SetAiming` has no callers). Logs each real change for the local player with the calling methods (stack trace, 6 frames).
- In the `ItemActionZoom.OnHoldingUpdate` postfix (every frame while a gun is held): aim changes not made through the setter ("seen by poll"), and every animator under the held item transform whose state changed: per layer the current clip(s) and weight, the next clip in a transition, and the true bool parameters.
- All lines are `[ST] [watch t+N.NNs] ...`, only while on (`stune watch` toggles; `on`/`off` explicit).
- Test: hold the M2, `stune watch`, deploy (aim until ready), keep right-click held, fire one burst, release, then `stune watch off`.
