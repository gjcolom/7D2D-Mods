# Izayo mini mod: handoff for the Windows PC

**Goal (user, 2027-01-01):** take the weapons listed below, and the fixes we made for them, out of Izayo's weapon pack. Build a small mod from them that works next to the other Izzy gun pack installed on the Windows PC. The code and packaging will be done on the Windows PC. This file is only the list and what each item needs.

- The source mod is Izayo (IZY) "7D3.0_Izayo_WeaponPack" (IZY_EWP_762packV2 1.1.0.4): https://www.nexusmods.com/7daystodie/mods/12005
- Our fixes are in `Izayo_WeaponPack/patch/7D3.0_Izayo_WeaponPack_zPatch/` (zPatch 1.4.2). Background for them is in `Izayo_WeaponPack/ANALYSIS.md`.
- All facts below were read from the Linux PC install (game V3.5.0 b16) on 2027-01-01.

**Public repo warning:** this repo (`gjcolom/7D2D-Mods`) is public. Izayo's files (Unity bundles, icons, XML, sounds) are third-party. The mini mod's packaged files must **not** be committed here. Only our own notes and our own fix code belong in the repo.

## 1. The list

"UK" is the upgrade-kit tag the gun accepts. "Recipe: no" means the gun only comes from loot or traders.

| # | Weapon | Item name | Tier (tag) | Ammo | Recipe | Model prefab in `IZY_AIO2_Weapon_Resources_Main.unity3d` | UK |
|---|---|---|---|---|---|---|---|
| 1 | VP70 Burst-Fire Pistol | `IZYgunT2PistolVP70BurstfireAutomaticPistol` | T2 | 9mm | yes | `IZY_Pistol_VP70` | UK3 |
| 2 | FN-57 AP Pistol | `IZYgunT3APPistolFiveSeven57` | T3 | 9mm | yes | `IZY_Pistol_FiveSevenAPpistol` | none |
| 3 | SKS Rifle | `IZYgunT2DeadEyeSniperRifleMarksManRifle762SKSrifle` | T2 | 7.62 | yes | `IZY_MMR_SKS` | UK3 |
| 4 | M1014 Shotgun | `IZYgunT3ShotgunAutoshotgunM1014benelliM4SG` | T3 | shells | yes | `IZY_Shotgun_M1014` | none |
| 5 | Rocket Flail (melee, stun baton) | `IZYmeleeweaponBatonIntelStunT4ElectricRocketFlail` | named T4, tagged T3 | none | no | `IZY_MELEE_RocketFlail` | none |
| 6 | Browning M2HB | `IZYgunT5AutomaticRifleHeavyMachinegunStationaryM2BrowningHB50cal` | named T5, no tier tag | .50 cal | no | `IZY_STWP_M2HBV2` | none |
| 7 | G36C Assault Rifle | `IZYgunT3AutomaticRifleCarbineG36C` | T3 | 7.62 | yes | `IZY_AR_G36C` | none |
| 8 | M1919 Stinger MG | `IZYgunT4AutomaticRifleLightMachinegunLMGANM2M1919StingerMG` | named T4, tagged T3 | 7.62 | no | `IZY_LMG_M1919` | none |
| 9 | AR-57 | `IZYgunT3APSubmachinegunSMGAR57` | T3 | 9mm | yes | `IZY_SMG_AR57` | none |
| 10 | T2 Upgrade Kit | `IZYmodTier2UpgradeKitUK2` (item modifier) | - | - | - | model parts inside each gun | fits guns tagged `Upgradable2` |
| 11 | T3 Upgrade Kit | `IZYmodTier3UpgradeKitUK3` (item modifier) | - | - | - | model parts inside each gun | fits guns tagged `Upgradable3` |
| 12 | Walther Automatic Shotgun | `IZYgunT2ShotgunAutoshotgunWaltherShotgunSG` | T2 | shells | yes | `IZY_SG_WaltherShotgun` | none |
| 13 | .50 cal ammo (for the M2) | `ammo50caliberBullet` (extends `ammo762mmBulletBall`) | - | - | no | - | - |

