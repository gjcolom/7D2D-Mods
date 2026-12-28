# 7 Days To Die — third-party mod fixes

Unofficial ports of other authors' mods to the current game build. The DLL mods shipped
only as compiled DLLs, so their `src/` is ILSpy-decompiled source with our fixes applied.
These are for personal use; the mods belong to their authors.

Each mod folder contains:

- `src/` — the fixed, buildable project
- `original/` — the original shipped DLL (and pdb), plus the untouched decompiled versions of every file we changed
- `fix.diff` — exactly what we changed

## Build and install

```bash
cd ForgeFromContainers/src   # or SimpleTransistors/src
dotnet build -c Release
```

Copy the DLL from `bin/Release/<framework>/` over the one in
`/mnt/data/Steam/steamapps/common/7 Days To Die/Mods/<ModName>/`.
The `.csproj` files point at the game's `7DaysToDie_Data/Managed` and `Mods/0_TFP_Harmony` folders by absolute path.

After a game update, rebuild first: compiler errors show which game APIs changed.
Also check that every `override` still overrides (no `CS0114` warnings), because the
decompiler turns broken overrides into `virtual` methods that the game never calls.

## ForgeFromContainers 1.0.2 (author: demo7up)

**Symptom:** thousands of `Field not found: ItemValue .ItemStack.itemValue` errors whenever the crafting window was open.

**Fixes:**
- `ItemStack.itemValue` is now a property, not a field. Recompiling fixed this.
- Containers were reworked. `ITileEntityLootable` → `TEFeatureStorage`.
- Container slots are now read through `.ItemGrid.items`. This replaces `.items` on storage and `GetSlots()` on `Bag`.
- `bPlayerStorage` → `ItemGrid.PlayerOwned`.

## SimpleTransistors 0.1.0 (author: botikacode)

**Symptom:** `Parent class vtable failed to initialize ... TileEntityTransistorBase` at startup, so the whole mod failed to load.

**Fixes:**
- `StreamModeRead` and `StreamModeWrite` moved out of `LogLibrary`, so the old `read()`/`write()` overrides no longer matched.
- `TileEntityTransistorBase.read`/`write` are real `override`s again, and the raw numbers in the stream-mode checks are now named values.
- `TileEntity_InstantiateFromRead_Patch` also uses the named stream-mode value now.

## 0-7D3.0_Izayo_Visible_Mods_V2_mod (IZY_20MMVMV2_R 1.1.0.4, author: IZY)

This fix is XML-only, so there is no `src/`. `Config/sounds.xml` is the fixed file; copy it over the mod's `Config/sounds.xml`.

**Symptom:** at world load, `XML loader: Loading and parsing 'sounds.xml' failed` with `An item with the same key has already been added. Key: ui_denied`. Sound loading stopped at that point.

**Fix:** the mod appends a silent `ui_denied` sound, but vanilla now defines one too. Added `<remove xpath="/Sounds/SoundDataNode[@name='ui_denied']" />` before the append. The mod's silent version still wins, as the author intended.

## 7D3.0_Izayo_WeaponPack (IZY_EWP_762packV2 1.1.0.4, author: IZY): standalone patch mod

This is a **separate patch mod**, not a modified copy, so it can be passed on to others. It lives in `Izayo_WeaponPack/patch/7D3.0_Izayo_WeaponPack_zPatch/`.

- **Install:** copy the folder into `Mods/`. The folder name makes it load right after the pack.
- **Uninstall:** delete the folder.
- **Docs:** `Izayo_WeaponPack/ANALYSIS.md` has the findings and decisions. The patch's own `README.md` is the user-facing summary.

**What it fixes:**
- **Perk and book tags:** the single Desert Eagle .50 fires .44 but got Pistol Pete instead of Magnum Enforcer. The .50 cal ammo was missing the `ammo` tag.
- **Tier loot balance:** the pack's guns had buried the vanilla weapon classes. Each class now keeps its vanilla share, and pack guns split it.
- **.50 cal ammo gating:** it now starts at loot stage 88, like AP ammo.
- **Rare red-bag drops** for the M2 Browning and Rock Launcher.
- **Upgrade-kit bonus bugs:** the Lever Action tag mismatch, and the M1911, M590 Chrome and AKM T3-kit bonuses.
- **Handling (1.1.0):** false aim warning on the SKS, Johnson and Lever Action; Becker F press ignored after a reload; duplicate arms.

**Deferred:** letting the upgrade kits work on vanilla guns.

## ZZ_ModPatch_3.4 (ZZ_ModPatch_34, author: the user): own Harmony DLL, with source

Fixes three crashes in vanilla V3.4.0 code:
- Boss quests (AEC) stall when the boss dies.
- All zombies freeze after a porta-potty or manhole hatch reaches 1 HP.
- The quest owner stays stuck at the rally point on big POIs.

**Versions:**
- `archive/ZZ_ModPatch_3.4_v1.2.0.zip` is the version from the other PC.
- `ZZ_ModPatch_3.4_v1.2.1.zip` adds the log line `[ModPatch34] Prevented zombie pathfinding crash: ...` whenever the freeze fix fires.

**Install:** copy the `ZZ_ModPatch_3.4` folder from the zip into `Mods/`.

## Make Crafting Relevant Again (author: the user), Light Crafting Overhaul

Two sibling mods. The rules are in `MakeCraftingRelevantAgain/DESIGN.md`.
- **`MakeCraftingRelevantAgain_ModQuality`** (XML, EAC safe): crafted item-mod quality follows your perk level (perk 0 = Q1 … perk 5 = Q6), and cost scales with quality.
- **`MakeCraftingRelevantAgain_CraftedBonuses`** (Harmony DLL, EAC off, everyone installs): crafted weapons and tools roll bonus attributes like loot, plus guaranteed extras from the governing perk.

**Install:** copy either folder or both into `Mods/`. **Uninstall:** delete the folder. Items that were already crafted keep their quality and attributes.

## Better Drone Behavior (author: the user)

The drone moves out of your line of fire while you use a weapon or tool, and holds still a few seconds after you stop so you can interact with it. Follow distance: stops at 5 m, resumes above 10 m. Harmony DLL, EAC off. The host needs it. Details: `BetterDroneBehavior/DESIGN.md`.

## Discard Loot Bag (author: the user)

Adds a Discard button (trash icon) to temporary containers: zombie loot bags, dropped bags, airdrops, and world containers that vanish or stop being storage once emptied (loot piles, trash piles, bags, safes, mailboxes...). One click drops every unlocked stack to the ground, as if you dragged each one out, so you can still pick things up before they despawn. An emptied container's window closes and the container goes away, as with Take All. Never on player storage, vehicles, drones or death backpacks. Harmony DLL, EAC off; every player installs it. Details: `DiscardLootBag/DESIGN.md`. Release zip: `DiscardLootBag/releases/`.
