# Handoff to the Linux PC: purple muzzle brake, and Walther sights

Two separate fixes, both tested on the Windows PC: the muzzle brake (a DLL change, first part) and the [Walther sights](#walther-sights) (one XML edit, further down).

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
