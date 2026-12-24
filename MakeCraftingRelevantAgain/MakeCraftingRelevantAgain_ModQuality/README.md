# Make Crafting Relevant Again – Mod Quality (part 1)

XML only, works with EAC on. Only the host/server strictly needs it (the game sends these configs to clients), but installing it everywhere is fine.

## What it does
- Crafted item mods with quality levels are no longer stuck at Q1.
- Max craftable quality = 1 + your level in the mod's governing perk (perk 0 = Q1 … perk 5 = Q6).
- If a mod has several governing perks, the highest one counts. They don't add up.
- Higher quality costs more: cost = Q1 cost + a × (quality − 1). `a` per ingredient is in the table.
- Mods without quality levels are untouched.

## Files
- `Config/progression.xml` adds the quality steps to the hidden `skillGeneralPerks` skill. Every player has it. Each step uses `ProgressionLevel` requirements with `compare_type="or"`.
- `Config/recipes.xml` adds `CraftingIngredientCount` scaling to the 31 mod recipes. It uses the same pattern vanilla uses for weapon recipes.

Both files are **generated**. Don't hand-edit them. To change perks or costs:
1. Edit `../MOD_PERK_TABLE_Modified.ods`.
2. Export it to CSV.
3. Run `python3 ../tools/gen_modquality.py <csv> "<game>/Data/Config" .`

The generator refuses to run if a vanilla recipe no longer matches the table (e.g. after a game update).
