# Discard Loot Bag — design

Own mod (the user's idea, 2026-12-28). **Status: v1.0.0 released 2026-12-28 (zombie bags only, tested in single player). v1.1.0 (all temporary containers) built and installed on the Linux PC 2026-12-28, not yet tested in game.** Mod folder: `DiscardLootBag/DiscardLootBag/`.

## Problem
Late game, zombie loot bags pile up full of resources you no longer need. A bag only goes away once it is empty (or after about an hour of play nearby), so clearing it means dragging every stack out onto the ground.

## v1.1.0: every temporary container (user, 2026-12-28)
User: "any container that when emptied either disappears or changes to another state where it can no longer be used for storage. this also includes safes". Decisions: not on player death backpacks; include dropped bags; include airdrop supply crates and Twitch boxes; crate-window button left of the lock button.

Grounded in the game data (V 3.5.0 b16):
- **Entity containers (bag window).** Every `EntityContainerAbs` is removed once touched and empty (`OnUpdateEntity` → `removeBackpack("empty")`). That is `EntityLootContainer` (zombie bags, `DroppedLootContainer`, `DroppedVehicleContainer`, Twitch boxes) and `EntityBackpack` (death backpack, **excluded**). Zombie bags' loot lists actually have `destroy_on_close="false"`; this rule is what removes them. Airdrops (`EntitySupplyCrate`, list `airDrop`) have `destroy_on_close="true"`: removed on every close, leftovers dropped as a bag. Rule: `EntityLootContainer`, or the entity's loot list has `destroy_on_close` Empty/True; never `EntityBackpack`. Vehicles and drones have neither.
- **World containers (crate window, `windowLooting`, `XUiC_LootWindow`).** A container whose loot list has `destroy_on_close` is damaged to destruction when closed empty (`GameManager.CheckDestroyTileEntity`). 564 real block types (not counting `...RandomLootHelper` placeholders): 108 vanish (piles, bags, luggage...), 400 become a block that holds nothing (desks, footlockers, open safes, mailboxes...), 56 become one more container stage with the same rule (locked safe → insecure safe → open safe; full dishwasher → empty; closed mailbox → open). Every chain ends in no storage. Rule: the loot list has `destroy_on_close` Empty/True. Player storage lists are `false`.
  - Note for block data: `Extends` with `param1="Class,CompositeFeatures,..."` excludes those properties, so e.g. `cntFileCabinetShortOpen` is not a container.
- **Crate window button:** left of the lock button in the action row (area `anchor_left` -202, vanilla buttons at 60/100/140/180), disabled while a search filter is active, like the vanilla buttons. Discard mirrors vanilla Sort there: grid change events mark the container modified (synced to the server), then `te.Parent.NotifyListeners()`. Auto-close via the crate window's own `closeInventoryLater`.
- To check in game: on 8-wide containers (infested chests, buried treasure) the open category filter row (from x 102, up to 10 × 34 px) may reach under the button (x ≈ 419–449).

## Current behaviour (user, 2026-12-28, after the first test)
- **One click drops every unlocked stack to the ground** at the player's feet, exactly like dragging each one out (`GameManager.ItemDropServer`, the same call as `XUiM_PlayerInventory.DropItem`, with the game's default dropped-item lifetime; vanilla 60 s). No prompt: the player can pick up anything until it despawns (user: "the player still has 60 seconds to change their mind"). Locked stacks stay. If the bag is then empty, the window closes by itself next frame (vanilla Take All's `closeInventoryLater`, user 2026-12-28) and the game removes the bag; with locked stacks left, the window stays open.
- Lifetime: whatever the game uses for dropped items, no setting (user: "Don't make this more complicated than it needs to be").
- Tooltip **"Discard items to ground"**; icon stays the trash can; name stays `DiscardLootBag`.
- This replaces the delete-with-prompt version described below (kept for the record).

## Decisions (user, 2026-12-28, first version)
- **A "Discard" button** in the zombie loot bag window. **It only deletes what is left in the bag** (user, 2026-12-28: "limiting it to just discarding the contents"). The mod never removes the bag itself: the game's own rule deletes an emptied bag. Nothing is dropped on the ground.
  - The bag stays open (now empty) after Discard; it disappears when the player closes it, exactly as after emptying it by hand. The game can't remove a bag while it is open (locked by the player).
  - Replaces the first idea, "Dump Contents" (drop everything on the ground, like dragging out). Discard was chosen because it is simpler, leaves no items lying around, and lets the game remove the emptied bag.
  - Use: take what you want, then Discard the rest.
- **Zombie loot bags only.** Never storage crates, world containers, vehicles, drones, player death backpacks, or the bags left when a container or vehicle is destroyed (those hold player items).
- **No confirmation** (user, 2026-12-28, after the first in-game test: the prompt was "quite obtrusive", and Y also opened the game's quest window, which closed the bag). One click discards; there is no undo. Originally: a prompt confirmed with Y or a button (kept below for the record).
- **Name:** `DiscardLootBag`. Stand-alone mod.

## Grounded in the game code (V 3.5.0 b16)
- **Window:** zombie bags don't open in the crate window (`windowLooting`). Entities open `XUiC_BagStorageWindowGroup` (`Entity.OnLockResponseLocal` → `XUiC_BagStorageWindowGroup.Open(xui, entity, bag, lootContainer, ...)`). That window is also used by vehicles (`EntityVehicle`), drones (`EntityDrone`) and every other container entity, so the button must check the entity.
- **Which entities are zombie bags:** `EntityLootContainer` is also the class of `DroppedLootContainer` (a destroyed crate's contents, a player's drops) and `DroppedVehicleContainer` (a destroyed vehicle's storage). So the class alone isn't enough. Zombie bags are the entity classes named in a zombie's `LootDropEntityClass` (vanilla: EntityLootContainerRegular, Strong, Boss, Lab, Nurse, Soldier, Thug, Utility, Plague; the value can be a weighted list such as `EntityLootContainerRegular,1,EntityLootContainerPlague,1`). Plan: build that set at load from all entity classes, so modded zombies' bags count too. Player death backpacks are `EntityBackpack`, a different class.
- **Removal (vanilla, not ours):** `EntityContainerAbs.OnUnlockedServer` kills the bag when it is empty once the player closes it, and `OnUpdateEntity` removes a touched empty bag (only while nobody has it open). So Discard only empties the bag; the game removes it when the window closes.
- **Co-op:** a client's changes to a bag go to the server through `Entity.OnBagModified` (`NetPackageBag`), the same path as taking items. Expected to work without new network code; must be tested.
- **Confirmation box:** vanilla `XUiC_MessageBoxWindowGroup.ShowConfirmCancel` gives a Confirm/Cancel box. Its keys are the game's GUI Submit (Enter; gamepad confirm) and Cancel (Esc). **Y is not a game key binding:** it would be read directly while the prompt is open, next to the vanilla keys (so not rebindable). To check when building: that the box opens over the bag window without closing it.
- **Button:** a DLL is needed (vanilla has no "discard" action for the button to call), so **EAC off**. The button itself goes in the bag window's XUi via XML.

## Button and prompt (user, 2026-12-28; prompt dropped after testing)
- **Position: left of the lock button** (user, 2026-12-28, when building). The lock slot turned out to be in use: every `Bag` is created with slot locks (`Bag` constructor, `_hasLocks: true`), so the lock button shows on zombie bags too. The header button area is 40 px wider (`anchor_left` -210), the bag name 40 px narrower (`anchor_right` -220); Discard at pos 20, the vanilla four at 60/100/140/180.
- **Locked slots are kept** (user, 2026-12-28: "discard everything not locked. Someone for some dumb reason might want to do that."). A bag with locked items left stays in the world. Like vanilla Sort, the slot locks toggled in lock mode are stored first.
- Original plan, superseded: **the lock slot** (leftmost in the header buttons, `pos="20, -22"`), "if the lock slot truly isn't ever used". The lock only shows when the container has slot locks (`hasslotlocks` = `Bag.LockedSlots != null`); zombie bags appear to have none (vehicles and drones do). **Verify when building** that no zombie bag ever has slot locks. If one can, ask the user; the fallback discussed is just left of the lock slot (button area 40 px wider, name label 40 px narrower).
  - Layout facts: every vanilla zombie bag is 6 x 3 (`zPack*` loot lists), so the window is 466 px wide; the header buttons are Lock 20, Sort 60, Take Similar 100, Take All 140 (`windows.xml`, `windowBagStorage`). The lock slot is also the spot farthest from Take All.
- **Icon:** vanilla `ui_game_symbol_trash` (vanilla uses it for the creative menu's Clear Inventory button). Tooltip: "Discard Contents".
- **Prompt:** message **"Confirm discard?"**; confirm button **"Yes (Y)"**.
  - Also agreed: title "Discard Contents"; cancel button vanilla "Cancel" (Esc); Enter also confirms (vanilla's box does that by default).

## Settings and logging (user, 2026-12-28)
- `DiscardLootBagSettings.xml` in the mod folder.
- **Log everything for now.** Every step gets a line: a bag window opened (entity class, zombie bag or not, button shown or not), the prompt opened, Yes or Cancel and whether by Y, Enter or click, the items discarded (name and count), and the server receiving the emptied bag. The game's own removal of the bag isn't logged by the game; the server line shows it emptied.
- **A setting to reduce verbosity, to set when finalizing** (user). Agreed: `<LogLevel value="Verbose"/>` with `Verbose` (every step, the default for now), `Normal` (one line per discard) and `Off`.

## Built (v1.0.0, 2026-12-28)
- `Source/DiscardLootBag.cs`: zombie-bag class set from every `LootDropEntityClass` (logged once, Verbose); button hooked in `XUiC_BagContainer.Init`; visibility via the `dlb_discard_visible` binding; prompt via `XUiC_MessageBoxWindowGroup.ShowCustom`.
- **Prompt removed after the first test (same day).** The tested version opened a non-modal `XUiC_MessageBoxWindowGroup.ShowCustom` box (a modal one would make the game close the bag window: `GUIWindowManager.openInternal` → `CloseAllOpenModalWindows`) and read Y with `Input.GetKeyDown`. Test result: the prompt showed over the bag, but Y is also the game's quest-window key, which closed the bag and so cancelled the prompt. The user found the prompt obtrusive and chose no confirmation.
- Discard clears the unlocked slots with change events suppressed, then fires one per unlocked slot (`NotifyUnlockedSlotsChanged`, like vanilla Sort); on a client the game sends the bag to the server.
- Server log (Verbose): `Server: client update for <bag> #id, N stack(s) left`, for zombie bags only.

## Test plan (v1.1.0)
1. A loot pile (ammo, medical...): Discard → items on the ground, window closes, pile gone.
2. A desk or mailbox: Discard → window closes, block becomes its empty/open version, which has no storage.
3. A safe: after the first Discard the insecure safe still has the button; the last stage holds nothing.
4. A dropped bag (destroy a crate with items) and an airdrop: button shown and works.
5. No button: player storage crate, a player-placed fridge (its list `refrigerator_retroNOPOP` has no destroy_on_close), a vehicle, a drone, your death backpack. POI fridges DO get it: they become an open fridge with no storage.
6. Locked slot in a crate-window container: only unlocked stacks drop, the window stays.
7. An 8-wide container with the category filter open: button not covered.

Test (2026-12-28, v1.1.0, single player): passed for the crate window. Discard + auto-close on trash pile, medical and ammo piles, janitor cart, toolbox, weapons bag, insecure wall safe, mailbox, retro fridge, clothes pile; button shown on stove and laundry basket. No button on a Shotgun Messiah crate, a hardened chest, car wrecks (`cars`), a player writable crate, a toilet. No DLB errors. Not covered this session: bag-window cases (dropped bag, airdrop), locked slot in the crate window, the first safe stage, an 8-wide container with the filter open, co-op.

## Test plan (v1.0.0)
1. Zombie bag: click Discard → stacks land on the ground at your feet, the window closes and the bag disappears; the items can be picked up, then despawn after about 60 s; log lines.
2. With a locked slot: only the unlocked stacks drop; the bag stays.
3. Button absent on: a storage crate, a world container, a vehicle, a drone, a death backpack, a destroyed crate's dropped bag.
4. Co-op: a client discards a bag; the items appear on the ground and the bag disappears for both players.

Test 3 (2026-12-28, with auto-close): passed. Emptied bag's window closed itself; with a locked stack the window stayed, after unlocking it closed; no button on a supply crate (sc_General) or a DroppedLootContainer. Still untested: co-op, drone, death backpack, world container.

Test 2 (2026-12-28, drop version, before auto-close): passed. Drops listed per stack; locked stack kept and bag stayed; emptied bags removed; no button on a motorcycle.

Test 1 (2026-12-28, prompt version): button shown on an EntityLootContainerBoss bag, prompt opened; Y closed the bag via the quest window (see above).
