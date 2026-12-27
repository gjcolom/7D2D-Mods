# Make Crafting Relevant Again – Crafted Bonuses (part 2)

Harmony DLL. **Needs EAC off.** Install on every player and on the server: backpack crafting runs on each player's own game.

## What it does
Crafted weapons and tools (anything with `<stats>` in items.xml) get bonus attributes:
1. **World rule:** the loot rolls at the crafter's game stage. The chance is a fraction of the item's own items.xml chance.
2. **Perk bonus:** the recipe's governing perk (`perkX` tag, or an override) adds guaranteed independent rolls on random attributes.
   - If a perk roll lands on an attribute the world rule already boosted, the two are added.
3. **Crafted ceiling:** crafted rolls use only part of the game's range, so the very best rolls stay loot-only.

**Bonuses do not depend on the crafted quality (v1.3.0).** Every craft rolls from the item's Q6 ranges, so a Q1 and a Q6 made by the same crafter get equally good bonuses. The perk level sets how many and how high; the crafter's game stage still picks the range (below stage 20 most are +10–50%, from 20 most are +50–70%).

Scrapping and repairing are not affected.

## Settings: `CraftedBonusesSettings.xml`
**Every tuning value lives in this file.** Edit it, then restart the game. The log line `[MCRA] Settings loaded: ...` shows what was read. A missing or broken file logs an error and falls back to the built-in defaults, which are the same values as the shipped file.

| Setting | Default | Meaning |
|---|---|---|
| `WorldChanceScale` | 0.3333 | Natural chance = this × the item's chance (vanilla 30% → 10%) |
| `CraftedCeiling` | 0.8 | Crafted rolls stop at this fraction of the game's range (damage +50..+66% instead of +70% from game stage 20) |
| `Spread` | 0.15 | Randomness of perk rolls around their center |
| `StackOnNaturalBoost` | true | true: perk + natural on the same attribute are added. false: perk rolls only go to unboosted attributes |
| `Log` | true | One log line per crafted weapon or tool |
| `PerkLevels` | see file | Per perk level: `guaranteed` rolls, `extra_chance` of one more, and `center` (fraction of the crafted range) |
| `PerkOverrides` | pickaxes, shovels, stone axe, nailgun → Miner 69'r | Governing perk(s) per recipe, replacing the recipe's tags |

**Multiplayer:** each machine reads its own file. Backpack crafting uses the crafter's file; closed workstations use the server's. Give everyone the same file.

## Skill page count fix (v1.2.0)
ModQuality (and the standalone SkillUnlockPager) show the crafting-skill page buttons. Vanilla sets the number of pages from the skill's max level, so the buttons ran into blank pages (Food: 20). This mod recounts from the skill's real rows (Food: 1, Workstations with Auto Farm: 4). Without this mod the page buttons still work; you just get the blank pages.

## Lost perk fix (v1.3.0)
The game doesn't save or send a recipe's tags with a workstation queue. A closed workstation finishing a queue that came from another player or from a save therefore found no governing perk (`no perk=0` in the log) and gave no perk bonuses. The tags are now looked up from the loaded recipes.

## Log
Each crafted stat item writes one line to the game log, for example:
`[MCRA] craft: gunPistolT1Pistol Q4 crafter=Name gs=37 perkGunslinger=3 bonuses=2 +EntityDamage &MagazineSize -> ...`
- Boosted attributes are marked `*`. `+X` = the perk boosted a fresh attribute; `&X` = the perk roll was added to a natural boost.
- `craft` = backpack or open workstation. `workstation` = a closed workstation finishing on the server.

## Hooks
- `XUiC_RecipeStack.outputStack`: right after the new `ItemValue` is created (not reached for repairs).
- `TileEntityWorkstation.HandleRecipeQueue`: right after the quality `ItemValue` is created.
- `XUiC_SkillCraftingInfoWindow.SkillChanged` (postfix): page count from the skill's rows.

If a game update changes either method, the log shows `[MCRA] ... injection point not found`. Crafting still works, just without bonuses.

## Build
From `Source/`, run `dotnet build -c Release`. The DLL lands in this folder. Delete `Source/obj` and `Source/bin` afterwards.
