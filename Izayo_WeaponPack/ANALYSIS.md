# Izayo Weapon Pack: loot / tagging analysis

- Mod: `7D3.0_Izayo_WeaponPack` (IZY_EWP_762packV2 1.1.0.4, author IZY). Nexus Mods page: https://www.nexusmods.com/7daystodie/mods/12005. Config: `items.xml`, `loot.xml`, `progression.xml`, `recipes.xml`, `traders.xml`.
- Game: V 3.4.0 (b10). The latest log is clean for this mod: every XPath applied, no ERR/EXC.
- Analyzed: 2026-11-13. **No changes made yet.**

## Scope

1. Modded ammo drops like vanilla ammo, scaled by loot stage.
2. Every weapon drops in its own tier's loot, by loot stage.
3. Every weapon carries the tags that perks, skill magazines and books key on.

## Vanilla reference (how loot and tags work)

- **Weapon loot.** `groupWeaponsT{0..3}_Ranged` are gated by `ProbT0..ProbT3`. Loot stage gates: T1 starts at 30, T2 at 88, T3 at 146.
  - Each `*_Ranged` group has **one entry per weapon class**, e.g. `<item group="groupWeaponsT2_Gunslinger" tags="handgunSkill"/>`.
  - The `tags` let perks boost that class via `LootProb` (Gunslinger → `handgunSkill`).
- **Ammo loot.** Inside each ammo group, the variants are gated: Ball `ProbT0`, HP `ProbT1`, AP `ProbT2Cap`.
  - The premium .44 is gated again at its reference in `groupAmmo*`: `loot_prob_template="ProbT1Cap" tags="ammo44Mag"`.
- **Book and perk tags:**

  | Book / perk | Tag the weapon needs |
  |---|---|
  | Magnum Enforcer | `44enforcer` |
  | Enforcer armor set | `enforcerReload` |
  | Ranger armor set | `rangerDamage` |
  | Pistol Pete | `9mmGun` |
  | Shotgun Messiah | `perkBoomstick` |
  | Sniper | `perkDeadEye` |
  | Auto Weapons | `perkBookAutoWeapons` |
  | Sledge Saga | `perkSkullCrusher` |
  | Night Stalker blades | `perkDeepCuts` |
  | Tech Junkie | `batonJunkie` |
  | Lucky Looter Ammunition | `ammo` (on the ammo item) |

- **Crafting skill magazines.** These work through `crafting_skills` `RecipeTagUnlocked` / `CraftingTier` entries.
  - All 25 craftable pack guns have unlock entries, and every XPath applied.
  - The 3 melee weapons, the Stinger, the M2 and the Rock Launcher have **no recipe**, so they come only from loot and traders. That is by design.

## Findings

### A. Tagging (perks / books)

| # | Item | Problem | Effect | Fix |
|---|---|---|---|---|
| A1 | `IZYgunT3MagnumPistolDesertEagle50AE` (single DE .50) | Fires .44 Magnum but is tagged `9mmGun`. It lacks `44enforcer`, `enforcerReload`, `revolver` and `T3`. | Gets **Pistol Pete** books instead of **Magnum Enforcer**, and no Enforcer armor reload bonus. Same bug as the other PC. | Tags: remove `9mmGun`; add `T3,revolver,44enforcer,enforcerReload`. This matches vanilla Desert Vulture. |
| A2 | `ammo50caliberBullet` | `Tags` replaced with only `IZYAMMO50cal`, dropping the `ammo` tag. | Lucky Looter "Ammunition" +20% quantity doesn't apply. | Add `ammo` (keep `IZYAMMO50cal`). |
| A3 | Johnson M1941 `unlock_entry` | `tags="...HKPSG1"` (copy-paste). | Crafting-skill UI may show the wrong unlock. The real unlock effect uses the correct tag. | Fix the attribute. |
| A4 | Tier tags: Mini-14 is tagged `T1` (it is T2). Webley, single DE and Stinger have no `T#` tag. | Nothing in vanilla XML consumes `T#` tags. | Cosmetic. | Optional. |

Verified OK: Webley and Dual DE (`44enforcer`/`enforcerReload`), every 9mm pistol and SMG (`9mmGun`), all shotguns, all Deadeye rifles, all MGs including the M2 (`perkBookAutoWeapons`), and all three melee weapons.

