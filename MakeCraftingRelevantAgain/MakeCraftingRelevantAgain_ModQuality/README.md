# Make Crafting Relevant Again – Mod Quality (part 1)

**Design goal:** reward build investment and resource gathering instead of RNG. Top quality takes the full perk or magazine series, more materials and a legendary part, not luck with loot. Costs and odds are configurable.

**Every play style stays viable.** The mod adds a crafting path and takes nothing away:
- **Quest runners** get parts easily, and crafting fills the gaps their reward rolls leave.
- **Scavengers and builders, even with quests off**, still reach Q6: legendary parts drop from armor-parts loot (rare, more common later in the game). Perks, books and materials do most of the work, and the parts reward exploring.
- **Mixed play** feeds everything into the same progression.

XML only, works with EAC on. For the gameplay, only the host/server strictly needs it (the game sends these configs to clients). **Every player should install it anyway:** the skill-page buttons are a UI change, which each player's game loads locally.

## What it does
- Crafted item mods with quality levels are no longer stuck at Q1.
- Max craftable quality = 1 + your level in the mod's governing perk (perk 0 = Q1 … perk 5 = Q6).
- If a mod has several governing perks, the highest one counts. They don't add up.
- Higher quality costs more: cost = Q1 cost + a × (quality − 1). `a` per ingredient is in the table.
- **Q6 also costs 1 legendary part** (v1.3.0), the same rule vanilla uses for Q6 guns, armor and tools: the part shows up only when you pick Q6. Applies to every workbench/backpack recipe here, including the Advanced Bellows. The forge-crafted anvil, grill and pot are excluded (the forge only takes smelted materials). To turn it off, set the ODS column to 0 and regenerate, or delete the marked "Legendary parts" section at the end of `Config/recipes.xml`.
- Mods without quality levels are untouched.
- **Workstation tools** (v1.2.0): the cooking grill, cooking pot, bellows and anvil follow **magazines**, not perks (like vanilla guns). Q1 at the level where the recipe unlocks, Q6 at the skill's max, evenly spaced:

  | Tool | Magazines | Q1 | Q2 | Q3 | Q4 | Q5 | Q6 |
  |---|---|---|---|---|---|---|---|
  | Bellows | Workstations (Forged Ahead) | 8 | 21 | 35 | 48 | 62 | 75 |
  | Anvil | Workstations (Forged Ahead) | 20 | 31 | 42 | 53 | 64 | 75 |
  | Grill, pot | Food | 1 | 21 | 41 | 60 | 80 | 100 |

  - Anvil and bellows unlock where vanilla unlocks them. Grill and pot, craftable by anyone in vanilla, now unlock at Food level 1 (one cooking magazine).
  - Vanilla locked these recipes to Q1 and added an old +25% cost. Both are gone; Q1 costs exactly what vanilla charged before, and higher quality costs more (same formula as the mods).
  - Advanced Engineering still speeds up crafting them, but no longer decides their quality.
  - The magazine skill pages get rows for them, like vanilla gun rows (current quality, next step): **Advanced Bellows** after Workstations Tier 1, **Anvil** after Tier 2, **Cooking Grill & Pot** at the end of Food. Workstations then has more rows than the 5 the page shows, so this mod also shows the skill page's hidden **page buttons** (bundled Skill Unlock Pager, 5 rows per page). Quirk: alone, the buttons can step into blank pages after the last row; the sibling mod **Crafted Bonuses** (v1.2.0+) fixes the page count (it needs code).

## Files
- `Config/XUi_InGame/windows.xml` shows the skill page's page buttons. Hand-written, not generated; identical to the standalone SkillUnlockPager mod, so having both installed is harmless.
- `Config/Localization.csv` names the shared "Cooking Grill & Pot" row.
- `Config/progression.xml` adds the mods' quality steps to the hidden `skillGeneralPerks` skill (every player has it; each step uses `ProgressionLevel` requirements with `compare_type="or"`), and the workstation tools' steps to the Workstations and Food crafting skills.
- `Config/recipes.xml` adds `CraftingIngredientCount` scaling to the 31 mod recipes and the 4 workstation tools, removes vanilla's fixed tier, old cost modifier and Advanced Engineering tier tag from the grill, pot and anvil, and makes the grill and pot learnable. It uses the same pattern vanilla uses for weapon recipes.

Both files are **generated**. Don't hand-edit them. To change perks or costs:
1. Edit `../MOD_PERK_TABLE_Modified.ods`.
2. Export it to CSV.
3. Run `python3 ../tools/gen_modquality.py <csv> "<game>/Data/Config" .`

The generator refuses to run if a vanilla recipe no longer matches the table (e.g. after a game update).
