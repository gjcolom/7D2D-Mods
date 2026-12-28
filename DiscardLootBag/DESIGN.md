# Discard Loot Bag — design

Own mod (the user's idea, 2026-12-28). **Status: design complete (2026-12-28), no code yet.** Don't start building without the user's go-ahead.

## Problem
Late game, zombie loot bags pile up full of resources you no longer need. A bag only goes away once it is empty (or after about an hour of play nearby), so clearing it means dragging every stack out onto the ground.

## Decisions (user, 2026-12-28)
- **A "Discard" button** in the zombie loot bag window. **It only deletes what is left in the bag** (user, 2026-12-28: "limiting it to just discarding the contents"). The mod never removes the bag itself: the game's own rule deletes an emptied bag. Nothing is dropped on the ground.
  - The bag stays open (now empty) after Discard; it disappears when the player closes it, exactly as after emptying it by hand. The game can't remove a bag while it is open (locked by the player).
  - Replaces the first idea, "Dump Contents" (drop everything on the ground, like dragging out). Discard was chosen because it is simpler, leaves no items lying around, and lets the game remove the emptied bag.
  - Use: take what you want, then Discard the rest.
- **Zombie loot bags only.** Never storage crates, world containers, vehicles, drones, player death backpacks, or the bags left when a container or vehicle is destroyed (those hold player items).
- **Confirmation:** a prompt before discarding, confirmed with the **Y** key or a button (details below).
- **Name:** `DiscardLootBag`. Stand-alone mod.

## Grounded in the game code (V 3.5.0 b16)
- **Window:** zombie bags don't open in the crate window (`windowLooting`). Entities open `XUiC_BagStorageWindowGroup` (`Entity.OnLockResponseLocal` → `XUiC_BagStorageWindowGroup.Open(xui, entity, bag, lootContainer, ...)`). That window is also used by vehicles (`EntityVehicle`), drones (`EntityDrone`) and every other container entity, so the button must check the entity.
- **Which entities are zombie bags:** `EntityLootContainer` is also the class of `DroppedLootContainer` (a destroyed crate's contents, a player's drops) and `DroppedVehicleContainer` (a destroyed vehicle's storage). So the class alone isn't enough. Zombie bags are the entity classes named in a zombie's `LootDropEntityClass` (vanilla: EntityLootContainerRegular, Strong, Boss, Lab, Nurse, Soldier, Thug, Utility, Plague; the value can be a weighted list such as `EntityLootContainerRegular,1,EntityLootContainerPlague,1`). Plan: build that set at load from all entity classes, so modded zombies' bags count too. Player death backpacks are `EntityBackpack`, a different class.
- **Removal (vanilla, not ours):** `EntityContainerAbs.OnUnlockedServer` kills the bag when it is empty once the player closes it, and `OnUpdateEntity` removes a touched empty bag (only while nobody has it open). So Discard only empties the bag; the game removes it when the window closes.
- **Co-op:** a client's changes to a bag go to the server through `Entity.OnBagModified` (`NetPackageBag`), the same path as taking items. Expected to work without new network code; must be tested.
- **Confirmation box:** vanilla `XUiC_MessageBoxWindowGroup.ShowConfirmCancel` gives a Confirm/Cancel box. Its keys are the game's GUI Submit (Enter; gamepad confirm) and Cancel (Esc). **Y is not a game key binding:** it would be read directly while the prompt is open, next to the vanilla keys (so not rebindable). To check when building: that the box opens over the bag window without closing it.
- **Button:** a DLL is needed (vanilla has no "discard" action for the button to call), so **EAC off**. The button itself goes in the bag window's XUi via XML.

## Button and prompt (user, 2026-12-28)
- **Position: the lock slot** (leftmost in the header buttons, `pos="20, -22"`), "if the lock slot truly isn't ever used". The lock only shows when the container has slot locks (`hasslotlocks` = `Bag.LockedSlots != null`); zombie bags appear to have none (vehicles and drones do). **Verify when building** that no zombie bag ever has slot locks. If one can, ask the user; the fallback discussed is just left of the lock slot (button area 40 px wider, name label 40 px narrower).
  - Layout facts: every vanilla zombie bag is 6 x 3 (`zPack*` loot lists), so the window is 466 px wide; the header buttons are Lock 20, Sort 60, Take Similar 100, Take All 140 (`windows.xml`, `windowBagStorage`). The lock slot is also the spot farthest from Take All.
- **Icon:** vanilla `ui_game_symbol_trash` (vanilla uses it for the creative menu's Clear Inventory button). Tooltip: "Discard Contents".
- **Prompt:** message **"Confirm discard?"**; confirm button **"Yes (Y)"**.
  - Also agreed: title "Discard Contents"; cancel button vanilla "Cancel" (Esc); Enter also confirms (vanilla's box does that by default).

## Settings and logging (user, 2026-12-28)
- `DiscardLootBagSettings.xml` in the mod folder.
- **Log everything for now.** Every step gets a line: a bag window opened (entity class, zombie bag or not, button shown or not), the prompt opened, Yes or Cancel and whether by Y, Enter or click, the items discarded (name and count), and the server receiving the emptied bag. The game's own removal of the bag isn't logged by the game; the server line shows it emptied.
- **A setting to reduce verbosity, to set when finalizing** (user). Agreed: `<LogLevel value="Verbose"/>` with `Verbose` (every step, the default for now), `Normal` (one line per discard) and `Off`.

## Test plan (when built)
1. Zombie bag: Discard, confirm with Y → contents gone, bag open and empty; close it → the bag disappears; log line.
2. Same with the button; Cancel and Esc leave the bag untouched.
3. Button absent on: a storage crate, a world container, a vehicle, a drone, a death backpack, a destroyed crate's dropped bag.
4. Co-op: a client discards a bag; it disappears for both players.
