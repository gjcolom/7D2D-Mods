# Handoff to the Linux PC

**Done on the Linux PC 2027-01-02: all four parts are in zPatch 1.5.0** (built, installed, not yet tested on Linux). The user tested the mod slots and kits on Windows; they are XML only, so they left no log lines. See `Izayo_WeaponPack/ANALYSIS.md` §J.

| Part | Kind of change | Tested in game on Windows |
|---|---|---|
| [Purple muzzle brake](#purple-muzzle-brake-sks-and-three-other-guns) | DLL | Yes |
| [Walther sights](#walther-sights) | XML | Yes |
| [Mod slots by tier](#mod-slots-by-tier) | XML | Not yet |
| [Upgrade kits on every gun](#upgrade-kits-on-every-gun) | XML | Not yet |

# Purple muzzle brake (SKS and three other guns)

Written 2027-01-01 on the Windows PC. **Status: fixed and tested there the same day, in the mini mod. The Linux PC only needs to copy the fix into the zPatch.**

## What to do on the Linux PC

1. Copy `IzzyMini/ZZ_NewIzzyGuns/Source/MuzzleBrakeMaterial.cs` into the zPatch's DLL source. It is self-contained (namespace `IzzyMuzzleBrake`, no dependency on other mini mod code) and only needs the DLL to call Harmony's `PatchAll` on its assembly.
2. Build, then run the test list below.

**How it works:** a postfix on `SetInRightHand` of `AvatarMultiBodyController` and `LegacyAvatarController` looks at held items tagged `CustomController`. It fills empty material slots on renderers named `muzzleB_*` or `choke_*`, including inactive ones.

**Material used:** the gun's own `muzzle_brake_Base_color` if it has one (AR-57). Otherwise a plain dark metal, made from a `Standard` material already on the gun with its textures removed.

**Log line, once per gun:** `[IzzyMuzzleBrake] <item>: filled N empty material slot(s) with '<material>'`

**Test result on Windows:**
- The user confirmed that the SKS muzzle brake looks good.
- The log shows the slots filled on the SKS (2), AR-57 (2), G36C (2) and Walther (4), with no errors. The user reported no purple parts on those guns, but did not comment on each one.

## Cause (read from the bundle)

The muzzle brake's renderer has **one material slot and it is empty** (`m_FileID 0, m_PathID 0`). Unity draws that as bright magenta. It is not a wrong texture path, so **no XML edit can give it a material**. The XML only switches the part on and off.

Read with UnityPy 2027-01-01 from `7D3.0_Izayo_WeaponPack/Resources/IZY_AIO2_Weapon_Resources_Main.unity3d` (pack 1.1.0.4, Unity 2022.3.29f1).

| Gun | Prefab | Parts with no material |
|---|---|---|
| SKS | `IZY_MMR_SKS` | `muzzleB_A1`, `muzzleB_3rdPV_1` |
| AR-57 | `IZY_SMG_AR57` | `muzzleB_A1`, `muzzleB_3rdPV_1` |
| G36C | `IZY_AR_G36C`, `IZY_AR_G36C_DRUMMAG` | `muzzleB_A1`, `muzzleB_3rdPV_1` |
| Walther shotgun | `IZY_SG_WaltherShotgun` | `muzzleB_A1`, `muzzleB_3rdPV_1`, `choke_A1`, `choke_3rdPV` |

- `_A1` is the first-person part and `3rdPV` the third-person one. Fix both.
- SKS paths: `0_FPV/Repos_0/Repos_1/Repos_2/GUNFREE/SKS_MAIN/Barrelgroup/muzzleB_A1` and `0_3rdPV/SKS_MAIN/muzzleB_3rdPV_1`.
- Brakes with a material: VP70, FN-57, M1919, M2. The M1014 has no muzzle brake or choke part with a renderer.
- **Only the mini mod's 10 weapons were scanned.** Other guns in the pack may have the same fault.
- Empty slots also exist on M1919 `bulletF` parts and on M2 `M2HB` / `PIVOT_ROD` parts. Nobody has reported those as purple, so look in game before touching them.

## Test

1. SKS with the muzzle brake mod: first person, third person, and after switching views.
2. The same on the AR-57, G36C and Walther, plus the Walther with a choke.
3. SKS with a silencer, and with no barrel mod: unchanged.

## Good to know

- The fix covers every `CustomController` gun, so other guns in the full pack with an empty brake or choke slot are fixed too.
- Izayo's assets must not go in this public repo. The fix needs none.
- Editing the bundle would also work, but would mean passing around a changed 1 GB third-party file.
- The mini mod itself is described in `IzzyMini/README.md`.

# Walther sights

**Status: tuned with the Sight Tuner and confirmed in game by the user on the Windows PC, 2027-01-01.**

**Problem:** with a reflex sight or a scope on the Walther Automatic Shotgun, the gun sat too high when aiming, so the red dot was well above the crosshair.

**Cause:** Izayo's pack has no sight position (`ScopeCameraOffset`) for this gun, neither on the gun nor in any sight mod, so the game uses `0,0,0`. His other guns get one per sight, through `item_property_overrides`.

**Fix:** add this to the zPatch's `Config/items.xml`:

```xml
<append xpath="/items/item[@name='IZYgunT2ShotgunAutoshotgunWaltherShotgunSG']/property[@class='Action1']">
	<property name="ScopeCameraOffset" value=".0004,-.03,0"/>
</append>
```

- It is set on the gun, so it covers the reflex sight and the 2x and 4x scopes together. The value was tuned with the reflex sight; the user checked that the scopes line up with it too.
- The iron sights use `SightsCameraOffset` and were already fine. Leave them alone.
- The 8x scope has no part on the Walther's model. The mini mod blocks it on this gun.

**Test:** aim the Walther in first person with the reflex sight, the 2x scope, the 4x scope and no sight.

# Mod slots by tier

**Status: written 2027-01-01 on the Windows PC and installed there in the mini mod (0.4.0), but not yet tested in game.** The XML below was checked offline against vanilla plus Izayo's full pack and the zPatch. Wait for the Windows result before relying on it.

**What the user wants:** vanilla weapons get as many mod slots as modded ones of the same tier.

| Tier | Slots at quality 1 to 6 |
|---|---|
| T0 | 1, 2, 3, 4, 5, 6 |
| T1 | 2, 2, 3, 4, 5, 6 |
| T2 | 3, 3, 3, 4, 5, 6 |
| T3, T4, T5 | 4, 4, 4, 4, 5, 6 |

It covers guns, bows, launchers and melee weapons, both vanilla and Izayo's. Tools and turrets stay as they are. No weapon loses slots.

Add to the zPatch's `Config/items.xml`. T0 weapons of Izayo's are left out because they already match.

```xml
<set xpath="/items/item[
	@name='meleeWpnBladeT0BoneKnife' or
	@name='meleeWpnClubT0WoodenClub' or
	@name='meleeWpnBatonT0PipeBaton' or
	@name='meleeWpnSpearT0StoneSpear' or
	@name='meleeWpnSledgeT0StoneSledgehammer' or
	@name='meleeWpnKnucklesT0LeatherKnuckles' or
	@name='gunHandgunT0PipePistol' or
	@name='gunShotgunT0PipeShotgun' or
	@name='gunRifleT0PipeRifle' or
	@name='gunMGT0PipeMachineGun' or
	@name='gunBowT0PrimitiveBow'
	]//passive_effect[@name='ModSlots']/@value">1,2,3,4,5,6</set>
<set xpath="/items/item[
	@name='meleeWpnBladeT1HuntingKnife' or
	@name='meleeWpnBladeT1CandyKnife' or
	@name='meleeWpnClubT1BaseballBat' or
	@name='meleeWpnClubT1CandyClub' or
	@name='meleeWpnSpearT1IronSpear' or
	@name='meleeWpnSledgeT1IronSledgehammer' or
	@name='meleeWpnKnucklesT1IronKnuckles' or
	@name='gunHandgunT1Pistol' or
	@name='gunShotgunT1DoubleBarrel' or
	@name='gunRifleT1HuntingRifle' or
	@name='gunMGT1AK47' or
	@name='gunBowT1WoodenBow' or
	@name='gunBowT1IronCrossbow' or
	@name='IZYgunT1ShotgunRevolvershotgunBeckerRevolvingshotgun' or
	@name='IZYgunT1DeadEyeSniperRifleMarksManRifle22LRRemintonModel121Remi22' or
	@name='IZYgunT1AutomaticRifleLongRifleAssaultRifleM16A1AR15Burst' or
	@name='IZYgunT1AutomaticRifleCarbineAssaultRifleAKM'
	]//passive_effect[@name='ModSlots']/@value">2,2,3,4,5,6</set>
<set xpath="/items/item[
	@name='meleeWpnBatonT2StunBaton' or
	@name='gunHandgunT2Magnum44' or
	@name='gunShotgunT2PumpShotgun' or
	@name='gunRifleT2LeverActionRifle' or
	@name='gunMGT2TacticalAR' or
	@name='IZYgunT2MagnumPistolWebley357Revolver' or
	@name='IZYgunT2PistolHeavyPistolM1911A1single' or
	@name='IZYgunT2PistolVP70BurstfireAutomaticPistol' or
	@name='IZYgunT2SubmachinegunSMGM1Thompson' or
	@name='IZYgunT2SubmachinegunSMGHKMP5' or
	@name='IZYgunT2BoomstickM1897TrenchGUNPumpShotgun' or
	@name='IZYgunT2BoomstickChromePumpShotgun' or
	@name='IZYgunT2ShotgunAutoshotgunWaltherShotgunSG' or
	@name='IZYgunT2DeadEyeSniperRifleMarksManRifle762SKSrifle' or
	@name='IZYgunT2DeadEyeSniperRifleMarksManRifle556Mini14rifle' or
	@name='IZYgunT2AutomaticRifleCarbineRifleAssaultRifleCAR15M4AR15'
	]//passive_effect[@name='ModSlots']/@value">3,3,3,4,5,6</set>
<set xpath="/items/item[
	@name='meleeWpnBladeT3Machete' or
	@name='meleeWpnClubT3SteelClub' or
	@name='meleeWpnSpearT3SteelSpear' or
	@name='meleeWpnSledgeT3SteelSledgehammer' or
	@name='meleeWpnKnucklesT3SteelKnuckles' or
	@name='gunHandgunT3SMG5' or
	@name='gunHandgunT3DesertVulture' or
	@name='gunShotgunT3AutoShotgun' or
	@name='gunRifleT3SniperRifle' or
	@name='gunMGT3M60' or
	@name='gunExplosivesT3RocketLauncher' or
	@name='gunBowT3CompoundBow' or
	@name='gunBowT3CompoundCrossbow' or
	@name='IZYgunT3DWAkimboDualPistolsMagnumDesertEaglesDEagle' or
	@name='IZYgunT3MagnumPistolDesertEagle50AE' or
	@name='IZYgunT3APPistolFiveSeven57' or
	@name='IZYgunT3APSubmachinegunSMGAR57' or
	@name='IZYgunT3ShotgunAutoshotgunM1014benelliM4SG' or
	@name='IZYgunT3ShotgunFullAutoshotgunAA12' or
	@name='IZYmeleeweaponBatonIntelStunT4ElectricRocketFlail' or
	@name='IZYmeleeweaponT4BladeSwordGladius' or
	@name='IZYMeleeT4BoneBreakerMaceSledgeHammer' or
	@name='IZYgunT3SniperRifleHeavyRifleHKPSG1' or
	@name='IZYgunT3SniperRifleMarksmanRifleJohnsonRifleM1941' or
	@name='IZYgunT3AutomaticRifleCarbineG36C' or
	@name='IZYgunT3AutomaticRifleLightMachinegunM240MGLMG' or
	@name='IZYgunT4AutomaticRifleLightMachinegunLMGANM2M1919StingerMG' or
	@name='IZYgunT5AutomaticRifleHeavyMachinegunStationaryM2BrowningHB50cal'
	]//passive_effect[@name='ModSlots']/@value">4,4,4,4,5,6</set>
```

**Weapons already owned:** the game saves the slot count on each item, so they keep the old count. Combining one with another of the same weapon recalculates it. The user is fine with that, so no DLL work is needed. The game only combines them if at most one of the two has mods installed.

**Test:**
1. Spawn a new quality 6 vanilla gun (6 slots) and a quality 1 T3 gun (4 slots).
2. Combine an old gun with another of the same type. It should get the new count and keep its installed mods.

# Upgrade kits on every gun

**Status: same as the mod slots: installed on Windows, not yet tested in game.**

**What the user wants:** the T2 and T3 kits fit all guns, one kit per gun. Guns without a kit bonus of their own get a general one:

| Kit | Damage | Wear |
|---|---|---|
| T2 | +10% | 25% slower |
| T3 | +20% | 50% slower |

Add to the zPatch's `Config/item_modifiers.xml`:

```xml
<set xpath="/item_modifiers/item_modifier[@name='IZYmodTier2UpgradeKitUK2' or @name='IZYmodTier3UpgradeKitUK3']/@installable_tags">gun</set>
<append xpath="/item_modifiers/item_modifier[@name='IZYmodTier2UpgradeKitUK2']">
	<effect_group tiered="false">
		<requirement name="!HoldingItemHasTags" tags="AKMrail,IZYBCS,IZYDBSG,IZYLIGHTPISTOL,IZYM16A1,IZYMini14EBR"/>
		<passive_effect name="EntityDamage" operation="perc_add" value=".1"/>
		<passive_effect name="DegradationPerUse" operation="perc_add" value="-.25"/>
	</effect_group>
</append>
<append xpath="/item_modifiers/item_modifier[@name='IZYmodTier3UpgradeKitUK3']">
	<effect_group tiered="false">
		<requirement name="!HoldingItemHasTags" tags="AKMrail,CAR15,IZY1911,IZYDBSG,IZYEFR,IZYLIGHTPISTOL,IZYM16A1,IZYM1EBR,IZYM1TMP,IZYMP5,IZYMini14EBR,IZYP_M590,IZYPSG1,IZYSKS,IZYVP70,LVAR,TACAR"/>
		<passive_effect name="EntityDamage" operation="perc_add" value=".2"/>
		<passive_effect name="DegradationPerUse" operation="perc_add" value="-.5"/>
	</effect_group>
</append>
<append xpath="/item_modifiers/item_modifier[@name='IZYmodTier2UpgradeKitUK2']/effect_group/triggered_effect[starts-with(@transform_path,'Tier_01_kit')]">
	<requirement name="!HoldingItemHasTags" tags="IZYSKS,IZYM1TMP,IZYPSG1"/>
</append>
```

**Why it is written this way**
- **One kit per gun** already works: both kits share the modifier tag `Upgradekit`.
- **The long tag lists** are the guns that have their own bonus in that kit, from Izayo or from the zPatch (`IZY1911`, `IZYP_M590`, `AKMrail`, `LVAR`). They keep it and do not get the general one on top. **If you add a bonus for another gun, add its tag to the list.**
- **The last edit** is for the SKS, M1 Thompson and PSG1. Their models have T1 and T3 parts but no T2 part, so a T2 kit would hide the normal stock and show nothing instead.
- Use `HoldingItemHasTags`, not `ItemHasTags`. For a bonus inside a mod, `ItemHasTags` looks at the kit itself, not the gun.
- Bows, crossbows and launchers do not have the `gun` tag, so they do not take kits.

**Different from the mini mod:** do not copy its `item_modifiers.xml`. Its tag lists only cover the mini mod's guns. Its loot and trader entries are not needed either, because the full pack already has kits in both.

**Also update** the kit descriptions in `Config/Localization.csv` (`IZYmodTier2UpgradeKitUK2Desc`, `IZYmodTier3UpgradeKitUK3Desc`). Izayo's text says they are for Tier 1 or 2 weapons only.

**Test:**
1. T3 kit in a vanilla gun without a bonus of its own (AK-47): about +20% damage while holding it. T2 kit: about +10%.
2. A second kit in the same gun is refused.
3. T2 kit in the SKS, M1 Thompson and PSG1: the normal stock stays visible, in first and third person.
4. T3 kit in the M1911, M590 and Lever Action: the same bonus as before, not a bigger one.