- Remi 22 is a rifle that uses 9mm. It gets the Sniper books, not Pistol Pete. That's consistent.
- The pack's vanilla replacers (`gunShotgunT1DoubleBarrel`, `gunRifleT2LeverActionRifle`, `gunMGT2TacticalAR`) keep their perk and book tags.
  - Lever Action lost `rangerDamage` (Ranger armor set bonus).
  - Double Barrel lost `dBarrel`, so the Sawed-Off barrel mod can now be installed.
  - Several pack guns omit `reloadPenalty` (no movement slow while reloading). This looks deliberate; leave it.

### B. Ammo loot (.50 cal)

- The pack builds `group50CALammoSmall/Medium/Large` and gates **by size**: Small=`ProbT0`, Medium=`ProbT1`, Large=`ProbT2Cap`. Vanilla gates **by variant**.
- The groups are appended to `groupAmmo*` with **no** `loot_prob_template` and no `tags`.
- **B1. Small .50 cal is ungated.** At loot stage < 30, `groupAmmoSmall(NoArrow)` picks among 9mm / 7.62 / shells / **.50 cal**. About 1 in 4 small ammo rolls is .50 cal, which only the trader-only M2 Browning fires.
- **B2. No perk tag**, so no perk's `LootProb` boosts it.
- **B3. Counts are small** (1–2 / 4–5 / 6–10) versus .44 (4–6 / 8–12 / 16–26). That's arguably fine for a "T5" round.
- **Fix:** rebuild the 3 groups without per-size templates (counts kept or tuned). Gate the references in `groupAmmo*` like premium ammo, e.g. `loot_prob_template="ProbT2Cap"` (loot stage 88+, the same as AP), plus a tag.

### C. Weapon loot

- **C1. Class share is broken.**
  - The pack appends each gun (and each upgrade kit) as its **own entry** in `groupWeaponsT*_Ranged`. These are equal-weight pickers.

    | Group | Vanilla entries | Pack adds | Result |
    |---|---|---|---|
    | T1 | 7 | 4 | 11 |
    | T2 | 7 | 15 | 22 (4 of them UK2 kits) |
    | T3 | 7 | 15 | 22 (4 of them UK3 kits) |

  - So in T2/T3 rolls, all vanilla classes together drop to ~32% (was 100%). About 18% of "weapon" rolls are an upgrade kit.
  - The pack's entries have no `tags`, so the Gunslinger / Boomstick / etc. `LootProb` perks don't boost pack guns.
- **C2. Not in loot at all:**
  - `IZYgunT5...M2BrowningHB50cal`: trader only.
  - `IZYgunRangedMiscHeavyWeaponT0RockLauncherTrebuchet` ("Rock Launcher (T3)", desc "What the hell is this?"): trader only.
  - `IZYToolsFirestarterBowdrillCampfireupgrade` is a tool labelled "(test)", not a weapon.
- **C3. Tier placement:**
  - Placement is otherwise correct. T1 guns are in T1, T2 in T2, T3 in T3, and the "T4" Stinger is in T3 (vanilla has no T4 loot).
  - The T4 melee weapons are in `groupWeaponsT2_Melee` (QL T2) with `ProbT3`. That's reasonable.
- **C4. Quest loot:**
  - `groupQuestWeaponsRangedT2` gets the **UK3** kit; probably meant UK2. Minor.
  - All guns are in the right quest tier.
- **C5. Trader stage templates mismatch the tier:**
  - Becker T1 uses `baseTier2`.
  - M1911 T2 uses `baseTier3`.
  - Johnson T3 uses `baseTier2`.
  - Optional fix.
- **Proposed loot fix (share-preserving):**
  - Remove the pack's direct entries from `*_Ranged`.
  - Create one picker per class and tier, e.g. `IZYP_T2_Gunslinger` = vanilla `groupWeaponsT2_Gunslinger` plus the pack's T2 handgun groups.
  - Repoint the vanilla `*_Ranged` entry to it. The `tags="handgunSkill"` attribute stays.
  - Upgrade kits go in at reduced weight (or their own slot).
  - Result: each class keeps its vanilla share, pack guns split it with the vanilla gun(s), and perk loot boosts apply.

### D. Other observations (out of scope, no action)

- M1911 description says "Magnum Ammo", but it fires 9mm and is tagged `9mmGun`. The data is consistent; only the text is wrong.
- `items.xml` re-appends 3 vanilla item names. The game accepts this silently (no log error).

## User decisions (2026-11-13)

