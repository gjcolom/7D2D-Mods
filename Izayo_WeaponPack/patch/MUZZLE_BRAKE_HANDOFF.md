# Handoff to the Linux PC: purple muzzle brake (SKS and three other guns)

Written 2027-01-01 on the Windows PC. The user will fix this on the Linux PC; the fix is then merged into the Windows mini mod (see "Merging back").

## Cause (read from the bundle, not yet tested in game)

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

## Suggested fix (a DLL change in the zPatch)

When a gun's model is seated in the hand, find renderers named `muzzleB_*` or `choke_*` whose material is null, and assign one.

- **Hook:** a postfix on `SetInRightHand(Transform)` of both `AvatarMultiBodyController` and `LegacyAvatarController`. This also covers other players' guns. Limit it to items tagged `CustomController`.
- **The brake is inactive until its mod is installed**, so search with `GetComponentsInChildren<Renderer>(true)`.
- Only fill null slots. Use `sharedMaterials`, and cache the material so none is created per draw.
- **Which material:** the intended one is unknown, so this needs the user's eye. Options:
  1. A plain dark metal: copy a `Standard` material already on the gun, clear its textures, set a dark grey colour and some metallic. It doesn't depend on the brake's UVs, so it's the safest start.
  2. Reuse a material from the same gun. Its texture was made for another mesh, so it may look scrambled. Candidates, all `Standard`: SKS `PBS4_Base_color 1` (on `silencer_A1`); AR-57 `muzzle_brake_Base_color` (on `Muzzle_Original_1`, the most promising by name).
- Log once per gun when a material is filled in.
- Editing the bundle would also work, but it would mean redistributing a changed 1 GB third-party file. Avoid it.

## Test

1. SKS with the muzzle brake mod: first person, third person, and after switching views.
2. The same on the AR-57, G36C and Walther, plus the Walther with a choke.
3. SKS with a silencer, and with no barrel mod: unchanged.

## Merging back to Windows

- Keep the fix in its **own source file** (e.g. `MuzzleBrakeMaterial.cs`) with no dependency on other zPatch code, so it can be copied as is into the mini mod's DLL. Push source and notes only: **Izayo's assets must not go in this public repo.**
- Record the final part names and chosen material here.

## Mini mod status (Windows, 2027-01-01)

- Two folders: `7D3.0_IzzyMini_Assets` (models, sounds, icons) and `ZZ_NewIzzyGuns` (XML and DLL). Built outside this repo.
- v0.1.0 contains the **AR-57 only**, as a proof of concept. It is installed on the Windows PC and passes offline checks, but is **not yet tested in game**.
- The Windows PC keeps its older Izzy packs (`7D1.0_*`), whose guns use the tag `IZY`. The new guns use `IZYG` and `CustomController`.
- Don't change the zPatch for the mini mod's sake; the Windows side copies what it needs.
