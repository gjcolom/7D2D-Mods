# Mod quality crafting: perk table (draft for review)

Edit freely. Change perks, `a` values, or notes. I'll build from whatever this file says.

## Rules (agreed)

- Crafted mod quality is capped by the **governing perk level**: perk 0 = Q1, perk 1 = Q2, … perk 5 = Q6.
- When several perks are listed, the **highest** one governs (they do not add up).
- You can still choose any lower quality in the workbench, like with guns.
- **Cost per ingredient = a·x + b.** `b` is today's (Q1) amount, `x` = quality − 1 (so Q1 costs exactly what it does now), and `a` is added per quality step. Vanilla guns scale their cost the same way.
- Mods without quality levels are not affected. 31 mods are in scope.

## How I picked the defaults

- Perk = the weapon or tool perk that matches what the mod fits on. Perk names are the in-game names.
- `a` ≈ 20% of `b` (minimum 1), so Q6 costs about **2× the Q1 price**. Single items (sewing kit, paper, testosterone) get `a` = 0.

## Table

Cost columns: `b` = current Q1 recipe, `a` = added per quality step, `Q6` = resulting top-quality cost.

| Mod | Fits on | Governing perk(s) (highest wins) | b (Q1 cost) | a (per step) | Q6 cost | Notes |
|---|---|---|---|---|---|---|
| Magazine Extender Mod | Most guns, turrets | Gunslinger, Dead Eye, Machine Gunner, Robotics Inventor | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring | Your example: highest gun perk. |
| Drum Magazine Mod | Guns that take drums | Gunslinger, Machine Gunner | 20 Forged Steel, 10 Scrap Polymers, 4 Oil, 4 Mechanical Parts | 4 Forged Steel, 2 Scrap Polymers, 1 Oil, 1 Mechanical Parts | 40 Forged Steel, 20 Scrap Polymers, 9 Oil, 9 Mechanical Parts |  |
| Shotgun Tube Extender Mod | Pump shotgun | Boomstick | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Cripple 'Em Mod | All ranged weapons | Gunslinger, Boomstick, Dead Eye, Machine Gunner, Archery, Robotics Inventor | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Polymer String Mod | Bows, crossbows | Archery | 50 Scrap Polymers, 5 Glue, 5 Mechanical Parts, 10 Spring | 10 Scrap Polymers, 1 Glue, 1 Mechanical Parts, 2 Spring | 100 Scrap Polymers, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Arrow Rest Mod | Bows, crossbows | Archery | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| The Hunter Mod | All weapons and tools | The Huntsman | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring | Animal damage, so the hunting perk instead of "every weapon perk". |
| Rad Remover Mod | All weapons and tools | Gunslinger, Boomstick, Dead Eye, Machine Gunner, Archery, Brawler, Deep Cuts, Javelin Master, Pummel Pete, Skull Crusher, Electrocutioner, Miner 69'r, Salvage Operations | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring | Any weapon perk. |
| Tempered Blade Mod | Bladed tools, knuckles, spears, knives | Deep Cuts, Javelin Master, Brawler, Miner 69'r, Salvage Operations | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Serrated Blade Mod | Knives, machetes, axes, shovels, knuckles, spears | Deep Cuts, Javelin Master, Brawler, Miner 69'r | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Weighted Head Mod | Blunt weapons and tools, melee turret | Pummel Pete, Skull Crusher, Brawler, Miner 69'r, Robotics Inventor | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Structural Brace Mod | Melee weapons, tools, bows | Brawler, Deep Cuts, Javelin Master, Pummel Pete, Skull Crusher, Electrocutioner, Miner 69'r, Salvage Operations, Archery | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Ergonomic Grip Mod | Melee weapons, tools, bows | Brawler, Deep Cuts, Javelin Master, Pummel Pete, Skull Crusher, Electrocutioner, Miner 69'r, Salvage Operations, Archery | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Fortifying Grip Mod | Melee weapons and tools | Brawler, Deep Cuts, Javelin Master, Pummel Pete, Skull Crusher, Electrocutioner, Miner 69'r, Salvage Operations | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Barbed Wire Mod | Clubs | Pummel Pete | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Metal Spikes Mod | Clubs | Pummel Pete | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Metal Chain Mod | Clubs | Pummel Pete | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Burning Shaft Mod | Long-shaft weapons (sledges, spears) | Skull Crusher, Javelin Master | 5 Forged Steel, 5 Glue, 5 Oil, 50 Gas Can | 1 Forged Steel, 1 Glue, 1 Oil, 10 Gas Can | 10 Forged Steel, 10 Glue, 10 Oil, 100 Gas Can | Check in build which weapons carry the longShaft tag. |
| Fireman's Axe Mod | Axes | Miner 69'r | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Grave Digger Mod | Melee (dirt damage) | Miner 69'r | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring | Harvesting mod, so the mining perk. |
| Bunker Buster Mod | Melee (stone damage) | Miner 69'r | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Iron Breaker Mod | Melee (iron damage) | Miner 69'r, Salvage Operations | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Wood Splitter Mod | Melee (wood damage) | Miner 69'r | 5 Forged Iron, 5 Glue, 5 Mechanical Parts, 10 Spring | 1 Forged Iron, 1 Glue, 1 Mechanical Parts, 2 Spring | 10 Forged Iron, 10 Glue, 10 Mechanical Parts, 20 Spring |  |
| Diamond Blade Tip Mod | Bladed tools, knuckles, spears, knives | Miner 69'r, Deep Cuts, Javelin Master, Brawler, Salvage Operations | 5 Forged Steel, 5 Glue, 5 Mechanical Parts, 3 Raw Diamond | 1 Forged Steel, 1 Glue, 1 Mechanical Parts, 1 Raw Diamond | 10 Forged Steel, 10 Glue, 10 Mechanical Parts, 8 Raw Diamond |  |
| Motor Tool Small Tank Mod | Chainsaw, auger | Miner 69'r | 5 Forged Steel, 2 Scrap Polymers, 2 Duct Tape, 10 Gas Can | 1 Forged Steel, 1 Scrap Polymers, 1 Duct Tape, 2 Gas Can | 10 Forged Steel, 7 Scrap Polymers, 7 Duct Tape, 20 Gas Can |  |
| Motor Tool Large Tank Mod | Chainsaw, auger | Miner 69'r | 5 Forged Steel, 2 Scrap Polymers, 2 Duct Tape, 10 Gas Can | 1 Forged Steel, 1 Scrap Polymers, 1 Duct Tape, 2 Gas Can | 10 Forged Steel, 7 Scrap Polymers, 7 Duct Tape, 20 Gas Can |  |
| Bandolier Mod | Chest armor (reload faster) | Gunslinger, Boomstick, Dead Eye, Machine Gunner, Archery | 100 Cloth Fragment, 2 Scrap Polymers, 15 Leather, 3 Glue, 1 Sewing Kit | 20 Cloth Fragment, 1 Scrap Polymers, 3 Leather, 1 Glue, 0 Sewing Kit | 200 Cloth Fragment, 7 Scrap Polymers, 30 Leather, 8 Glue, 1 Sewing Kit | Judgement call: highest gun perk, since it speeds reloads. |
| Cigar Mod | Head armor (barter, +Strength) | Better Barter | 250 Plant Fibers, 1 Paper, 1 Testosterone Extract | 50 Plant Fibers, 0 Paper, 0 Testosterone Extract | 500 Plant Fibers, 1 Paper, 1 Testosterone Extract | Judgement call. |
| Vehicle Fuel Saver Mod | Vehicles | Grease Monkey | 5 Forged Steel, 10 Scrap Polymers, 4 Bottle of Acid, 4 Mechanical Parts | 1 Forged Steel, 2 Scrap Polymers, 1 Bottle of Acid, 1 Mechanical Parts | 10 Forged Steel, 20 Scrap Polymers, 9 Bottle of Acid, 9 Mechanical Parts |  |
| Vehicle Reserve Fuel Tank Mod | Vehicles | Grease Monkey | 5 Forged Steel, 5 Duct Tape, 10 Scrap Polymers, 4 Mechanical Parts | 1 Forged Steel, 1 Duct Tape, 2 Scrap Polymers, 1 Mechanical Parts | 10 Forged Steel, 10 Duct Tape, 20 Scrap Polymers, 9 Mechanical Parts |  |
| Robotic Drone Stun Mod | Drone | Robotics Inventor | 5 Forged Steel, 10 Scrap Polymers, 4 Electrical Parts, 4 Mechanical Parts | 1 Forged Steel, 2 Scrap Polymers, 1 Electrical Parts, 1 Mechanical Parts | 10 Forged Steel, 20 Scrap Polymers, 9 Electrical Parts, 9 Mechanical Parts | Judgement call; alternative is Advanced Engineering. |

## Not included

- **No quality levels** (unchanged): scopes, sights, silencer, muzzle brake, barrel extender, trigger groups, bipod, foregrip, stock, duckbill, choke, sawed-off barrel, stun baton repulsor, all armor plating/pockets/fittings/muffled connectors/impact bracing/stealth boots/water purifier/helmet light, most vehicle mods, and other drone mods.
- **Have quality but no recipe** (can't be crafted): insulated liners T1–T3, Treasure Hunter, robotic sledge mod.

## Open questions

1. Perk names above are the in-game names. Robotics Inventor is `perkTurrets` in the files.
2. Armor perks (Light/Medium/Heavy) max out at 4, so they couldn't reach Q6 under the 0–5 rule. I avoided them.