1. **Loot share:** use the share-preserving pickers (C1). Pack guns drop at the rate their tier would give.
2. **Upgrade kits in weapon loot:** leave as the pack has them for now.
   - **TODO, revisit:** they take ~18% of T2/T3 "weapon" rolls. Lower their weight if they feel too common.
3. **M2 Browning and Rock Launcher:** red boss bags only, 3% per bag, from loot stage **146** (`IZYP_ProbT4RareBoss`). Includes some ammo. Implemented.
4. **Quest-kit fix (C4) and trader templates (C5):** leave as is.
5. **Kit bugs:** fix them (implemented). Lever Action gets `LVAR`. M1911, M590 Chrome and AKM get real T3-kit bonuses.
6. **Vanilla guns accepting upgrade kits (F):** **deferred.** Noted for later; not in the patch.
7. **Not changed:** A4 (cosmetic `T#` tags), the M1911 description text, and the vanilla-replacer tag differences.

## Implementation status (2026-11-13)

- Patch built at `patch/7D3.0_Izayo_WeaponPack_zPatch/`. All decisions above are implemented.
- **Verified offline** with a .NET simulator of the game's XML patcher.
  - Applied vanilla plus every installed mod in the real load order, with the patch after the pack.
  - All 51 patch ops matched; no other mod's ops broke.
  - No lootgroup is referenced before it is defined (the game throws on that, see `LootFromXml`).
  - All referenced items exist, and the final tags are as intended.
- **Engine facts confirmed by decompiling** `XmlPatchMethods`, `LootFromXml` and `LootContainer`:
  - `<csv op="add|remove">` works on attributes, and `add` skips tags already present.
  - A lootgroup with no `count` picks 1 entry.
  - In a `count="all"` group, `force_prob="true"` makes an entry roll against its prob template.
- **Not yet verified in game.** Needs install, a world load with a log check, and an in-game look.

### E. Rare "T4" drop options (research)

- There is no vanilla loot band above T3. `ProbT3` ramps from loot stage 146 to 100% at 184.
- A patch can define its own template, e.g. `IZYP_ProbT4`: 0 below 184, then a small flat chance.
- **Red bags** are `EntityLootContainerBoss`, loot list `zPackBoss` → `groupZpackBoss` (`count="all"`, quality +1).
  - Dropped by Demolisher (30%), Zombie Bear (50%), Dire Wolf (50%), Mutated Boar (50%) and Grace.
  - Vanilla adds rare extras there with `loot_prob_template="med" force_prob="true"`. A pack entry can do the same with a low chance.

### F. Upgrade kits: how they actually work (research)

- Defined in **`0-7D3.0_Izayo_Visible_Mods_V2_mod/Config/item_modifiers.xml`**, not in the weapon pack.
- They are `type="attachment"` mods: they **use** a mod slot. They do **not** add slots, and do **not** raise base damage generically.
- They install on guns tagged `Upgradable2` (UK2) or `Upgradable3` (UK3).
- **Effects:**
  - Every gun: hip-fire spread −15% (UK2) or −20% (UK3).
  - Every gun: a marker buff `IZYhavingUK2/3`, which some pack guns read in their own effect groups.
  - **Hand-tuned per-gun bonuses** keyed on IZY tags (damage, RPM, magazine, burst→auto, recoil, degradation).
  - Swaps 3D model parts (`Tier_0x_kit`). Those parts exist only in IZY's models.
- **Guns that accept a kit but get only the spread bonus:**
  - M1911 (UK3)
  - M590 Chrome (UK3)
  - AKM (UK3)
  - Lever Action (UK3): **bug.** The kit's +32 damage requires tag `LVAR`, but the gun is tagged `IZY1895`. Adding `LVAR` to the gun fixes it.
- **Extending kits to vanilla guns is feasible in a patch:**
  - Add `Upgradable2/3` and a per-gun tag to the vanilla guns.
  - Append per-gun `effect_group`s to the two kit modifiers.
  - Must verify in game that `SetTransformActive` on a missing transform (vanilla models) logs nothing.
  - The stat numbers are a design choice: "T1 → almost T2" per the kit description.

## Proposed patch layout

```
7DaysModFixes/Izayo_WeaponPack/patch/7D3.0_Izayo_WeaponPack_zPatch/
  ModInfo.xml
  Config/items.xml        (A1, A2, optional A4)
  Config/loot.xml         (B, C1, C2*, C4)
  Config/progression.xml  (A3)
  Config/traders.xml      (C5, optional)
  README.md
```

