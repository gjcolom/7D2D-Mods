# Izayo Weapon Pack: Loot and Tag Patch (unofficial)

A patch (XML plus one small Harmony DLL) for **IZY_EWP_762packV2** (the `7D3.0_Izayo_WeaponPack` mod folder) and its upgrade kits (from `0-7D3.0_Izayo_Visible_Mods_V2_mod`). It does not modify the original mods. Built and checked against 7 Days To Die **V 3.4.0 (b10)**.

The mod being patched, by Izayo (IZY), is on Nexus Mods: <https://www.nexusmods.com/7daystodie/mods/12005>

## Install

1. Copy the `7D3.0_Izayo_WeaponPack_zPatch` folder into your game's `Mods/` folder.
2. **Keep the folder name.** Mods load in folder-name order, and this name makes it load right after `7D3.0_Izayo_WeaponPack`.
3. Requires `7D3.0_Izayo_WeaponPack`, `0-7D3.0_Izayo_Visible_Mods_V2_mod` and `7D3.0_Izayo_WeaponRotationAndMoveFix`. Like those mods, it needs EAC off.

**To uninstall:** delete the folder.

Loot changes apply to containers that haven't generated loot yet. Already-opened containers keep their contents until they respawn.

## What it changes

### Perks and books
- **Desert Eagle .50 (single):** it fires .44 Magnum but was set up as a 9mm gun, so it got Pistol Pete books instead of **Magnum Enforcer**. It now uses Magnum Enforcer books and the Enforcer armor reload bonus, like the vanilla Desert Vulture.
- **.50 cal ammo** now counts as ammo for the Lucky Looter "Ammunition" book (+20% found).
- **Johnson M1941:** fixed its crafting-skill unlock entry, which pointed at the PSG-1.

### Weapon loot
- **Before:** the pack added every gun and upgrade kit to the weapon loot tables as its own extra choice. At Tier 2 and Tier 3 that buried the vanilla weapon types: all vanilla guns together dropped to about a third of weapon drops.
- **Now:** each weapon type keeps its vanilla share per tier, and pack guns of that type and tier split it with the vanilla gun(s). For example, a Tier 2 handgun drop is now one of: .44 Magnum, Webley, M1911, VP70, MP5 or Thompson.
- Perk bonuses that raise the drop rate of your weapon type (e.g. Gunslinger for handguns) now apply to pack guns too.
- Upgrade kits are unchanged; they stay in weapon loot the way the pack has them.

### .50 cal ammo loot
- **Before:** small stacks of .50 cal could drop from day one and took about a quarter of small ammo drops.
- **Now:** it appears from **loot stage 88**, the same as vanilla armor-piercing ammo. Machine Gunner and Dead Eye loot perks boost it, as they do 7.62.

### Rare boss-bag drops
From **loot stage 146**, each **red boss loot bag** has a **3%** chance to contain one of these:
- **M2 Browning**, with 20–40 rounds of .50 cal
- **Rock Launcher**, with 2–4 rocks

Red bags drop from Demolishers, zombie bears, dire wolves, mutated boars and Grace. Before this patch, both weapons were trader-only.

### Upgrade kit fixes (Tier 3 kit)
- **Lever Action:** the kit's +32 damage bonus never applied because of a tag mismatch. Fixed.
- These guns accepted the Tier 3 kit but only got its −20% hip-fire spread. They now also get:

  | Gun | Damage | Other bonuses |
  |---|---|---|
  | M1911 | +12 | +3 rounds, less wear |
  | M590 Chrome | +8 per pellet | +15 RPM, less wear |
  | AKM | +20 | less wear, less spread, better handling |

### Handling fixes (1.1.0)
- **SKS, Johnson M1941 and Lever Action:** firing while holding aim no longer shows "You cannot use that at this time". Aiming was blocked for 0.8 seconds after each shot; that block is gone.
- **Becker shotgun:** F no longer gets ignored for a few seconds after a reload. The gun still needs a **tap of F after every shot** to chamber the next round, as its author intended (the Tier 2 upgrade kit removes this).
- **Duplicate arms:** the game's normal arms could reappear on top of a pack weapon's own arms after a weapon swap or a mod change. They are now hidden again about half a second after the weapon comes out.

