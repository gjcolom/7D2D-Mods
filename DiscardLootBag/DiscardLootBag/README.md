# Discard Loot Bag

Adds a **Discard** button (trash icon, left of the lock button) to **zombie loot bags**.
Click it and everything in the bag drops to the ground at your feet, **except locked slots**, exactly as if you dragged each stack out. Pick up anything you still want before the game despawns dropped items (vanilla: 60 seconds).
If the bag is then empty, its window closes and the game removes the bag, as with Take All. (If you kept locked items, the bag and its window stay.)

Zombie loot bags only: the button never shows on storage crates, world containers, vehicles, drones,
death backpacks, or the bags left by destroyed crates and vehicles.

- Harmony DLL: **EAC off**. Every player who wants the button needs the mod; co-op uses the game's own bag sync.
- Settings: `DiscardLootBagSettings.xml` (`LogLevel`: Verbose / Normal / Off).
- Healthy log line: `[DLB] Discard Loot Bag v1.0.0 active`.