- The folder name sorts right after `7D3.0_Izayo_WeaponPack`. Mods load in folder-name order (confirmed in the log), so the patch applies after the pack.
- Only XPath operations; nothing in the original mod is touched.
- Remove the folder to roll back.

---

## G. In-game reports, 2026-12-04 (fixes in zPatch 1.1.0; see G4)

Read from the pack XML and decompiled 3.4.0 b10 code. Not reproduced in game.

**G1. Becker shotgun won't fire a second shot: by design, badly explained.**
- Each shot adds `IZYBecker_Not_Ready` (icon `CSG_NOPE`, no time limit), which blocks Action0. Pressing the flashlight key (F) runs `IZYBecker_Eject_CD` (0.2 s), then `IZYBecker_Eject_01` (2.2 s), which clears it. Reloading or switching weapons also clears it. The UK2 kit removes the mechanic ("Pump Mode").
- The only mention is the end of the description's first line: "Require Manual Ejecting Chambering by pressing F". The buffs have no name or description.
- F must be tapped; holding it 0.25 s or more opens the radial menu. The held gun is first in the list, so a tap always picks it.
- Real bug: `IZYBeckerEject_Cancel` lasts 5 s from reload start, so F can be ignored for a moment after a reload.
- No other pack gun has an open-ended fire lock. VP70, M16 and Mini-14 burst locks last 0.1-0.3 s.

**G2. SKS "You cannot use that at this time" (`ttCannotUseAtThisTime`).**
- Each shot adds `IZY_Firing` (0.8 s), and the SKS aim action (Action1) requires `!HasBuff IZY_Firing`. The game re-runs the aim action every frame while aim is held, so it fails and shows the tooltip. Firing (Action0) is not blocked.
- Same rule on the Johnson M1941 and the Lever Action (barely noticeable there: its 0.75 s shot delay covers most of the 0.8 s).
- Candidate fix: remove that requirement from Action1 on the SKS and Johnson (optionally Lever Action).

