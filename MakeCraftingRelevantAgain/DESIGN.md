# Make Crafting Relevant Again: Light Crafting Overhaul

Two sibling mods. Each works on its own.

| Mod | What it does | Type | EAC | Multiplayer install |
|---|---|---|---|---|
| **Part 1: mod quality** | Crafted item-mod quality follows perk level; cost scales with quality | XML only | Safe | **Everyone, since v1.2.0.** The server sends recipes, progression and item configs to joining players, but the skill-page buttons are UI, which each player loads locally. |
| **Part 2: crafted bonuses** | Crafted weapons and tools roll bonus attributes, better with perks | C# DLL (Harmony) | Must be off | **Everyone** (see below) |

## Balance goals (user's rules, 2026-12-26)

Check any balance change against these.

1. **Quality 6 is end game and should be expensive.** A player who focuses can still slowly build one super weapon by mid-game, and that is fine. A full Q6 loadout by mid-game is not the intent.
2. **Mastery beats random loot, on purpose.** It isn't free: rank 5 of a weapon perk needs the attribute at 10 (9 plus a +1 helmet mod), plus the perk points, magazines, materials and a legendary part.
3. **Specializing early should pay off, in co-op and solo.**
   - Co-op: rolls use the crafter's perk and stay on the item, so each player can master one weapon type and craft it for the group. Pooling magazines and legendary parts makes sense. The specialist keeps an edge, because the perk's own combat bonuses don't transfer with the weapon.
   - Solo: specialize in one thing early and let loot cover the rest.
4. **Loot stays relevant:** it supplies the legendary parts, covers what you didn't specialize in, and keeps the best single rolls and the rare jackpot.

**Crafted vs loot** (5 attributes, default settings; **only valid at game stage 16–19**, see the v1.3.0 note in part 2). Averages come from the simulation in "Settings" below. The other loot figures are estimates that treat every attribute as equally valuable and boosted loot rolls as evenly spread over +10–50%.

| | Loot | Crafted, perk 1 | Crafted, perk 3 | Crafted, perk 5 |
|---|---|---|---|---|
| Average total boost (stars × star value) | ~45% | ~41% | ~61% | ~105% |
| Lowest possible total | 0% (~17% of drops) | – | – | ~68% (two stars at +34%) |
| Best single roll | +50% | +42% | +42% | +42% |

