# 00 — CLAUDE: START HERE — 7 Days To Die mod maintenance handoff

> **Audience:** a future Claude (or other LLM) session asked to fix this user's 7 Days To Die mods after a game update.
> **Purpose:** everything needed to diagnose, fix, verify and back up without re-deriving it.
> **Last verified working:** 2026-11-01, game **V 3.4.0 (b9)**, Steam build **26237568**, Unity 2022.3.62f2, TFP_Harmony 1.1.0.4. Clean world load: no mod errors.

---

## 0. TL;DR for the next session

1. Read the **newest game log** first (path in §1). Grep for ` ERR `, ` EXC `, and `WRN XML patch`.
2. Map each error to a mod using §4 (known mods) and §5 (error signatures).
3. For a DLL mod: decompile it (or use the backed-up `src/`), rebuild against the **current** game DLLs, and fix compile errors by looking up the new game API (§6).
4. **Watch for silent breakage:** a compile can succeed while overrides have silently become `virtual` (§7, pitfall #1).
5. Before replacing anything in the game's `Mods/` folder, back up the original. Then install, ask the user to launch, and re-read the log to confirm (§8).
6. Update this file and `README.md` with what changed.

The user streams the game. They care about: (a) the on-screen death counter, and (b) no red error spam in the console. The console opens over gameplay and can effectively soft-lock them mid-stream.

### 0.1 Current status and open items (session of 2026-11-13). Read this first.

**Latest sessions (2026-12-29 Linux PC; 2026-12-31 OCQ v0.8.4 from the Windows PC). Start here:**
- **Izayo zPatch 1.5.0** (2027-01-02, built and installed on the Linux PC; user-tested "so far so good", log shows the SKS brake filled, no errors; uncommitted until the user asks): brings in the four fixes from the Windows PC handoff `Izayo_WeaponPack/patch/MUZZLE_BRAKE_HANDOFF.md` (magenta muzzle brakes/chokes via `MuzzleBrakeMaterial.cs` shared with Izzy Mini, Walther sight position, mod slots by tier, upgrade kits on every gun with new kit descriptions). All four were user-tested on Windows in the Izzy Mini mod (`IzzyMini/`, v0.4.0). Healthy log: `Izayo zPatch DLL v1.5.0 active (..., muzzle brake fill on)`, then `[IzzyMuzzleBrake] ... filled N empty material slot(s)` once per affected gun. Details: `Izayo_WeaponPack/ANALYSIS.md` §J.
- **Izayo zPatch 1.4.2** (pushed 230f394), user-tested OK on the Linux PC: "Very usable". It now has a small Harmony DLL (`IzayoZPatch.dll`, settings `IzayoZPatchSettings.xml`, log prefix `[IZYP]`). It fixes the M2 Browning:
  - camera anchor kept, with the per-shot re-seat skipped;
  - HUD ammo count;
  - hold-R wheel with Undeploy + the ammo entry, where a quick tap does nothing.

  Details: `Izayo_WeaponPack/ANALYSIS.md` §H–§I. The zPatch is still excluded from release zips. Its README now lists `7D3.0_Izayo_WeaponRotationAndMoveFix` (the pack's anchor DLL) as required.
- **Izayo mini mod (planned 2027-01-01, to be built on the Windows PC):** the user will extract 11 weapons, the .50 ammo, both upgrade kits and our fixes into a small mod that works with the Izzy pack on the Windows PC. The list, source files, fixes that apply and a conflict checklist are in `Izayo_WeaponPack/MINI_MOD_HANDOFF.md`. Izayo's assets must not go in this public repo.
- **Sight Tuner v1.1.0** (own troubleshooting mod, pushed c263315): §4.13. Installed on the Linux PC only.
- **Open Contract Quests v0.9.0** (M6 Claim Survey, built 2026-12-31, installed on the Linux PC; user-tested 2026-12-31 on Linux: Show All, per-type toggles, 30 s refresh, quick tap, failed and contested marks, leaving the world all OK; dropping it OK 2027-01-01 (marks stay if a second survey is carried: user says acceptable); still untested: unlimited range, co-op; committed, release zip in `OpenContractQuests/releases/`; §4.11). v0.8.4 (Contracts trader tab) user-tested on Windows.
- **Still open (ask the user; don't start unasked):**
  - OCQ remaining co-op cases; the OCQ AEC fix is postponed.
  - CraftedBonuses lost-perk fix untested.
  - Izayo duplicate-arms fix not reported on.
  - Discard Loot Bag untested cases (see its DESIGN.md).
  - The M2 removal-from-loot/traders idea is on hold: the M2 is usable now.
- **Lessons from these sessions (game code):**
  - A radial wheel with one enabled entry runs that entry at once, inside `XUiC_Radial.SetCommonData`, and closes. A wheel that must confirm needs ≥2 entries. A mod that replaces a gun's R wheel must be a **prefix** on `SetupRadial`: vanilla's one-ammo setup has already closed the wheel before any postfix runs.
  - `EntityBuffs.RemoveBuff` only flags a buff. `HasBuff` stays true until the next buff update.

**User preferences learned this session:**
- **Prefer standalone patch mods** for third-party mods: a separate folder of XPath ops (or a Harmony DLL) that loads after the target. Don't edit or copy the original mod folder; a standalone patch is easier to pass on to friends.
- **Analysis first, then decisions.** The user made the balance calls and gave explicit go-aheads before anything was installed.
- The user has a **second PC** with a similar mod list, plus AEC (a boss-quest pack) that this PC doesn't have yet.
  - `ZZ_ModPatch_3.4` was written there.
  - Builds there may lag behind this folder: the other PC still has ZZ_ModPatch v1.2.0.

**2026-12-24:** new own mod pair "Make Crafting Relevant Again" built and installed (§4.9). The game is now **V 3.5.0 (b16)**; both mods work on it.
- **User-tested 2026-12-24:**
  - ModQuality: crafted mod quality follows unlocked perks. Confirmed.
  - CraftedBonuses v1.1.0: the new probabilities (world chance ×1/3, crafted ceiling 0.8) are "better". Balance tuning continues via `CraftedBonusesSettings.xml`.
  - Izayo zPatch **1.4.2 installed 2026-12-29, user-tested OK ("Very usable")** (1.3.1 anchor fix user-tested: "totally usable"; 1.4.0 M2 ammo count tested OK, but its Undeploy fired instantly on R; 1.4.1–1.4.2 make the wheel a real confirmation: Undeploy + ammo entries, quick tap ignored; 1.4.1 showed no wheel, fixed in 1.4.2 by a prefix): now has a small Harmony DLL (`IzayoZPatch.dll`, `[IZYP]` log lines) that keeps the M2 Browning on the pack's camera anchor: it skips the game's per-shot re-seat into the hand (1.3.1) and re-attaches if anything else moves it (1.3.0 keeper; tested: good position restored, but the gun vanished while firing, fixed by 1.3.1). ANALYSIS.md §I.
  - Izayo zPatch **1.2.0 installed 2026-12-29, user-tested OK (both fixes)**: M1014 tube extender adds shells (author's cancel removed), Thompson silencer borrows the AR-57 silenced sound (model can't be fixed from XML). ANALYSIS.md §H.
  - Izayo zPatch 1.1.0: Becker reload/F and the SKS warning are now "tolerable" (improved, not necessarily perfect; revisit if the user raises them). The duplicate-arms fix has not been reported on.
- Release zips: `MakeCraftingRelevantAgain/releases/`. Superseded zips of all our mods are in `archive/`; move the old zip there with each new release.
- **New, 2026-12-26: Open Contract Quests** (own mod, repo root `OpenContractQuests/`): **in progress (M0–M2b built and tested; see §4.11).** Traders sell Claim/Reclaim contract items; the player picks the POI (tier sets rewards); POIs cleared via a mission stay clear until reclaimed. Every decision, the game-code findings and the build order are in `OpenContractQuests/DESIGN.md` (§4.11). The user asked to discuss before any implementation.
- **New, 2026-12-26: ModQuality v1.3.0:** Q6 also costs 1 legendary part (vanilla's Q6 rule), on all 32 workbench/backpack recipes; forge tools (anvil, grill, pot) excluded. ODS column "Legendary parts at Q6". **User-tested 2026-12-26 on the Linux PC: works.** Installed on the Windows PC and **user-tested there 2026-12-26: works.** Details: DESIGN.md ("Legendary parts").
- **New, 2026-12-26: SkillUnlockPager v1.0.0** (own XUi-only mod, repo root `SkillUnlockPager/`): shows the hidden page buttons on crafting-skill pages (5 rows per page). Needed because Auto Farm And Water's 10 Workstations rows had pushed vanilla T3–T5 out of reach, and ModQuality v1.2.0 adds anvil/bellows rows there. Every player installs it (UI). Quirk: blank pages past the last row (page count comes from the skill's max level; fixing it needs code). **User-tested 2026-12-26 on the Linux PC: page buttons visible, works.** The Windows PC also has only the bundled copy (every player needs one or the other). **Bundled into ModQuality v1.2.0** too (`Config/XUi_InGame/windows.xml`, identical, hand-written); the standalone stays for people without ModQuality (user decision 2026-12-26). The Linux game install has only the bundled copy (standalone removed from Mods). Blank-pages quirk: fixed in **CraftedBonuses v1.2.0** (Harmony postfix on `XUiC_SkillCraftingInfoWindow.SkillChanged`; healthy log line ends "skill-page pager counts real rows"). **User-tested 2026-12-26: works** (both PCs). User note: in vanilla only a modded tree (Workstations with Auto Farm + ours) needs more than one page.
- **New, 2026-12-26: ModQuality v1.2.0** (user's redesign): the anvil, bellows, grill and pot get their quality from **magazines**, not perks. Workstations (Forged Ahead) for anvil/bellows, Food for grill/pot (now locked until Food 1). Q1 at the unlock level, Q6 at the skill max, evenly spaced. User-tested 2026-12-26: quality follows magazines (grill/pot Q1, Q3 at Food 23; anvil/bellows Q6 at Workstations 75). Then added skill-page quality rows (bellows/anvil in Workstations, "Cooking Grill & Pot" in Food); **rows user-tested 2026-12-26: as expected.** On the Windows PC as part of v1.3.0. Zero-cost creative crafting of these tools is broken in vanilla (won't queue, quality 65535); the user confirmed it without the mod, so ignore it. Details: `MakeCraftingRelevantAgain/DESIGN.md` ("Workstation tools").
- **New, 2026-12-25: ModQuality v1.1.1** fixes grill/pot/anvil stopping at Q5 (found in the user's v1.1.0 test on the Windows PC; bellows were fine). **User-tested 2026-12-25 on the Windows PC: works.** Installed on the Linux PC 2026-12-25; the generator reproduces the hand-edited Config byte for byte. Cause and fix in `MakeCraftingRelevantAgain/DESIGN.md` ("Workstation tools"). The release zip was built on Windows (CRLF line endings; content identical).
- **New, 2026-12-25: ModQuality v1.1.0** adds the workstation tools (grill/pot via Master Chef 1/2/3 = Q2/Q4/Q6; anvil/bellows via Advanced Engineering). Installed on the Linux PC and committed with release zip; the user's test found the Q5 bug fixed in v1.1.1. Details: `MakeCraftingRelevantAgain/DESIGN.md` ("Workstation tools").
- **New, 2026-12-25: ModQuality v1.0.1** fixes a co-op bug (selector showed Q2 instead of Q6, Craft refused until the workbench was reopened; never seen solo). Cause and fix in §4.9. Installed on the Linux PC; **not yet tested in game.** The user will copy `archive/MakeCraftingRelevantAgain_ModQuality_v1.0.1.zip` to their Windows PC and test in co-op with their brother (both max level, every perk). Ask how it went.
- **New, 2026-12-25: Better Drone Behavior v1.1.0** adds **dig mode** (while using a pickaxe/axe/auger/shovel/chainsaw the drone hovers 8 m up, through rock, like vehicle mode; fixes "null" swings when digging straight down). A swing-through attempt failed the user's test and was removed. **User-tested 2026-12-25 on the Linux PC: works.** Release zip `BetterDroneBehavior/releases/BetterDroneBehavior_v1.1.0.zip`; also installed on the Windows PC (dig mode not separately reported on there). Details: `BetterDroneBehavior/DESIGN.md`. Healthy log: `[BDB] Better Drone Behavior v1.1.0 active`. Rollback: `archive/BetterDroneBehavior_v1.0.0.zip`.
- **New, 2026-12-24:** Better Drone Behavior v1.0.0 (§4.10) is user-tested OK in single player. Release zip: `BetterDroneBehavior/releases/`.

**Load-verified 2026-11-13** (2.5 h session, log `output_log_client__2026-11-13__12-38-55.txt`):
- Both mods loaded; `[ModPatch34] v1.2.1 active`. No zPatch XML warnings and no EXC.
- No "Prevented zombie pathfinding crash" line yet: the trigger didn't occur this session.
- New ERRs that session look vanilla and unrelated to our patches. They appeared while exploring new chunks:
  - 9× `[MultiBlockManager] TryAddPOIMultiBlock failed: target block is not a parent`
  - 1× `DecorateChunkOverlapping` NRE in `Prefab.CopyIntoLocal`
  - Watch for them recurring.
- The gameplay checks below are still unconfirmed.

**Installed this session.** The user is testing manually.
1. `Mods/7D3.0_Izayo_WeaponPack_zPatch/` is the XML patch for Izzy's weapon pack. Source of truth: `Izayo_WeaponPack/patch/`.
   - Full findings and the user's decisions: `Izayo_WeaponPack/ANALYSIS.md`. Summary in §4.7.
2. `Mods/ZZ_ModPatch_3.4/` is the user's own DLL (three vanilla 3.4 crash fixes), updated here to v1.2.1. See §4.8.
   - Distributable: `ZZ_ModPatch_3.4_v1.2.1.zip`. The original v1.2.0 zip is in `archive/`.

**Next session, first thing:** read the newest log and confirm:
- `[ModPatch34] v1.2.1 active` is present, and `[ModPatch34] Failed to initialize` is absent.
- No `WRN XML patch ... from mod "IZY_EWP_762packV2_zPatch" did not apply`.
- No new ` ERR `/` EXC `.
- `[ModPatch34] Prevented zombie pathfinding crash` lines are good news: the fix fired. Report them to the user.
- Then ask the user about the in-game checks:
  - Desert Eagle .50 (single) gets Magnum Enforcer book damage.
  - Lever Action with a T3 kit gets about +32 damage.
  - New containers show the new weapon mix.

**zPatch 1.1.0 installed 2026-12-04, NOT yet tested in game.** Adds the SKS/Johnson/Lever aim-message fix, Becker F-after-reload fix and duplicate-arms fix. Details: `Izayo_WeaponPack/ANALYSIS.md` §G. Next session: check the newest log for `IZY_EWP_762packV2_zPatch (1.1.0)` and no zPatch XML warnings, then ask the user about those three. Roll back with `Izayo_WeaponPack/patch_backups/zPatch_1.0.0/`. Not chosen by the user: clearer Becker text/hint, automatic chambering.

**Deferred by the user (don't do unless asked):**
- Upgrade kits working on **vanilla** guns. Research is in ANALYSIS.md §F; the stat numbers are still to be designed.
- Upgrade-kit loot weight: about 18% of T2/T3 weapon rolls. Revisit if they feel too common.
- Quest T2 group giving the UK3 kit; trader stage templates; cosmetic `T#` tags; M1911 description text.
- If AEC gets installed on this PC: have the user run one boss quest to its reward. ZZ_ModPatch's analytics fix should cover it.

---

## 1. Environment (Linux host, Windows game build under Proton)

| Thing | Path / value |
|---|---|
| Game install | `/mnt/data/Steam/steamapps/common/7 Days To Die` |
| Game managed DLLs (compile references) | `<game>/7DaysToDie_Data/Managed/` (`Assembly-CSharp.dll`, `UnityEngine.CoreModule.dll`, `LogLibrary.dll`, `Newtonsoft.Json.dll`, …) |
| Harmony | `<game>/Mods/0_TFP_Harmony/0Harmony.dll` |
| Vanilla XML config | `<game>/Data/Config/` (`XUi_InGame/`, `XUi_Menu/`, `sounds.xml`, …). Note: XUi is split into `XUi_Common`, `XUi_InGame`, `XUi_Menu`. There is **no** `Data/Config/XUi/`. |
| Mods folder | `<game>/Mods/` |
| **Game logs** | `/mnt/data/Steam/steamapps/compatdata/251570/pfx/drive_c/users/steamuser/AppData/Roaming/7DaysToDie/logs/output_log_client__YYYY-MM-DD__HH-MM-SS.txt` (newest = `ls -t | head`) |
| Steam manifest (build id) | `/mnt/data/Steam/steamapps/appmanifest_251570.acf` → `"buildid"` |
| Game version string | in log: `grep -m1 "INF Version:"` |
| EAC | Off (the user runs DLL mods). DLL mods are fine. |
| .NET | SDK 8.0.x at `/usr/share/dotnet`. Only runtime 8 is installed. |
| Decompiler | `ilspycmd` **8.2.0.7535**. Newer versions refuse to install on SDK 8. It targets net6, so run it with **`DOTNET_ROLL_FORWARD=Major`**. |

Install the decompiler into a scratch dir, not globally:

```bash
dotnet tool install ilspycmd --version 8.2.0.7535 --tool-path <scratch>/tools
export DOTNET_ROLL_FORWARD=Major
<scratch>/tools/ilspycmd -t <TypeName> "<game>/7DaysToDie_Data/Managed/Assembly-CSharp.dll"   # one game type
<scratch>/tools/ilspycmd -p -o <outdir> -r "<game>/7DaysToDie_Data/Managed" -r "<game>/Mods/0_TFP_Harmony" <mod.dll>   # full mod project
```

Ignore the "You are not using the latest version" nag.

---

## 2. Project folders

| Folder | What |
|---|---|
| `/mnt/data/Projects/7DaysDeathCounter` | **Our own** mod: HUD death counter (C# + XML). Has `build.sh`. |
| `/mnt/data/Projects/7DaysToPrivacy` | **Our own** XML-only mod: hides profile name/ID on the main menu. `dist/` holds the zip. |
| `/mnt/data/Projects/7DaysModFixes` | **This folder.** Unofficial fixes of *other authors'* mods: fixed source, originals, diffs. |

Layout of each fixed mod in `7DaysModFixes/<Mod>/`:

- `src/`: buildable project (ILSpy-decompiled + fixes). DLL mods only.
- `original/`: shipped DLL/pdb plus untouched decompiled copies of every file we changed.
- `fix.diff`: exact changes.
- `Config/`: fixed XML (XML-only fixes).

Exceptions to that layout, added 2026-11-13:

- `Izayo_WeaponPack/` holds a standalone patch, not a modified copy:
  - `ANALYSIS.md` has the findings and user decisions.
  - `patch/7D3.0_Izayo_WeaponPack_zPatch/` is the patch mod, ready to copy into `Mods/`. It has its own `README.md` for other players.
- `archive/ZZ_ModPatch_3.4_v1.2.0.zip` is the user's own DLL mod as copied from their other PC.
- `ZZ_ModPatch_3.4_v1.2.1.zip` is our update of it (log line added).
  - Its live source is in `<game>/Mods/ZZ_ModPatch_3.4/Source/`, which is built in place.
  - The zip is the backup copy, so re-zip it after any change.

The `.csproj` files use **absolute** HintPaths into the game folder. Building: `cd <Mod>/src && dotnet build -c Release`, then `rm -rf bin obj` to keep the backup clean. Output goes to `bin/Release/<tfm>/`.

The scratchpad used originally is gone. Treat `7DaysModFixes` as the source of truth.

---

## 3. Mod list (load order, as of last verified run)

```
TFP_Harmony 1.1.0.4            IZY_FPV_GLOVESv2 1.1.0.4        IZY_20MMVMV2_R 1.1.0.4 (folder 0-7D3.0_Izayo_Visible_Mods_V2_mod)  ← XML fixed
Alter_Soundoverride 1.1.0.4    AsylumBlockTriggerFix 1.0.0     Izayo_WeaponFixes 1.1
IZY_EWP_762packV2 1.1.0.4      Izayo_WeaponRotationAndMoveFix  7DaysDeathCounter 1.0.0   ← OURS
7DaysToPrivacy 1.0.0  ← OURS   AutoFarmAndWater 3.4.1          ForgeFromContainers 1.0.2 ← DLL ported
LMST_OrganicRWG 1.1.0.0        ShynxisInventorySorter 1.8.1    SimpleTransistors 0.1.0   ← DLL ported
Stallionsdens_DoorTriggerVolumes 3.2.3.2   Stallionsdens_RwgTileBiomeTags 1.1.0   RoadShapeFix 1.0.0   Zzzzxcp_CP_Classic_All_In_One 3.3.3.3
Added 2026-11-13, not yet verified in game:
IZY_EWP_762packV2_zPatch 1.5.0 (folder 7D3.0_Izayo_WeaponPack_zPatch) ← OURS, XML patch   ZZ_ModPatch_34 1.2.1 (folder ZZ_ModPatch_3.4) ← user's own DLL
```

DLL mods present: AutoFarming, ForgeFromContainers, SimpleTransistors, ShynxisInventorySorter, LMST.OrganicRWG, OverrideSounds, AsylumBlockTriggerFix, RoadShapeFix, StallionsdensDoorTriggerVolumes, StallionsdensRwgTileBiomeTags, TestTinyMod (Izayo rotation fix). After an update, **any** of these could break, not just the ones we already fixed.

Find a mod's folder from a log name: `grep -l '<Name value="X"' <game>/Mods/*/ModInfo.xml`.

---

## 4. Per-mod knowledge

### 4.1 7DaysDeathCounter (OURS)

- **What:** label `Deaths: N` at the top-left of the HUD, shown with the toolbelt HUD group. The user asked to move it from the top-right, where it collided with the console's version text.
- **Files:**
  - `ModInfo.xml`
  - `Config/XUi_InGame/windows.xml`: `<append xpath="/windows">` window `deathCounter`, `anchor="TopLeft" pos="12,-12"`, label text `{deathstitle}: {deaths}`, `controller="DeathCounter, 7DaysDeathCounter"`.
  - `Config/XUi_InGame/xui.xml`: `<append xpath="/xui/window_group[@name='toolbelt']">`. The vanilla root is `<xui>` directly; there is **no** `ruleset` element.
  - `src/XUiC_DeathCounter.cs`, `src/7DaysDeathCounter.csproj` (net48, `Microsoft.NETFramework.ReferenceAssemblies`, output to the mod root).
  - `build.sh`: builds and zips to `dist/7DaysDeathCounter-<ver>.zip`. `--install` copies to `<game>/Mods/`.
- **Why a DLL:** vanilla `{playerdeaths}` is only bound by `XUiC_CharacterFrameWindow` (the character stats tab). No HUD controller exposes it, so XML alone can't show it.
- **Game APIs relied on:**
  - `XUiController`: `OnOpen`, `Update(float)`, `IsDirty`, `RefreshBindings()`, `public override bool GetBindingValueInternal(ref string, string)`. These are "publicized" in the game DLL, so overrides must be `public`.
  - `xui.playerUI.entityPlayer`, `XUiM_Player.GetDeaths(EntityPlayer)` (returns `EntityAlive.Died`), `CachedStringFormatterInt`, `Localization.Get("xuiDeaths")`, `[UnityEngine.Scripting.Preserve]`.
- **Controller lookup:** `ReflectionHelpers.GetTypeWithPrefix("XUiC_", name)` turns `"DeathCounter, 7DaysDeathCounter"` into type `XUiC_DeathCounter` in assembly `7DaysDeathCounter`. Renaming the class or assembly breaks the XML link.
- **Likely break points on update:** the members above get renamed, or `toolbelt` window group / `windows` root changes. Check for `deathCounter`/`XUiC_DeathCounter` in the log.

### 4.2 7DaysToPrivacy (OURS, XML only)

`Config/XUi_Menu/windows.xml` sets `visible=false` on two labels:

- `/windows/window[@name='mainMenuPlayerName']/label[@name='mainMenuPlayerNameLabel']`
- `/windows/window[@name='mainMenuDiscordButton']/rect[@name='discordButtonWrapper']/label[@name='profileName']`

If an update renames these, the log shows `WRN XML patch ... from mod "7DaysToPrivacy" did not apply`. Find the new names in `<game>/Data/Config/XUi_Menu/windows.xml`.

### 4.3 ForgeFromContainers 1.0.2 (author demo7up). DLL, ported by us.

- **Was:** thousands of `EXC Field not found: ItemValue .ItemStack.itemValue` from a Harmony postfix on `XUiC_RecipeCraftCount.calcMaxCraftable`, whenever the crafting window updated.
- **Changes for V3.4 (see `ForgeFromContainers/fix.diff`):**
  - `ItemStack.itemValue` is a field → property (backing `itemValueField`). Recompiling fixes this; no code change.
  - `ITileEntityLootable` (removed) → `TEFeatureStorage`, via `TileEntityComposite.GetFeature<TEFeatureStorage>()`.
  - `lootable.items` → `storage.ItemGrid.items` (`ItemStackGrid.items` is the live `ItemStack[]`, safe to mutate in place).
  - `Bag.GetSlots()` (removed) → `bag.ItemGrid.items`.
  - `TEFeatureStorage.bPlayerStorage` (removed) → `tEFeatureStorage.ItemGrid.PlayerOwned`. It's set in `TEFeatureStorage.OnAdded` for player-placed containers, so the meaning is the same.
  - Change notifications kept as before: `((ITileEntity)storage).SetModified()` (from `TEFeatureAbs`) and `Bag.onBackpackChanged()`.
- **Project details:** target `netstandard2.1`. References Assembly-CSharp, UnityEngine.CoreModule, 0Harmony, UnityEngine.InputLegacyModule, UnityEngine.ImageConversionModule, Newtonsoft.Json. The decompiler artifact `[module: RefSafetyRules(11)]` had to be deleted from `Properties/AssemblyInfo.cs`.
- **Patches (attribute `[HarmonyPatch(typeof(X), "Method")]`):**
  - `XUiM_Recipes.HasIngredientsForRecipe`
  - `XUiC_RecipeCraftCount.calcMaxCraftable`
  - `XUiM_PlayerInventory.HasItems` / `RemoveItems`
  - `XUiC_WorkstationMaterialInputGrid.GetWeight`
  - `ItemActionEntryCraft.OnActivated` / `RefreshEnabled`
  - `XUiC_WorkstationWindowGroup.Update`
- **Runtime config:** `<game>/Mods/ForgeFromContainers/ForgeFromContainers/config.json` (user settings, don't overwrite).
- **Installed backup:** `<game>/Mods/ForgeFromContainers/ForgeFromContainers.dll.v1.0.2-original`.

### 4.4 SimpleTransistors 0.1.0 (author botikacode). DLL, ported by us.

- **Was:** at startup, `Parent class vtable failed to initialize ... TileEntityTransistorBase`, so `InitMod` failed and the **entire mod was dead**: no blocks working, no Harmony patches.
- **Root cause:** the old DLL referenced `StreamModeRead`/`StreamModeWrite` from the **`LogLibrary`** assembly. The game moved them into `Assembly-CSharp`, so the `read`/`write` overrides on `TileEntityPoweredTrigger` no longer matched.
- **Changes (see `SimpleTransistors/fix.diff`):**
  - `TileEntityTransistorBase.write`/`read`: the decompiler emitted `public virtual` (a silent new slot) → changed to **`public override`**.
  - `(int)_eStreamMode == 2` → `StreamModeWrite.ToClient`.
  - `(int)_eStreamMode == 1` → `StreamModeRead.FromServer` (in both the base class and `TileEntity_InstantiateFromRead_Patch`).
  - Enums in V3.4: `StreamModeWrite { Persistency, ToServer, ToClient }`, `StreamModeRead { Persistency, FromServer, FromClient }`.
- **Project details:** target `net48`. References Assembly-CSharp, 0Harmony, UnityEngine.CoreModule, LogLibrary. Deleted `RefSafetyRules` from AssemblyInfo.
- **Design notes for future debugging:**
  - Transistors are `TileEntityPoweredTrigger` subclasses with `TriggerType = Switch`.
  - Block classes are referenced from `Config/blocks.xml` as `SimpleTransistors.BlockTransistorOr, SimpleTransistors`, etc.
  - `TileEntity_InstantiateFromRead_Patch` (postfix on `TileEntity.InstantiateFromRead(_br, _eStreamMode, _type, _chunk, ...)`) replaces the vanilla trigger with the transistor subclass by copying fields one by one, then reads 2 extra `Vector3i` on `FromServer`.
  - If vanilla adds fields that `read()` populates on `TileEntity`/`TileEntityPowered`/`TileEntityPoweredTrigger`, that copy list may need updating. Compare it against those three `read()` bodies.
  - Not copied, deliberately: `TriggerType` (default Switch is correct) and `heapMapUpdateTime` (self-resetting).
- **Patches and current signatures** (all verified in V3.4):
  - `TileEntityPowered.RemoveWires()`, `.DrawWires()`, `.SetParentWithWireTool(IPowered newParentTE, int wiringEntityID)`
  - `PowerManager.LoadPowerManager()`, `.SavePowerManager()`, `.AddPowerNode(PowerItem node, PowerItem parent = null)`, `.RemovePowerNode(PowerItem node)`
  - `NetPackageWireActions.ProcessPackage(World _world, GameManager _callbacks)`
  - `TileEntity.InstantiateFromRead(...)`
- **Healthy log line:** `INF [SimpleTransistors] loaded correctly`.
- **Installed backups:** `SimpleTransistors.dll.v0.1.0-original` and `SimpleTransistors.pdb.v0.1.0-original` in the mod folder. The stale pdb was moved aside so it doesn't mislead.
- **User-verified:** wiring works, survives save/reload.

### 4.5 0-7D3.0_Izayo_Visible_Mods_V2_mod (IZY_20MMVMV2_R 1.1.0.4, author IZY). XML fix by us.

- **Was:** at world load, `ERR XML loader: Loading and parsing 'sounds.xml' failed` / `EXC An item with the same key has already been added. Key: ui_denied`. Sound loading aborted from that point.
- **Cause:** the mod `<append xpath="/Sounds">`s a silent `ui_denied` (`#@modfolder:Resources/modded_silent_denied.unity3d?modded_silent_denied`). Vanilla now also defines `ui_denied`.
- **Fix:** before the append in `Config/sounds.xml`, added:
  ```xml
  <remove xpath="/Sounds/SoundDataNode[@name='ui_denied']" />
  ```
  The mod's silent version still applies, as the author intended.
- **Copies:** fixed and original in `7DaysModFixes/Izayo_Visible_Mods_V2/`.
- **If it recurs with another name:** the mod appends 77 sounds, so diff its `SoundDataNode` names against vanilla (§6.4) and add one `<remove>` per collision.

### 4.7 7D3.0_Izayo_WeaponPack (IZY_EWP_762packV2 1.1.0.4, author IZY). Standalone XML patch mod by us.

- **Approach:** the user prefers fixes as a **separate patch mod**, so they can be shared. Don't edit the original mod folder.
- **Source mod (the one we patch):** https://www.nexusmods.com/7daystodie/mods/12005
- **Patch location:** `7DaysModFixes/Izayo_WeaponPack/patch/7D3.0_Izayo_WeaponPack_zPatch/`.
  - Installed by copying it into `<game>/Mods/`.
  - The folder name sorts right after `7D3.0_Izayo_WeaponPack`, so it loads after the pack.
- **Docs:** `Izayo_WeaponPack/ANALYSIS.md` has the full findings and user decisions.
- **What it does:**
  - Tag fixes: DE .50 single → `44enforcer`; `.50 cal` gets `ammo`.
  - Share-preserving weapon loot: `IZYP_groupWeaponsT{1,2,3}_{Class}` pickers replace the vanilla `*_Ranged` class entries.
  - `.50 cal` gated at `ProbT2Cap`.
  - Red-bag rare drop: `IZYP_ProbT4RareBoss`, 3% from loot stage 146, for the M2 and Rock Launcher.
  - T3 upgrade-kit bonus fixes (Lever Action `LVAR`, M1911, M590 via tag `IZYP_M590`, AKM).
  - The kits are defined in `0-7D3.0_Izayo_Visible_Mods_V2_mod/Config/item_modifiers.xml`.
- **Engine facts (verified by decompiling):**
  - A lootgroup **must be defined before it is referenced**. `LootFromXml` throws "has not been defined before being reference".
  - A lootgroup with no `count` picks 1 entry.
  - `force_prob="true"` in a `count="all"` group rolls against the prob template.
  - `<csv op="add|remove" delim=",">` edits single tags in an attribute.
- **Offline check without launching the game:**
  - A .NET patch-chain simulator applies vanilla plus all mods in load order and reports any op that matches nothing.
  - Source is saved in `7DaysModFixes/tools/patchsim/` (see its README).
  - Python `lxml` and pip aren't available on this machine.
- **If it breaks after an update:** look for `WRN XML patch ... from mod "IZY_EWP_762packV2_zPatch" did not apply`. The pack's group or item names probably changed.
- **Deferred (user's call):**
  - Upgrade kits on vanilla guns.
  - Kit loot weight (they take ~18% of T2/T3 weapon rolls).
  - Quest T2 group giving the UK3 kit.
  - Trader stage templates.

### 4.8 ZZ_ModPatch_3.4 (ZZ_ModPatch_34 1.2.1, author: the user). Harmony DLL with source.

- **Origin:** written on the user's other PC and copied over. Installed here on 2026-11-13 as `<game>/Mods/ZZ_ModPatch_3.4/`.
  - Source is in `Source/`. The zip is `7DaysModFixes/archive/ZZ_ModPatch_3.4_v1.2.0.zip`.
  - The `.csproj` uses paths relative to `Mods/ZZ_ModPatch_3.4/Source`, so build it in place: `dotnet build -c Release`.
- **It fixes three vanilla V3.4.0 null-reference bugs**, each confirmed in this machine's Assembly-CSharp:
  - `ObjectiveEntityKill.InternalToParametersDictionary`: `entityNames.Clone()` is null for `target_tags` kill objectives, which stalls the quest. A safety-net finalizer also covers `BaseObjective.ToParametersDictionary`.
    - Dormant on this PC: no quest here uses kill objectives. It matters for AEC on the other PC.
  - `BlockShapeModelEntity.IsObstructionForDamageState`: `damageStates` is null for porta-potties and manhole hatches at 1 HP. The crash kills the pathfinding thread, so all zombies freeze.
    - Safety-net prefixes on `GamePath.TraversalProvider(NoBreak).CanTraverse(Path, GraphNode node, int)` treat null nodes as blocked.
  - `PrefabInstance.ResetBlocksAndRebuild` (iterator): `chunkSync.ResetStability()` has no null check, so an unloaded chunk on a big POI leaves the quest owner stuck at the rally point.
    - The transpiler swaps the single call for a null-safe helper.
    - It logs a warning if the call count is ever not 1.
- **v1.2.1 (2026-11-13, built here):**
  - Logs `[ModPatch34] Prevented zombie pathfinding crash: '<block>' ...` (INF, once per block type per session) when the door-check fix fires. This gives positive evidence the fix prevented a freeze.
  - The v1.2.0 DLL is backed up as `ModPatch34.dll.v1.2.0-original`.
  - The distributable zip is `7DaysModFixes/ZZ_ModPatch_3.4_v1.2.1.zip`. The other PC still has v1.2.0 until the user copies it over.
  - After building in place, `rm -rf Source/obj Source/bin` so no stray DLLs remain.
- **Healthy log line:** `[ModPatch34] v1.2.1 active ...`, plus `[ModPatch34] POI reset fix applied` when the transpiler first runs.
- **After a game update:** re-check all 5 targets (§6.3). The transpiler is IL-sensitive. Check whether vanilla fixed these bugs, which would make the patch unnecessary.

### 4.9 Make Crafting Relevant Again (OURS, two sibling mods, built and user-tested 2026-12-24 on V 3.5.0)

- **Project folder:** `7DaysModFixes/MakeCraftingRelevantAgain/`. `DESIGN.md` has every rule and decision.
  - Installed copies in `Mods/` are identical to the project folders.
- **`MakeCraftingRelevantAgain_ModQuality`** (XML only, EAC safe).
  - Crafted item-mod quality = 1 + the highest governing perk level. Cost = b + a·(q−1).
  - Generated from `MOD_PERK_TABLE_Modified.ods` (the user's source of truth) by `tools/gen_modquality.py`. Never hand-edit the Config files.
  - After a game update, re-run the generator: it aborts if a vanilla mod recipe changed.
  - Workstation tools (v1.2.0) are governed by magazine skills (`SKILL_IDS`: ODS names "Workstations magazines"/"Food magazines"): Q1 at vanilla's unlock level (or 1, adding `learnable` + an unlock, if vanilla never locked it), Q6 at the skill's max_level, evenly spaced. `PERK_QUALITY`/Master Chef was removed in v1.2.0. Workstation-tool recipes: vanilla's `CraftingTier base_set` and old `perc_add` are removed and b (what vanilla really charged) is set as the base count; the generator checks this against vanilla.
  - Quality steps live on the hidden `skillGeneralPerks` skill (OR requirements via `compare_type="or"`). Recipe effect groups get no entity, so they can't check perks.
  - **One passive per effect_group, on purpose (v1.0.1).** Evaluating a `ProgressionLevel` requirement can run a nested `PerkLevel`/`AttributeLevel` lookup that overwrites the player's shared `MinEventContext.Tags`. This only happens when a buff or item changes attribute or perk levels (e.g. the Charismatic Nature party buff in co-op) and the level isn't cached yet this frame. The game re-applies the tags only per effect_group (`MinEffectController.ModifyValue`). In v1.0.0 all 100 passives shared one group, so the later steps failed their tag check: Q2 instead of Q6, intermittently. Never merge them back into one group.
- **`MakeCraftingRelevantAgain_CraftedBonuses`** (Harmony DLL `MCRACraftedBonuses.dll`, EAC off, everyone installs).
  - Crafted stat items get the loot roll (crafter's game stage) plus perk bonuses.
  - Transpilers on `XUiC_RecipeStack.outputStack` and `TileEntityWorkstation.HandleRecipeQueue`, after `newobj ItemValue(int,int,int,bool,string[],float)`.
  - **Tuning:** every value lives in `CraftedBonusesSettings.xml` in the mod folder (v1.1.0): world chance ×1/3, crafted ceiling 0.8, per-level table, perk overrides. Don't hardcode new values; add them there.
  - **Healthy log:** `[MCRA] Settings loaded: ...` and `[MCRA] Crafted Bonuses v1.3.0 active`, then one `[MCRA] craft: ...` / `[MCRA] workstation: ...` line per crafted weapon or tool.
  - **v1.3.0 (2026-12-27, made on the Windows PC, merged from branch `make-crafting-relevant-again`):** bonuses ignore crafted quality (always the item's Q6 rows), and a lost-perk fix for saved/shared workstation queues. Installed on both PCs. Quality fix user-tested on both (Linux: Q1 SKS, perkdeadeye=3, 2 bonuses, MagazineSize +88.5%). **Lost-perk fix not tested yet** (user will test later). Release zip `MakeCraftingRelevantAgain/releases/MakeCraftingRelevantAgain_CraftedBonuses_v1.3.0.zip` (2026-12-27, user's request); v1.2.0 zip moved to `archive/`. Details: `MakeCraftingRelevantAgain/DESIGN.md` "v1.3.0".
  - **Broken after update:** `[MCRA] ... injection point not found`.
  - Build in `Source/` with `dotnet build -c Release`, then `rm -rf Source/obj Source/bin`.

### 4.10 Better Drone Behavior (OURS, built and user-tested 2026-12-24: "massive improvement"; multiplayer untested)

- **Project folder:** `7DaysModFixes/BetterDroneBehavior/`. `DESIGN.md` has the vanilla analysis and the decisions.
- **What it does:** Harmony patches on `EntityDrone` `idleState` (prefix, plus a transpiler for `FollowDistance + 2`), `followState` (postfix) and `onInterruptState` (prefix).
  - While the owner has the combat buff (`buffBDBCombatActivity`, from player triggered effects) and the drone is in front, it repositions behind the owner, using vanilla's rear follow spots.
  - Hysteresis: stop at 5 m, resume above 10 m.
- **Where it runs:** the AI runs on the host/server only. The host-only install is unverified.
- **Settings:** `BetterDroneBehaviorSettings.xml`; buff duration in `Config/buffs.xml`.
- **Healthy log:** `[BDB] Settings loaded` and `[BDB] Better Drone Behavior v1.1.0 active`.
- **v1.1.0 dig mode:** prefix on `EntityDrone.updateState`, triggered by `buffBDBDigging` (XML). Host-only like the rest.
- **User's fallback if it plays badly:** keep only the "nudge" (wake from idle).

### 4.11 Open Contract Quests (OURS, in progress: M2b done 2026-12-27)

- **Project folder:** `7DaysModFixes/OpenContractQuests/`.
  - `DESIGN.md` has all the user's decisions, the vanilla code findings, the build order and the open checks.
  - `ORIGINAL_PROPOSAL.md` is the starting write-up; DESIGN.md wins where they differ.
- **Planned shape:** Harmony DLL plus XML, EAC off, every player installs it. Settings in `OpenContractQuestsSettings.xml`, with these toggles: keep claimed POIs clear, vanilla POI missions, Chunk Reset protection.
- **Build order:**
  1. claimed-POI list plus respawn suppression,
  2. Claim contracts,
  3. Reclaim contracts,
  4. vanilla-missions toggle and Chunk Reset protection.
- **Progress:**
  - M0 (v0.1.0, `ocq` command) user-tested 2026-12-26.
  - **M1 (v0.2.0) user-tested 2026-12-26:** claimed-POI list, Wild/Claimed/Contested, respawn suppression. Fetch-on-claimed check passed 2026-12-27.
  - **M2a (v0.3.0) user-tested 2026-12-27:** 4 Claim contract items (`Config/items.xml`, `Config/Localization.csv`; the game ignores `Localization.txt`), stock added in code at each quest-trader restock (fixed counts per trader tier, tier-2 gate), stamped with the selling trader ("Issued by"), not resellable. `ocq stock` / `ocq restock` for testing. Review decisions: `OPEN_QUESTIONS.md`.
  - **M2b (v0.4.0) user-tested 2026-12-27:** hold-R wheel (Start Claim / Check Eligibility; opened by patching `Inventory.IsHoldingDynamicMelee`, used only by the wheel check), server eligibility check with vanilla's rules, NetPackages for client/server.
  - **M2c (v0.5.0) committed 2026-12-27:** Start Claim opens vanilla's quest offer with the location preset and the issuing trader as quest giver; Failed state; message priority (DESIGN.md); one unfinished job per trader. Remaining M2c checks are listed in ROADMAP.md. Dev settings have `<Log value="true"/>`: every testable outcome must reach the log (user rule); set false at M5.
  - **M3 (v0.6.0) committed 2026-12-27:** Reclaim contracts (claimed, failed or stale-contested locations), "Start Reclaim" wheel label, note icon `challengeQuestMaster`. Tested in game.
  - **M4 (v0.7.0) committed 2026-12-27:** emptied loot containers in claimed locations never refill (`RespawnLootInClaimed`, default false); test commands `ocq failed/contested/expire`. Chunk Reset protection was built and then dropped completely (misread design; reasoning in DESIGN.md). No vanilla-missions toggle: the "POI Quests" sandbox option does it. Tested in game. Note: `setgamepref LootRespawnDays` has no effect (sandbox option); test with `settime` skips longer than the world's loot respawn days.
  - **M5 part 1 (v0.8.0) committed 2026-12-27:** Show Locations (contract wheel toggle; nearest 3 eligible locations within 1 km as map/compass/on-screen markers, labels like "Restore Power Claim: {name}"), Infested prices 750/1500 (per-type `price` in the stock lines), accepted text pass, README. User-tested solo. Release zip `OpenContractQuests/releases/OpenContractQuests_v0.8.0.zip` (Log on) for the co-op test with the user's brother; every player installs it.
  - **Co-op test passed 2026-12-27** (v0.8.0, installed on the Windows PC from the release zip): 4 Infested Claims, shared both ways, no OCQ errors. Results and what is still uncovered: ROADMAP M5.
  - **v0.8.1 (2026-12-28, installed on the Linux PC, not tested):** attached `part_` prefabs now follow their location (DESIGN.md).
  - **v0.8.2 (2026-12-28, installed on the Linux PC, not tested):** `ClaimsOnly` setting, default off (DESIGN.md); This PC ran with it true from 2026-12-28; **set back to false (the default) on 2026-12-28 at the user's request**, so the installed settings now match the repo. v0.8.2 user-tested 2026-12-28 (parts at farm_04, ClaimsOnly, stock ratios).
  - **v0.8.3 (2026-12-28, installed on the Linux PC):** parts belong to the largest overlapping location with quest tags, not a city-block prefab. Healthy log: `v0.8.3 active`. Its release zip is now in `archive/`.
  - **v0.8.4 (2026-12-31, made and installed on the Windows PC, user-tested there; **installed on the Linux PC 2026-12-31** (settings unchanged: ClaimsOnly false), not yet loaded there):** "Contracts" tab in the trader window (`Config/ui_display.xml` plus the items' `Group`; ROADMAP M5). Healthy log: `v0.8.4 active`. Release zip now in `archive/`.
  - **v0.9.0 (2026-12-31, M6 Claim Survey; installed on the Linux PC; user-tested 2026-12-31 on Linux: Show All, per-type toggles, 30 s refresh, quick tap, failed and contested marks, leaving the world all OK; dropping it OK 2027-01-01 (marks stay if a second survey is carried: user says acceptable); still untested: unlimited range, co-op):** reusable trader item (1000, Contracts tab) whose hold-R wheel marks nearby Claimed (custom flag sprite), Contested (Run and Gun) and Failed (X) locations, icon + distance only; wild unmarked; 2 km (`<ClaimSurvey range>`, 0 = unlimited), refresh 30 s, marks persist while carried. Text and flag await user approval. Adjustments are 0.9.x (user). Healthy log: `v0.9.0 active`, `Claim Survey: ...` lines. ROADMAP M6. Release zip `OpenContractQuests/releases/OpenContractQuests_v0.9.0.zip` (Log on; for the co-op test with the brother, every player installs it); v0.8.4 zip archived.
  - **Known, not fixed** (OCQ's DESIGN.md): 56 AEC missions claim a location before it is cleared. The user postponed the AEC fix: don't start it unasked, and present a plan first.
  - Next: the remaining co-op cases, then the final release. Deferred: logging decision (user: outside players sending logs would help). Player-facing text is drafted for the user's approval (rules in ROADMAP.md).
- **Healthy log:** `[OCQ] Open Contract Quests v0.8.0 active`, a `[OCQ] Restock: ...` line when a trader restocks, and `[OCQ] Loaded N claimed POIs from …/OpenContractQuests.xml` (or "No claimed-POI file yet").
- **Don't start the next milestone without the user's go-ahead.**

### 4.12 Discard Loot Bag (OURS, v1.0.0 released, v1.1.0 built 2026-12-28)
- Idea and decisions: `DiscardLootBag/DESIGN.md`. A confirm-first "Discard" button that deletes what's left in a **zombie** loot bag so the bag disappears. Zombie bags only (they open in `XUiC_BagStorageWindowGroup`, shared with vehicles, drones and dropped bags). Harmony DLL, EAC off.
- **v1.0.0 built and installed on the Linux PC 2026-12-28 (`Mods/DiscardLootBag/`), not yet tested in game.** After the first test: one click **drops** every unlocked stack to the ground (like dragging out; game's own dropped-item lifetime, vanilla 60 s), no prompt; locked slots kept; trash icon left of the lock button, tooltip "Discard items to ground"; an emptied bag's window closes by itself (like Take All). Drop version and auto-close user-tested OK 2026-12-28 (single player); co-op untested. Healthy log: `[DLB] Discard Loot Bag v1.0.0 active`; all lines start with `[DLB]`. Test plan in DESIGN.md. Release zips: `DiscardLootBag/releases/DiscardLootBag_v1.1.0.zip` (v1.0.0 in `archive/`).
- **v1.1.0 (built and installed 2026-12-28; crate window user-tested OK, bag-window additions and co-op untested):** the button on every temporary container: entity containers that the game removes when emptied (zombie bags, dropped bags, airdrops, Twitch boxes; never death backpacks) and world containers whose loot list has `destroy_on_close` (crate window: piles, bags, safes, desks, mailboxes...). Rules and data in DESIGN.md "v1.1.0".

### 4.13 Sight Tuner (OURS, troubleshooting tool, v1.1.0, pushed c263315)
- Design, build notes and test plan: `SightTuner/DESIGN.md`. Not a gameplay mod, not shipped with the zPatch. Harmony DLL, EAC off. Installed at `Mods/SightTuner/`.
- Console `sighttuner` / `stune` (`st` is the game's settime) opens an IMGUI panel (a `GUIWindow` with `alwaysUsesMouseCursor`) that holds the gun aimed and live-tunes the sight offset, aim zoom and weapon FOV; "Log XML" writes patch lines to the log. Every line starts with `[ST]`. Healthy log: `[ST] Sight Tuner v1.1.0 active`.
- **Tested 2026-12-29:** works on a vanilla pistol. It has no effect on the M2 Browning, whose custom rigs ignore `vp_FPWeapon`.
- v1.1.0 adds `stune watch [on|off]`, which logs aim changes (with their cause) and animator states. It found the M2 problem: the model left the pack's camera anchor on the first shot. That was fixed in the zPatch (§0.1, ANALYSIS.md §I).
- Installed on the Linux PC only. No release zip (troubleshooting tool).

### 4.6 Known harmless noise (do NOT chase unless the user asks)

- `ERR [Discord][Log] Unable to write first value to registry`: Wine/Proton.
- `ERR [HResult] FAILED (0x89235208 = E_XBL_NOT_INITIALIZED)`: Xbox Live on shutdown.
- `WRN [Discord]...` RPC chatter, `WRN [EOS]...` cache.
- `WRN [PlayerModOptions] Main menu btnModOptions not found`: from AutoFarmAndWater's options UI.
- `WRN XML patch for "XUi_InGame/templates.xml" from mod "AutoFarmAndWater" did not apply` ×2: `ingredient_row` label `overflow`/`max_line_count`. Cosmetic only. A possible future fix is to find the new path in vanilla `XUi_InGame/templates.xml`.
- `WRN Type:ItemClassWildChicken ... missing the UnityEngine.Scripting.Preserve attribute`: vanilla.

---

## 5. Error signature → meaning → fix

| Log signature | Meaning | Fix |
|---|---|---|
| `EXC Field not found: T .Class.member` | Mod DLL compiled when `member` was a field; it's now a property or renamed. | Recompile against current game; if renamed, find the new name in decompiled game type. |
| `EXC Method not found: ...` / `MissingMethodException` | Game method signature changed or removed. | Recompile; fix call sites from compile errors. |
| `Parent class vtable failed to initialize ... type:X` / `TypeLoadException` / `ReflectionTypeLoadException` | A mod type overrides or implements a game member whose signature or types moved assemblies. The whole mod fails to load. | Recompile **and** make sure overrides are `override` (§7 #1). |
| `Failed initializing ModAPI instance on mod 'X'` | Exception inside `IModApi.InitMod`, usually `Harmony.PatchAll()` failing (patch target renamed or param names changed) or one of the above. | Read the stack trace under it. Check every `[HarmonyPatch]` target (§6.3). |
| Harmony: `Patching exception in method null` / `Undefined target method` / `Parameter "x" not found` | Patch target renamed, or the injected param names (e.g. `_itemStacks`) no longer match the game method's. | Rename target or parameters to match the current signature. |
| `Stack trace ... (wrapper dynamic-method) Class.DMD<...>` | Error happening inside a Harmony-patched method. The patch body is the culprit. | `strings -a <mod.dll> \| grep <MethodName>` across `Mods/*/*.dll` finds which mod patches it. |
| `XML loader: Loading and parsing 'X.xml' failed` + `same key has already been added. Key: K` | Two definitions of `K` (vanilla plus a mod, or two mods). | `<remove>` the duplicate before the mod's append, or drop it from the mod. |
| `WRN XML patch for "F" from mod "M" did not apply: <op xpath="...">` | XPath no longer matches vanilla. | Find the element's new location in `<game>/Data/Config/F`, then update the xpath. |
| Console shows tons of red repeated lines when opening a UI | Usually a per-frame UI patch failing. | As above; count with `grep -c`. |

---

## 6. Playbook / commands

Let `G="/mnt/data/Steam/steamapps/common/7 Days To Die"` and `LD=/mnt/data/Steam/steamapps/compatdata/251570/pfx/drive_c/users/steamuser/AppData/Roaming/7DaysToDie/logs`.

### 6.1 Triage the newest log

```bash
L=$LD/$(ls -t $LD | grep output_log | head -1)
grep -m1 "INF Version:" "$L"
grep -n " ERR \| EXC " "$L" | cut -c1-220
grep -o "EXC [^:]*: [^ ]* [^ ]* [^ ]*" "$L" | sort | uniq -c       # collapse spam
grep -n "WRN XML patch" "$L"
grep -n "Loaded Mod:\|Failed\|loaded correctly" "$L"
grep -n -m1 -A25 "<signature>" "$L"                                # full stack trace
```

### 6.2 Port a DLL mod

```bash
cd /mnt/data/Projects/7DaysModFixes/<Mod>/src     # or decompile fresh into a new dir (§1)
dotnet build -c Release 2>&1 | grep -E "error CS|warning CS" | sed -E 's#^[^(]*\(([0-9]+),[0-9]+\): #\1: #; s# \[/.*##' | sort -u
```

- Fix each error by decompiling the relevant game type (`ilspycmd -t Type`) and finding the replacement member. Grep for related names: `ilspycmd -l ic Assembly-CSharp.dll | grep -i <word>` lists classes and interfaces.
- For a fresh decompile:
  - fix the HintPaths, which ILSpy makes relative (`sed -i 's#\(\.\./\)\+mnt/data#/mnt/data#g' *.csproj`),
  - delete `[module: RefSafetyRules(...)]` from AssemblyInfo,
  - look for `//IL_...: Unknown result type` comments (they flag types that didn't resolve, often the exact break).
- Rebuild with `--no-incremental` so you see **all** warnings. Then **back up** the installed DLL (`cp --update=none X.dll X.dll.v<ver>-original`) and copy the new DLL in.

### 6.3 Verify Harmony patch targets still match

```bash
grep -rh -A3 "\[HarmonyPatch" src/ | grep -v "^--"            # targets
grep -rh "static .* \(Prefix\|Postfix\|Transpiler\)(" src/       # injected param names
# then for each target: ilspycmd -t <Type> ... | grep -E "<Method>\("
```

Parameter names in a Prefix/Postfix (other than `__instance`, `__result`, `___field`) must equal the game method's parameter names. Transpilers (none in our fixed mods) need IL review.

### 6.4 Find XML collisions

```bash
grep -oh 'SoundDataNode name="[^"]*"' "$G/Data/Config/sounds.xml" | sort -u > /tmp/v.txt
grep -oh 'SoundDataNode name="[^"]*"' "$G/Mods/<mod>/Config/sounds.xml" | sort -u | comm -12 - /tmp/v.txt
```

The same pattern works for `item name=`, `block name=`, `buff name=`, etc. Better still: simulate the patch chain in Python with `ElementTree` (vanilla, then each mod's ops in folder-sort order), then count duplicate names.

### 6.5 Rebuild our death counter

```bash
cd /mnt/data/Projects/7DaysDeathCounter && ./build.sh --install
```

---

## 7. Pitfalls learned the hard way

1. **Silent override loss.** When a base-class signature changed, ILSpy emits the mod's method as `public virtual`, not `override`. It compiles (warning CS0114) but the game never calls it. Example: SimpleTransistors `read`/`write`, which would have lost transistor wiring on save. **Always grep decompiled mod source for `public virtual` / `public new` and build with `--no-incremental` to catch CS0114/CS0108.**
2. **"Compiles" ≠ "fixed".** Harmony targets are strings, and param names are matched at runtime. Verify them (§6.3). Check the log after launch.
3. **A crash in one XML load can hide later errors.** Re-check after each fix; one duplicate in `sounds.xml` aborted the whole file.
4. **Game types are "publicized".** Members show `[PublicizedFrom(EAccessModifier.Private/Protected)]` but are `public` in the DLL. Overrides must be declared `public`.
5. **Never leave extra `.dll` files in a mod folder.** The loader loads every `*.dll`. Name backups `*.dll.v<ver>-original`, so the name doesn't end in `.dll`.
6. **Don't run anything from decompiled third-party code.** Only build it. Use `python3 -I` for any scripts touching mod files.
7. **ilspycmd** needs `DOTNET_ROLL_FORWARD=Major` here. A tiny `dotnet run` metadata-reader console app hung for 5 minutes on first-run setup; `strings -a mod.dll | grep -x <AssemblyName>` was enough to list assembly refs.
8. In-place `Edit` of files under `<game>/Mods/` is fine, but **copy the original into `7DaysModFixes/<Mod>/original/` first**.

---

## 8. Verification checklist (do all, report honestly)

- [ ] Newest log: no ` EXC `; ` ERR ` limited to §4.6 noise.
- [ ] `Loaded Mod:` present for every mod in §3; no `Failed initializing ModAPI`.
- [ ] `INF [SimpleTransistors] loaded correctly`.
- [ ] `[ModPatch34] v1.2.1 active` and no `[ModPatch34] Failed to initialize`.
- [ ] No `WRN XML patch ... from mod "IZY_EWP_762packV2_zPatch" did not apply`.
- [ ] `Loaded (local): sounds` with no duplicate-key error.
- [ ] `grep -c "Field not found"` = 0 after the user opens the crafting window (Tab).
- [ ] Ask the user to confirm in-game:
  - death counter visible top-left and increments on death,
  - forge pulls from nearby boxes,
  - transistor wiring survives save/reload.
- [ ] Back up: update `src/`, `original/`, `fix.diff`, `README.md`, and **this file** (bump "Last verified working" at the top).

## 9. Rollback

- **DLL mods:** delete the installed `X.dll`, then rename `X.dll.v<ver>-original` → `X.dll`. Copies are also in `7DaysModFixes/<Mod>/original/`.
- **Izayo sounds:** copy `7DaysModFixes/Izayo_Visible_Mods_V2/original/sounds.xml` back over `<game>/Mods/0-7D3.0_Izayo_Visible_Mods_V2_mod/Config/sounds.xml`.
- **Death counter:** `rm -rf "<game>/Mods/7DaysDeathCounter"`.
- **Izayo weapon pack patch:** `rm -rf "<game>/Mods/7D3.0_Izayo_WeaponPack_zPatch"`.
- **ZZ_ModPatch:** `rm -rf "<game>/Mods/ZZ_ModPatch_3.4"`.

## 10. If the original authors release updates

Prefer the official update. Install it, and if it works, our port is obsolete; note that here. If an official update overwrites our fixed file but is still broken, re-apply `fix.diff` (or redo the port) against the new version.