**Kits, for the user to decide:** of the chosen guns, only the **VP70** and the **SKS** accept a kit, and both take **UK3**. **None takes UK2**, so the T2 kit would do nothing in the mini mod unless the other pack's guns accept it. Kits are defined in `0-7D3.0_Izayo_Visible_Mods_V2_mod/Config/item_modifiers.xml`, not in the weapon pack. They also swap model parts (`Tier_0x_kit`) that exist only in IZY's models (ANALYSIS.md §F).

## 2. Where each piece lives (to extract)

**`7D3.0_Izayo_WeaponPack/`:**
- `Config/items.xml`: the 11 guns/melee and `ammo50caliberBullet`.
- `Resources/IZY_AIO2_Weapon_Resources_Main.unity3d`: every model is in this one shared bundle, so it must ship whole. `Resources/Addon_Muzzleflash.unity3d` also ships.
- `Config/buffs.xml` (134 buffs), `sounds.xml`, `item_modifiers.xml`, `gameevents.xml`, `blocks.xml`, `XUi/`: the guns use shared `IZY*` buffs and events (e.g. `IZY_Firing`, the holster/hands chain, and the M2's setup buffs). These must be traced per gun and brought along.
- `Config/recipes.xml`, `progression.xml`: recipes and crafting-skill unlocks for the 8 craftable guns.
- `Config/loot.xml`: each gun's own group (e.g. `groupWeaponsT2_PISTOL_VP70`, `groupWeaponsT3_SMG_AR57`, `groupWeaponsT3_SG_M4M1014`, `groupWeaponsT3_MG_G36C`, `groupWeaponsT2_SG_WaltherSG`, `groupWeaponsT3_PISTOL_FN57`, `groupWeaponsT2_SNIPER_SKS`, `groupWeaponsT4_MG_STINGER`), kit entries, and `group50CALammoSmall/Medium/Large`.
- `Config/traders.xml`: all 11 chosen weapons plus both kits, quality 1-6, and `.50 cal` count 5-10.
- `Config/Localization.csv`, `UIAtlases/ItemIconAtlas` (icons named after the items), `UIAtlases/UIAtlas`, `UIAtlases/Mui`.

**`0-7D3.0_Izayo_Visible_Mods_V2_mod/`:**
- The two kits (`item_modifiers.xml`). This file also holds per-gun mod overrides the guns rely on (silencer sounds, model groups, the M1014 tube-extender group).
- The fire, casing and bash sound bundles in `Resources/` (e.g. `IZY_All_Fire_Sounds.unity3d`).
- `buffs.xml` (24 buffs), `sounds.xml`, `Localization.txt`, and the atlases.
- We fixed one XML file in this mod (handoff §4.5). The fixed copy is in `Izayo_Visible_Mods_V2/`.

**DLL dependency:** `7D3.0_Izayo_WeaponRotationAndMoveFix` (`TestTinyMod.dll`). It pins `IZYCL` guns (only the M2) to the camera anchor, and the M2 does not work without it.

`0-7D3.0_Izayo_Visible_FPV_Gloves_V2_mod` and `7D3.0_Izayo_WeaponFixes` are also installed on Linux. Check on Windows whether the chosen guns need them.

## 3. Our fixes that apply to the chosen items

From zPatch 1.4.2. Everything else in the zPatch is for guns not on the list (Desert Eagle, Becker, Johnson, Lever Action, Thompson, M590 Chrome, M1911, AKM) and can be left out.

| Item | Fix | zPatch file |
|---|---|---|
| SKS | Aiming no longer shows "You cannot use that at this time" after a shot (removes the `!HasBuff IZY_Firing` requirement from Action1). ANALYSIS G2. | `Config/items.xml` |
| M1014 | Tube extender adds shells like vanilla (removes the pack's `IZY1014` group that cancelled them). User decision. ANALYSIS H1. | `Config/item_modifiers.xml` |
| M2 | Ammo count on the HUD (`Show_ammo_force="true"` on Action0). | `Config/items.xml` |
| M2 | Anchor keeper and skipping the game's re-seat on every shot: the gun stays lined up after firing. ANALYSIS §I. | `IzayoZPatch.dll` (`Source/IzayoZPatch.cs`), `IzayoZPatchSettings.xml` |
| M2 | Hold-R wheel while deployed: Undeploy plus ammo entries. Localization key `izypM2Undeploy`. | DLL, `Config/Localization.csv` |
| M2 and Rock Launcher | Only in red boss bags, 3% per bag, from loot stage 146 (`IZYP_ProbT4RareBoss`), with some .50 ammo. User decision 3. | `Config/loot.xml` |
| .50 cal ammo | `ammo` tag added (Lucky Looter Ammunition book). ANALYSIS A2. | `Config/items.xml` |
| .50 cal ammo | Loot gated like premium ammo (loot stage 88+), not 1 in 4 small ammo rolls at low stage. ANALYSIS B. | `Config/loot.xml` |
| All guns | Loot share: each class keeps its vanilla share, and pack guns split it with the vanilla gun. ANALYSIS C1. | `Config/loot.xml` |
| All `IZYG` guns | Duplicate-arms guard (`IZYP_RehideVanillaArms`). Cause found in code; the bug was never reproduced. ANALYSIS G3. | `Config/buffs.xml`, `Config/items.xml` |

The DLL checks items by tag (`IZYCL`, `M2HB`) and the buff `IZYGun_M2setup_Ready`. It keeps working if the item names stay the same.

## 4. Making it play nice with the Windows pack (checklist)

First find out which Izzy pack is on Windows: its folder names and versions. Then check for these conflicts:

1. **Same item names.** If the Windows pack already defines any of these items (e.g. `ammo50caliberBullet`, the kits), a second definition overwrites or duplicates it. Decide per item: reuse theirs, or rename ours with a prefix.
2. **Same buff, sound, loot-group and event names** (`IZY*`). Duplicates break or overwrite each other.
3. **Same bundle file name.** Two mods each shipping `IZY_AIO2_Weapon_Resources_Main.unity3d` with different content. Prefab names inside the bundle can also clash.
4. **Same sprite names** in the icon atlases.
5. **Load order.** Mods load in folder-name order. Our patch must load after whatever it patches.
6. **The anchor DLL.** The Windows pack may already ship `WeaponRotationAndMoveFix`. Don't load two copies.
7. **Kits:** see the decision in §1.

## 5. Open questions for the user

None of these are decided. Ask before building.

1. **The Windows pack:** which Izzy pack and version is on the Windows PC, and what are its folder names? The conflict checks in §4 depend on it.
2. **Item names:** rename items with a prefix, or keep Izayo's names? Keeping them clashes if the Windows pack defines the same items.
3. **Duplicates:** for items the Windows pack already has (e.g. `ammo50caliberBullet`, the kits), reuse theirs or ship ours?
4. **The T2 kit:** keep it? No chosen gun accepts it. It only helps if guns in the Windows pack are tagged `Upgradable2`.
5. **The T3 kit:** keep it for the VP70 and SKS only, or also for guns in the Windows pack?
6. **Loot and traders:** keep the zPatch loot approach (class share, M2 in boss bags only, gated .50 ammo), or simpler trader-only entries?
7. **Crafting:** keep the recipes for the 8 craftable guns? Tiers are inconsistent: the Rocket Flail is named T4 but tagged T3, the Stinger likewise, and the M2 is named T5 with no tier tag.
8. **Which fixes to carry over:** all of §3, or a subset? The duplicate-arms guard was never confirmed in game.
9. **Optional mods:** are `Izayo_Visible_FPV_Gloves_V2` and `Izayo_WeaponFixes` needed by the chosen guns, or left out?
10. **Sharing:** is the mini mod for personal and co-op use only? It redistributes Izayo's assets, so publishing it would need Izayo's permission. Either way, those assets stay out of this public repo.