### Mod fixes (1.2.0)
- **M1014 tube extender:** now adds shells like on every other shotgun (+2 to +12 by mod quality). The pack had cancelled the extra shells on this gun and given a faster reload instead; that bonus is gone.
- **M1 Thompson silencer:** now sounds silenced (it borrows the AR-57's silenced sound). The silencer model still doesn't show on this gun; that is in the pack's 3D model and can't be fixed from XML.

### Camera anchor keeper (1.3.0 and 1.3.1, DLL)
- **M2 Browning (and any pack gun pinned to the camera):** after its first shot, or when you load in holding it, the gun dropped into a crooked, misaligned pose and stayed that way until you swapped weapons. The game re-creates the gun's model in the player's hand, and the pack's `7D3.0_Izayo_WeaponRotationAndMoveFix` only re-pins it to the camera when you change items. The patch puts it back on the camera anchor whenever that happens.
- **1.3.1:** the game also pulled the M2 back into the hand on every shot (each shot changes the toolbelt, and the game then re-seats any held model that isn't in the hand), restarting its draw animation, so the gun vanished off-screen while firing. The patch now skips that re-seat while the gun is already on the camera anchor.
- Settings in `IzayoZPatchSettings.xml`: `AnchorKeeper` (on/off), `LogLevel`. Log lines start with `[IZYP]`.

### M2 Browning usability (1.4.0, wheel fixed in 1.4.1–1.4.2)
- **Ammo count:** the HUD now shows how many .50 rounds you carry. The M2 fires straight from your toolbelt and backpack, and the game hid the count for that kind of gun.
- **Undeploy:** once deployed, hold **R** until the wheel appears, then pick **Undeploy** (run icon). A quick tap of R, or letting go with nothing highlighted, does nothing, so a stray reload press can't undeploy you. The wheel also lists the .50 ammo (picking it does nothing). The gun goes back to its carried state at once, and you can move again. Before this, swapping items was the only way out. The wheel only changes while the M2 is deployed.

### 1.5.0: brakes, Walther sights, mod slots, upgrade kits
Worked out and tested on the user's Windows PC (in a separate mini mod), then brought into this patch.
- **Magenta muzzle brakes and chokes (DLL):** on the SKS, AR-57, G36C and Walther the brake (and the Walther's choke) has an empty material slot in the model, which the game draws bright magenta. XML can't fix that, so the DLL gives those parts a plain dark metal material (or the AR-57's own brake material) when the gun is put in your hand. It covers any pack gun with the same fault.
- **Walther sights:** the reflex sight and the 2x and 4x scopes sat too high when aiming, because the pack has no sight position for this gun. Fixed on the gun, so all three line up.
- **Mod slots by tier:** vanilla and Izayo weapons of the same tier get the same slots, by quality 1 to 6: T0 1-6, T1 2,2,3,4,5,6, T2 3,3,3,4,5,6, T3 and up 4,4,4,4,5,6. Covers guns, bows, launchers and melee weapons. No weapon loses slots. Weapons you already own keep their old count until you combine one with another of the same weapon.
- **Upgrade kits fit every gun,** still one kit per gun. Guns with a kit bonus of their own keep it. The others get a general bonus: T2 kit +10% damage and 25% slower wear, T3 kit +20% damage and 50% slower wear. With a T2 kit, the SKS, M1 Thompson and PSG1 keep their normal stock (their models have no T2 part). Bows, crossbows and launchers don't take kits. The kit descriptions say so.

## Files

| File | Contents |
|---|---|
| `Config/items.xml` | Tag fixes (single tags added or removed only), handling fixes, Walther sight position, mod slots by tier |
| `Config/buffs.xml` | Helper buff for the duplicate-arms fix |
| `Config/loot.xml` | Loot changes |
| `Config/item_modifiers.xml` | Upgrade kit bonuses and kits on every gun, M1014 tube extender, Thompson silencer sound |
| `Config/progression.xml` | Johnson unlock entry |
| `Config/Localization.csv` | "Undeploy" wheel text, upgrade kit descriptions |
| `IzayoZPatch.dll`, `Source/` | M2 camera anchor keeper and undeploy wheel, muzzle brake material fill (`MuzzleBrakeMaterial.cs`, shared with the Izzy Mini mod) (Harmony) |
| `IzayoZPatchSettings.xml` | DLL settings |