**G3. Duplicate arms, seen once. Likely cause, unproven.**
- Pack guns have their own arms and hide the vanilla `hands`/`hands_A`/`body`. Holstering starts a delayed chain, `IZYholster_refresh_hands_00`..`03`, that shows them again. In first person it checks `ItemHasTags` (the event's item), not `HoldingItemHasTags` (the gun actually held), so a quick swap could re-show vanilla arms over a pack gun.
- Candidate fix: at the end of the chain, hide the vanilla arms again if the held item has `IZYG`.

**G4. User decision and what was built (zPatch 1.1.0, installed 2026-12-04, not yet tested in game).**
- User chose the reload bug, aim message and duplicate arms. The Becker text/hint was not chosen, and the manual F press stays.
- Becker: `IZYBeckerEject_Cancel` is removed on the next shot, not on `onReloadStop`. An F press in the last 0.2 s of a reload would otherwise start a stray eject. `IZYBecker_Eject_01` is removed with it; it sits earlier in the buff list, so it is processed while Cancel still exists and gives no free chambering.
- Aim: removed the `!HasBuff IZY_Firing` requirement from Action1 on the SKS, Johnson and Lever Action.
- Arms: new buff `IZYP_RehideVanillaArms` (0.5 s), added on `onSelfHoldingItemCreated` to all 35 items tagged `IZYG`. When it ends it hides the vanilla arms if an `IZYG` item is held. `onSelfEquipStop` removes it early, so it runs before the pack's re-show chain when swapping to a vanilla item. A cause was found in code, but the bug was never reproduced.
- patchsim: all 12 items/buffs ops match. Previous version: `Izayo_WeaponPack/patch_backups/zPatch_1.0.0/`.

## H. In-game reports, 2026-12-29 (fixes in zPatch 1.2.0)

**H1. M1014 tube extender adds no shells: by the author's design, overridden at the user's request.**
- `0-7D3.0_Izayo_Visible_Mods_V2_mod/Config/item_modifiers.xml` appends an effect group to `modGunShotgunTubeExtenderMagazine`, required tag `IZY1014`: MagazineSize −2…−12 by tier (cancels vanilla's +2…+12) and ReloadSpeedMultiplier +0.3. Comment: "m1014 faster reload instead of giving extramagCAP".
- User decision: vanilla behaviour. zPatch removes only that group; the extended-tube model groups stay.

**H2. M1 Thompson silencer: no model and no sound change.**
- Merged XML (patchsim) is correct: both silencer nodes give the Thompson `M1thompson_Silen_fire` and the show-silencer transform groups. Silencers work on the user's other pack guns, so the cause is in the Thompson's assets (prefab and/or clips in the Unity bundles); not inspectable here (no UnityPy/AssetRipper).
- The Visible Mods pack appends a second, outdated `modGunSoundSuppressorSilencer` (modifier_tags `barrelAttachments`; vanilla 3.x uses `barrelTipAttachment`). `ItemClass.Init` keeps the last one by name. Both nodes get the same appends, so not the cause.
- User decision: model fix skipped; zPatch sets the Thompson's silenced Sound_start/Sound_loop to `UniSMG2_Silen_fire` (the AR-57's) on both nodes.

**H3. Result:** user tested zPatch 1.2.0 on 2026-12-29 and is satisfied with both fixes; log clean (loaded 1.2.0, no patch warnings).

## I. M2 Browning misaligned after firing (2026-12-29, fix in zPatch 1.3.0)
- Symptom (user screenshots): deployed and aimed, the M2 lines up; after the first shot it drops into a crooked pose and stays; the same after loading in while holding it. Swapping items and back fixes it until the next first shot.
- Not the aim offset: Sight Tuner v1.0.0 changed `SightsCameraOffset` live with no visible effect on the M2 (works on a vanilla pistol).
- Sight Tuner `stune watch` (v1.1.0) showed: the good state has the model under `Camera/IZY_FPVAnchor`; the bad state has it under the hand bone (`.../RightHand/RightWeapon`), with the animator restarted at `v2M2_HOST`. With firing, the model was re-created in the hand on the first shot (t+26.45 s), while aim stayed on the whole time. Without firing, a full deploy (aim held 15 s, past the 12.4 s `IZYGun_M2setup_Timer`) kept it on the anchor. **The trigger is the first shot, not deploying.**
- Cause: `7D3.0_Izayo_WeaponRotationAndMoveFix` (`source/AttachWeaponToCamera.cs`, GameManager.Update postfix) pins `IZYCL` guns (only the M2) to `IZY_FPVAnchor`, but only re-attaches when the held item ID or the view changes. It caches the attached node, so a re-created model of the same gun stays on the hand bone.
- Fix (user chose the zPatch, 2026-12-29): `IzayoZPatch.dll`, a GameManager.Update postfix at `Priority.Last`. In first person, while holding an `IZYCL` gun, if the parent of the model's `FPV_GROUP` isn't the `IZY_FPVAnchor` under the camera, it re-parents it there with zero local position and rotation, as the pack does. Logs `[IZYP] Anchor keeper: ...`. Setting `AnchorKeeper` in `IzayoZPatchSettings.xml`. Built and installed; untested.
- Still open for the M2 if kept: ammo counter (`Show_ammo_force="true"` on Action0); the remove-from-loot/traders plan is on hold.
- **1.3.0 test (user, 2026-12-29):** the keeper put the M2 back on the anchor (good position, screenshot), but **while firing the gun vanished off-screen**. Log: re-attach on every shot (15 in ~1.7 s at 460 RPM, each "was under RightWeapon"); the watch showed the animator restarted at `v2M2_HOST` with `IsAiming` false while aim was on. So it isn't just the first shot: every shot changes the toolbelt (wear, the pack's `RemoveItems` ammo event) → `Hand.OnSlotChanged` → `Hand.Reconcile`, which re-seats any held model not parented to the right hand (`ItemInventoryData.SeatModel` → `SetHoldingItemTransform` → `SetInRightHand`). That re-binds the hand animator and restarts the draw animation (HOST = off-screen draw).
- **1.3.1 (user OK 2026-12-29):** Harmony prefix on `ItemInventoryData.SeatModel` skips the re-seat when first person, equipped, `IZYCL`, and the model's FPV_GROUP parent is already on `IZY_FPVAnchor` under the camera. The first seat on draw still runs. Logged at Verbose, at most once per second ("skipped the game's re-seat ... xN"). The keeper stays as the safety net. Built and installed; untested.
- **1.3.1 test (user, 2026-12-29): "totally usable".** Log: one keeper re-attach on draw, then only skipped re-seats (31 in the session), no errors.
- **1.4.0 (user decisions 2026-12-29), built and installed, untested:**
  - Ammo count: `Show_ammo_force="true"` appended to the M2's Action0. The HUD (`XUiC_HUDStatBar`) hides the count for `InfiniteAmmo` guns unless this is set; it then counts the ammo item in toolbelt + backpack.
  - Undeploy: a Harmony postfix on `ItemActionAttack.SetupRadial` (hold R opens it via `PlayerMoveController`). When the held item has tag `M2HB` and the player has `IZYGun_M2setup_Ready`, the wheel is replaced by one entry: icon `ui_game_symbol_run`, text `izypM2Undeploy` "Undeploy (move again)". There's no preselection, so a tap of R does nothing. Picking it removes the Ready buff (its own remove step resets the 3rdPV parts; Mobility returns) and sets `Cont_01` off, `Cont_02` on, `M2_Stand3rdPV` off on the held model. User: Undeploy only (one ammo type); no setup-cancel (letting go of aim already cancels the 12.4 s setup); "instantly switching to its carry state is fine".
