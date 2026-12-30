# Sight Tuner (troubleshooting tool)

Tune a gun's aim values live in game: sight position, aim zoom, weapon FOV. Then get the XML lines for a patch from the log. Made for fixing modded guns whose sights don't line up. It is not a gameplay mod.

- **Open/close:** F1 console, `sighttuner` (short: `stune`). Then close the console.
- **While the panel is open,** the held gun is held aimed. The mouse works on the panel, and mouse look is frozen.
- **Rows:**
  - Left/Right (X), Down/Up (Y) and Back/Forward (Z) move the gun relative to the camera.
  - Aim zoom out/in is the world FOV when aiming (`Zoom_max_out` / `Zoom_max_in`).
  - Weapon FOV is how the gun model is drawn (`WeaponCameraFOV`).
  - Each row has nudge buttons, and a field you can type into: press Enter to apply.
- **Step size:** pick it at the top. The choices are set in `SightTunerSettings.xml`.
- **Reset:** back to the gun's XML values.
- **Log XML:** writes the lines that make the current values permanent to the game log (`[ST]` lines).
- **Keep tuned values after closing:** keeps them applied for the session (until Reset, `sighttuner drop`, or game exit).
- **Esc or Close** closes the panel.

**Watch (diagnostics):** `stune watch` (or `stune watch on|off`) logs every aim on/off change with the game code that caused it, and every change of the held gun's animator state (clip per layer, true bool parameters). Off by default; switch it off when done.

A gun with a scope, or another mod that changes these values, is tuned separately from the same gun without it.

Note: the game reads `WeaponCameraFOV` only from a mod's `item_property_overrides` (an attachment such as a scope), never from the gun itself.

Client-side only; nothing is saved to items or sent to a server. Harmony DLL: EasyAntiCheat must be off.

Build: `cd Source && dotnet build -c Release` (the DLL lands in the mod folder).
