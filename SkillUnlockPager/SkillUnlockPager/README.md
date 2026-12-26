# Skill Unlock Pager

The crafting skill pages (the magazine skills: Food, Workstations, Handguns, …) list unlock rows 5 at a time. The game has page buttons for that list, but hides them for mouse and keyboard. Any row past the fifth can't be reached.

Mods that add rows hit this. With Auto Farm And Water installed, vanilla Workstations Tier 3–5 (cement mixer, chemistry station, crucible) are off the page. Make Crafting Relevant Again adds the anvil and bellows rows there too.

## What it does
- Shows the page buttons just under the unlock list.
- Pages by 5 rows. Vanilla's setting would page by 4 and repeat the last row.

Known quirk: the game sets the number of pages from the skill's max level, not from the number of rows. So you can page into blank pages after the last row. Fixing that needs code; this mod is XML only. Make Crafting Relevant Again - Crafted Bonuses (v1.2.0+, Harmony DLL) includes the fix.

## Install
Make Crafting Relevant Again - Mod Quality includes an identical copy of this patch. If you use that mod you don't need this one, and having both is harmless.

XML only (UI), EAC safe. The UI is loaded by each player's game, so **every player installs it**. The server doesn't need it.

`Config/XUi_InGame/windows.xml` changes three attributes of `windowSkillCraftingInfo`.