- **1.4.0 test (user, 2026-12-29):** ammo count visible. Undeploy fired instantly on R with no wheel. Cause: `XUiC_Radial.SetCommonData` runs the entry at once when only one entry is enabled (vanilla's single-ammo instant reload). The "STILL PRESENT" log was misleading: `EntityBuffs.RemoveBuff` only flags the buff; it goes on the next buff update. User: the wheel must be the confirmation; second entry = the ammo, "even if it does nothing".
- **1.4.1 (built and installed 2026-12-29, untested):** wheel = Undeploy (command 100) + the vanilla ammo entries (magazine index, count, greyscale at 0); picking ammo logs and does nothing. `SetCommonData(..., preselect -1, hasSpecialActionPriorToRadialVisibility: true)`: a release before `displayDelay` (0.25 s) sends -1/-2, which is ignored and logged; with the wheel open, releasing with nothing hovered closes it with no call. The undeploy log now says "removal requested", and a coroutine logs the buff state 1 s later.
- **1.4.1 test (user):** no wheel, no undeploy, no handler log lines. Cause: it was still a postfix. Vanilla `SetupRadial` (one ammo entry) had already hit the one-entry shortcut: it ran its reload and called `Close()` (`isOpenRequested = false`), so `XUiC_Radial.Update` returned early.
- **1.4.2 (user-tested 2026-12-29: "Very usable"):** now a prefix. While deployed it builds the wheel and skips vanilla (returns false); on an exception it falls back to vanilla. It logs a Result line if the wheel isn't pending open after setup.
  - Test log: wheel shown; ammo entry picked → no action; Undeploy twice → rigs switched, buff confirmed gone 1 s later; no errors.

## J. zPatch 1.5.0 (2027-01-02): fixes brought over from the Izzy Mini mod
- Source: `Izayo_WeaponPack/patch/MUZZLE_BRAKE_HANDOFF.md`, written on the Windows PC, where all four fixes were user-tested in the mini mod (`IzzyMini/`). The user says the mod slots and kits were tested there too; they are XML only, so they left no log lines.
- **Muzzle brakes and chokes:** `Source/MuzzleBrakeMaterial.cs` copied unchanged from `IzzyMini/ZZ_NewIzzyGuns/Source/` (namespace `IzzyMuzzleBrake`, picked up by the existing `PatchAll`). Log: `[IzzyMuzzleBrake] <item>: filled N empty material slot(s) ...`, once per gun.
- **Walther sights:** `ScopeCameraOffset` `.0004,-.03,0` appended to the Walther's Action1.
- **Mod slots by tier** and **upgrade kits on every gun:** XML exactly as in the handoff. Kit descriptions rewritten for the full pack (general bonus, "or the gun's own bonus where Izayo made one"); they override Izayo's "Tier 1 or 2 weapons" text.
- patchsim against the Linux load order: every op matched (slots x11/x18/x18/x28; kits x2/x1/x1/x8, the Tier_01_kit edit). Merged result: both kits `installable_tags="gun"`, AK-47 `2,2,3,4,5,6`, Desert Vulture `4,4,4,4,5,6`, Walther offset set.
- Built and installed on the Linux PC. **User-tested 2027-01-02 ("so far so good"):** log shows v1.5.0 active and the SKS brake filled (2 slots), no zPatch warnings or errors; AR-57, G36C and Walther brakes not held in that session. DLL log line: `Izayo zPatch DLL v1.5.0 active (..., muzzle brake fill on)`.