- The crafted figures already include the natural rolls (at 1/3 of loot's chance) that the perk bonuses are added to. Don't add them again.
- At perk 5, even the unluckiest craft beats about 3 in 4 loot drops, and an average one about 19 in 20.
- If mastery ever feels too strong: lower perk 5's `extra_chance` first (it keeps the guaranteed two bonuses). If Q6 comes too early: raise the ODS "Legendary parts at Q6" column.

## Part 1: mod quality

Part 1 details: **`MOD_PERK_TABLE_Modified.ods` is the source of truth** (the user's edits, 2026-12-24; one row per ingredient; build from it). `MOD_PERK_TABLE.xlsx` and `MOD_PERK_TABLE.md` are my original drafts.

The user's rule for perks: *a mod fitting on an item does not make that item's perk a governing perk.* Changes from the draft: Robotics Inventor dropped from the magazine extender and weighted head; Rad Remover uses **Physician**; Brawler, Miner 69'r and Salvage Operations dropped from the blade mods (Miner 69'r stays on Diamond Tip); Pummel Pete added to Burning Shaft. No `a` values changed.

Only one drone mod (Stun) has quality levels. The other six drone mods have none, so they're out of scope.

**Workstation tools (ModQuality v1.1.0, 2026-12-25, user's request).** The four tools that have quality get the same treatment: cooking grill, cooking pot, bellows, anvil. They are extra rows in the ODS. User decisions:
- Anvil and bellows: **Advanced Engineering**, perk 0–5 = Q1–Q6.
- Grill and pot: **Master Chef**, which has only 3 levels costing 1/2/3 skill points. User rule: perk 0 = Q1, 1 = **Q2**, 2 = **Q4**, 3 = **Q6** (6 points for Q6, about what a 5-level perk costs). Q3/Q5 come from loot/traders. Steps are +1/+2/+2 (`PERK_QUALITY` in the generator).
- Vanilla forces the grill, pot and anvil recipes to tier 1 (`CraftingTier base_set 1` in the recipe, applied after our passive, so it would cancel it) and adds an old `CraftingIngredientCount perc_add` (+25% at tier 1). Both are removed. **b = what vanilla really charged** (e.g. grill 31 iron, anvil 1250 iron / 125 clay) and is written as the recipe's base count. Exception: the pot's scrap recipe, whose vanilla +25% targets `unit_iron` by mistake and never applied, keeps b = 25.
- `a` ≈ b/5 (Q6 ≈ 2× Q1), proposed by me, editable in the ODS.
- Grill, pot and anvil are crafted at the forge (both the forge-units and no-smelter variants share a recipe name; ingredients tell them apart). The forge uses the same crafting panel with quality arrows. The bellows is a backpack recipe.
- **v1.1.1 fix (2026-12-25):** the user's v1.1.0 test showed grill, pot and anvil stopping at Q5 (bellows reached Q6). Cause: vanilla's Advanced Engineering perk has `CraftingTier base_set 0..5` for recipes tagged `perkAdvancedEngineering`, and it runs after our steps. So all three simply got that perk's level, and Master Chef had no effect. The tag is now removed from the three recipes; the perk's crafting speed bonus is kept by adding the recipe names to its `CraftingTime` effect. The generator does this for any recipe with such a tag.
- **v1.2.0 redesign (2026-12-26, user's rule):** the four tools no longer follow perks; they follow the magazines ("there are perfectly good magazines"). Rationale (user): the anvil and bellows are unlocked by magazines, not schematics, so vanilla's own model for book-unlocked quality items (tools and weapons gain quality along their magazine skill) fits them directly; the grill and pot follow by extension. Deliberate difference: vanilla items reach Q6 a few levels after they unlock, but these need the skill's max level, which the user considers good balance. Anvil and bellows: Workstations (Forged Ahead) skill; grill and pot: Food skill. Q1 at the level where the recipe unlocks (vanilla's: bellows 8, anvil 20; grill and pot were never locked in vanilla, so they become learnable and unlock at Food 1), Q6 at the skill's max_level (75 / 100), Q2..Q5 evenly spaced and rounded: bellows 21/35/48/62, anvil 31/42/53/64, grill and pot 21/41/60/80. Uses vanilla's gun pattern (`CraftingTier base_add level="..." value="1,2,3,4,5"` in the crafting skill; the game truncates the interpolated value). The having-a-forge prerequisite stays informal. Cost scaling (a·x + b) is unchanged. Master Chef and Advanced Engineering no longer affect their quality; the v1.1.1 tag removal and CraftingTime bonus stay. The other mods stay perk-based. ODS rows name "Workstations magazines" / "Food magazines" (`SKILL_IDS` in the generator; `PERK_QUALITY` removed).
- Status (v1.2.0): built 2026-12-26, generator-verified and patchsim-clean, installed on the Linux PC. **User-tested 2026-12-26:** quality follows magazines; skill-page rows and SkillUnlockPager page buttons work as expected. On the Windows PC as part of v1.3.0 (2026-12-26).
- Skill-page rows (v1.2.0, user request 2026-12-26: "we are not shortcutting this"): each magazine-governed tool gets a quality row in its skill page (vanilla gun-row style: `display_entry item=... unlock_level="Q1..Q6 levels"`). Tools sharing a skill and levels share one row (grill + pot, named via the mod's Localization.csv). Rows go after the vanilla row that unlocks the tool (bellows after Workstations T1, anvil after T2), else at the end (Food). The skill window shows only 5 rows and vanilla hides the pager for mouse/keyboard; Auto Farm And Water's 10 rows had already pushed Workstations T3–T5 out of reach. ModQuality alone also needs it (vanilla Workstations has exactly 5 rows; +bellows +anvil = 7 hides T4/T5). The pager patch (shows the pager under the table, 5 rows per page) is bundled in ModQuality's `Config/XUi_InGame/windows.xml` (hand-written) and also kept as the standalone mod `SkillUnlockPager` (repo root) for people without ModQuality. User decision 2026-12-26: "ModQuality needs it, but on its own it's also useful." Identical patch, so both installed is harmless. Blank pages past the last row (vanilla page count = skill max level) are fixed by a Harmony postfix on `XUiC_SkillCraftingInfoWindow.SkillChanged` in **CraftedBonuses v1.2.0** (user chose that over making ModQuality a DLL: "not a game breaking issue"); without CraftedBonuses the blank pages remain. User-tested 2026-12-26: works.
- Side finding (2026-12-26): with crafting cost set to zero (creative test world), the forge lights but the tools won't queue, and one came out at quality 65535 (= −1: the zero-cost path skips the ingredient check and passes no tier). **Vanilla bug**, reproduced by the user with the mod removed. Normal crafting is fine.
- Status (v1.1.1): installed on the Windows PC and **user-tested in game 2026-12-25: works.** Its Config files were edited by hand on the Windows PC (no Python there); on 2026-12-25 the generator was re-run on the Linux PC and reproduced them byte for byte. Installed on the Linux PC too.

**Legendary parts at Q6 (ModQuality v1.3.0, 2026-12-26, user's rule).** Every Q6 craft costs 1 legendary part, matching vanilla (107 vanilla recipes, guns/armor/tools, already do: ingredient count 0, `CraftingIngredientCount level="6" base_add 1`). Goal: Q6 needs perks/books, gathering AND high-tier quests. User data point: in their maxed world parts pile up (they burn surplus past 75 on another mod's Advanced Repair Kits), so 1 per Q6 is a light late-game sink. Scope: all recipes except forge ones; the user's rule is that backpack-craftable implies workbench-craftable, and forge items can't be crafted at either. So the anvil, grill and pot are 0, while the bellows and Cigar mod (backpack) get 1. Configurable per mod via the ODS column "Legendary parts at Q6"; the generator refuses a non-zero value on a forge recipe or a recipe vanilla already charges parts for, and writes a marked, deletable section at the end of recipes.xml. User-tested 2026-12-26 on both PCs: works.

## Build status (2026-12-24)

Both mods are built and installed in the game's `Mods` folder. **User-tested in game on V 3.5.0 (b16):** mod quality follows perks; the v1.1.0 bonus probabilities are better. Release zips are in `releases/`; superseded ones are in the repo-root `archive/`.

- **Part 1:** `MakeCraftingRelevantAgain_ModQuality/`.
  - Generated by `tools/gen_modquality.py` from the ODS.
  - Quality steps sit on the hidden `skillGeneralPerks` skill. Recipe effect groups can't check player perks: the game evaluates them with no entity.
  - One `CraftingTier +1` per step k = 1..5, with `compare_type="or"` over `ProgressionLevel >= k` of the mod's perks.
  - Recipes get `CraftingIngredientCount level="2,6" value="a,5a"`.
  - patchsim against the full load order: all ops match; 31 recipes scaled, 100 tier effects.
- **Part 2:** `MakeCraftingRelevantAgain_CraftedBonuses/`, `MCRACraftedBonuses.dll`.
  - Transpilers on `XUiC_RecipeStack.outputStack` and `TileEntityWorkstation.HandleRecipeQueue`. Both were checked against the shipped IL; no other installed DLL patches them.
  - Each roll is logged as `[MCRA] ...`.

---

## Part 2: bonus attributes on crafted weapons and tools

### How 3.4 works today (from the game code)

- Each weapon and tool lists its attributes in `items.xml` `<stats>`, usually 5 (3 on simple guns).
- Loot and traders call `ItemClass.AddGSStats`, which applies two rolls to each attribute:
  - **Small roll:** always, +0–10%.
  - **Bonus roll:** a 30% chance per attribute, independently. The range depends on item quality and game stage, e.g. damage +10–50% at Q1–Q5, and +50–70% on most weapons at Q6 from game stage 20. These are the highlighted "bonus attributes".
- Crafting (`XUiC_RecipeStack.outputStack`, `TileEntityWorkstation.HandleRecipeQueue`) never calls it, so crafted items get no rolls at all.

### Agreed rules

1. **World rule:** every crafted weapon or tool gets the loot rolls, using the crafter's game stage. The bonus-roll chance is **1/3 of the item's own `items.xml` chance** (vanilla 30% → 10% per attribute), so spam-crafting at perk 0 isn't a cheap way to farm stars (user decision 2026-12-24, after an in-game test where 4 of 8 perk-0 bows got stars). The small +0–10% base roll is unchanged.
2. **Perk bonus on top, as independent rolls** (user decision, 2026-12-24): the governing perk adds guaranteed bonus rolls, each on a different random attribute, whether or not the world rule boosted it. If both boost the same attribute, the two are **added**, capped at the best end of the game's range for that game stage. A natural roll is never replaced.
3. **Perks are always better:** each perk level adds more guaranteed bonuses than the level below, and perk rolls are centred above the world rule's average.
4. **Game limits:** every roll stays inside the game's own Q6 range for that game stage, whatever quality is crafted (v1.3.0).
   - Since v1.1.0, crafted rolls (natural and perk) only use the bottom `CraftedCeiling` of that range (default 0.8). The top stays loot-only: loot keeps the best single rolls (the "Diablo" balance, user decision 2026-12-24). This holds per attribute only; over the whole item, mastery beats average loot (see "Balance goals").
5. **Governing perk:** the `perkX` tag already on the recipe (e.g. `perkBoomstick`); this also covers modded weapons such as the Izayo pack. Recipes without one need a fixed choice: pickaxe, shovel and stone axe use Miner 69'r. The nailgun uses the claw hammer's perk (the user's call), which is Miner 69'r in the claw hammer's recipe.

6. **Quality doesn't matter** (v1.3.0, user's rule, 2026-12-27): "The attribute bonuses are a reward for leveling up your perks and have nothing to do with weapon quality." Every craft uses the item's Q6 ranges. Cheap Q1 crafts with great bonuses are intended; Q6 keeps its better base stats. Game stage still picks the range.

### v1.3.0 (2026-12-27)

- **Quality:** up to v1.2.0 the range came from the crafted quality. From game stage 20 the Q6 rows are much richer on most weapons (damage 50–70% vs 10–50%, magazine 50–100% vs 10–50%), so Q1–Q5 crafts got smaller bonuses. A few vanilla Q6 rows are lower than Q1's (e.g. stamina on some melee items); those now apply to every quality too.
- **Below the lowest Q6 stage (16):** the lowest-stage Q6 row is used, for natural and perk rolls alike.
- **Lost perk:** `Recipe.Write` leaves out the tags, so a queue received from a client or loaded from a save had no governing perk when a closed workstation finished it. Seen in the log as `workstation: IZYgunT3ARCabineM4Carbine Q1 ... no perk=0 bonuses=0`, though the recipe has `perkMachineGunner`. `CraftRoller.RecipeTags` now takes them from the loaded recipes. Perk overrides were never affected (they go by name).
- **Outdated numbers:** the simulations in this file assumed +10–50% rows. From game stage 20 both crafted and Q6 loot values are higher (crafted damage tops out at +66%, plus the small roll). Not re-simulated.
- Status: installed on the Windows PC 2026-12-27, and on the Linux PC 2026-12-27 (Linux test: Q1 SKS, perkdeadeye=3, 2 bonuses, MagazineSize +88.5% and DamageFalloffRange +73.5%; the same craft gave 0 bonuses before). **Quality fix user-tested** (Q1 stone axe rolled BlockDamage +74.5%; the old Q1 maximum was about 52%). Confirmed again in co-op on the Windows PC 2026-12-27, all at perk 5: two Q1 guns got 3 and 2 bonuses (up to +72.5%), two Q6 guns got 3 and 2. **Lost perk fix not tested in game yet:** let a closed workstation finish a gun after a save and reload, or one queued by another player; the `[MCRA] workstation:` log line should name the perk. Release zip `releases/MakeCraftingRelevantAgain_CraftedBonuses_v1.3.0.zip` made 2026-12-27 at the user's request, before that test.

- **Open question, zero bonuses on the Linux PC (user, 2026-12-27):** before v1.3.0, a Q1 gun at perk 3 got no bonuses at all, in one session on a solo world with no reload. At perk 3 one bonus is guaranteed. A reload or a joined game doesn't explain it. Possible but unchecked: the workbench's chunk unloaded and was read back while it crafted, which would drop the tags the same way. The v1.3.0 retest did give bonuses, but the cause isn't confirmed. The old `[MCRA]` log line for that craft would tell: `no perk=0` = the lost perk; a perk name with `=0` = the level was misread; `bonuses=1` or more = the roll wasn't applied.

### Settings (v1.1.0)

All tuning values moved to `MakeCraftingRelevantAgain_CraftedBonuses/CraftedBonusesSettings.xml` (user request 2026-12-24: avoid hardcoding). That covers the world chance scale, crafted ceiling, spread, stacking, logging, the per-level table and the perk overrides. Its README has the table of settings.

Simulated with the defaults (5-attribute Q6 item; loot reference: 1.5 stars on average, average star +30%, maximum +50%):

| Perk | Average stars | Average star value | Stars at the crafted maximum (+42%) |
|---|---|---|---|
| 0 | 0.5 | +26% | 1% |
| 1 | 1.4 | +29% | 7% |
| 3 | 1.85 | +33% | 8% |
| 5 | 2.75 | +38% | 15% |

### Perk table (v1.0 history)

"Center" = where perk rolls cluster inside the bonus range, with some spread either way. The world rule's rolls are spread evenly, so they average 50%.

| Perk | Guaranteed bonuses | Center of range | Items with a star (5 attr) | Avg boosted attributes (5 attr)* |
|---|---|---|---|---|
| 0 | none (world rule at 1/3 chance) | 50% (even spread) | 41% | 0.5 |
| 1 | 1 | 60% | 100% | 1.4 |
| 2 | 1, plus 25% chance of a 2nd | 68% | 100% | 1.6 |
| 3 | 1, plus 50% chance of a 2nd | 75% | 100% | 1.85 |
| 4 | 2, plus 25% chance of a 3rd | 83% | 100% | 2.5 |
| 5 | 2, plus 50% chance of a 3rd | 90% | 100% | 2.75 |

\* Simulated as built: independent perk rolls, world chance 1/3 (10% per attribute). A 4-attribute bow at perk 0 gets a star 35% of the time.
  - When a perk roll lands on a naturally boosted attribute, the sum usually reaches the cap: about 0.25 times per item at perk 1, 0.76 at perk 5.
  - Perk spread is ±15% (triangular). The lower-is-better stats (StaminaLoss, TargetArmor) are inverted.
  - If the crafter's game stage is below every row for that quality, or the crafter is unknown, the lowest-stage row is used. That is the trader rule.
  - Kept on purpose (user decision, 2026-12-24): perk bonuses still apply below vanilla's stage cutoff. That is the point of the perks: a reason to level up and craft.

### Multiplayer

- **Who creates the item:** crafting from the backpack, or at a workstation while its menu is open, runs on the crafting player's own game. A closed workstation finishes its queue on the server.
- **What host-only would give:**
  - The host's own crafting works.
  - Everyone's closed-workstation crafting works.
  - Other players' backpack and open-workstation crafting would get no bonuses.
- **Recommendation:** everyone installs the DLL. No models or assets are involved, so it's just one small folder.
- Rolled attributes are already saved and synced by the base game, so nothing else is needed.

### Open questions

- Armor is not covered: no armor item has `<stats>` in 3.4, so it has no bonus attributes to roll.
