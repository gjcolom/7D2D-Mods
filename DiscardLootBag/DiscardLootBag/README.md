# Discard Loot Bag

Adds a **Discard** button (trash icon, left of the lock button) to **temporary containers**: the ones the game removes once they are emptied.
Click it and everything in the container drops to the ground at your feet, **except locked slots**, exactly as if you dragged each stack out. Pick up anything you still want before the game despawns dropped items (vanilla: 60 seconds).
If the container is then empty, its window closes and the game removes it, as with Take All. (If you kept locked items, the container and its window stay.)

Which containers (read from the game's own data, so modded ones count too):
- **Bags:** zombie loot bags, bags dropped by destroyed crates or vehicles, Twitch supply boxes, airdrop supply crates.
- **World containers** whose loot list has `destroy_on_close`: they vanish or turn into something that holds nothing once emptied. Loot piles (ammo, medical, food...), trash piles, backpacks and bags, luggage, safes, mailboxes, desks and more.
- **Never:** player-built storage, other containers that keep their storage, vehicles, drones, player death backpacks.

- Harmony DLL: **EAC off**. Every player who wants the button needs the mod; co-op uses the game's own sync.
- Settings: `DiscardLootBagSettings.xml` (`LogLevel`: Verbose / Normal / Off).
- Healthy log line: `[DLB] Discard Loot Bag v1.1.0 active`.
