# Open Contract Quests

**Work in progress (v0.8.0).** Traders sell mission contracts. You pick the location, its tier sets the rewards, and a location you clear through a mission stays as you left it.

## How it plays
- **Contracts:** quest traders stock Claim and Reclaim contracts (Clear, Fetch/Clear, Infested Clear, Restore Power) every time they restock. They have their own **Contracts** tab (exclamation mark) in the trader window. Each contract is stamped with the trader who sold it, and only that trader pays the reward.
- **Using one:** hold the contract and hold **R** to open its wheel:
  - **Check Eligibility:** can this contract be used at the location you're standing in?
  - **Start Claim / Start Reclaim:** starts the normal vanilla quest for that location's tier, right there.
  - **Show Locations / Hide Locations:** marks the nearest locations where this contract works (default 3 within 1 km) on the map, compass and screen. Turn it off and on again to refresh.
- **Claimed locations:** finishing a clear-type mission (contract or vanilla Clear, Fetch/Clear, Infested, Restore Power) claims the location. Its cleared rooms never respawn and its emptied containers never refill.
- **Reclaim contracts** are for locations that are already claimed, or whose mission failed. The location resets (zombies and loot come back); clear it to keep it claimed.
- **One unfinished job per trader**, like vanilla. A job with only the turn-in left doesn't count, so you can run several contracts and turn them in together.
- **Claim Survey:** a reusable item in the same Contracts tab (1000). Hold **R** for its wheel: **Show All Marks**, **Hide All Marks**, and a toggle each for Claimed, Job Under Way and Failed. Marks are icons with the distance, no names: a green flag (claimed), an amber running gunman (a job's rally point reset it and the job is still going), a red X (failed). Unmarked locations are wild. A quick tap of R shows or hides them all. The marks stay up while you carry the survey, update every 30 s, and cover 2 km by default.
- **Failing** a clear-type mission after its rally point makes the location "failed": it respawns as in vanilla, only a Reclaim works there, and it turns wild again after the loot respawn days.

To turn off vanilla's trader POI missions and play with contracts only, use the game's own sandbox option **"POI Quests"**. Contracts keep working with it off.

## Install
Copy the `OpenContractQuests` folder into `Mods/`. **EAC must be off** (Harmony DLL).

**Multiplayer: every player and the server install it** (custom items, the contract wheel and network messages).

## Settings
`OpenContractQuestsSettings.xml` in the mod folder; edit it and restart the game. In multiplayer the server's copy counts. Every value is explained in the file:
- `KeepClaimedPOIsClear`: cleared rooms in claimed locations never respawn (default true).
- `RespawnLootInClaimed`: emptied containers in claimed locations refill like vanilla (default false).
- `ClaimsOnly`: no Reclaim contracts; a Claim works on any location, claimed or not (default false). Best set when the world starts.
- `ClaimContractStock` / `ReclaimContractStock`: how many contracts of each type traders stock, from which trader tier, and an optional per-type `price` (Infested: 750 / 1500).
- `ClaimContractPrice` / `ReclaimContractPrice`: the general prices (500 / 1000).
- `FindLocations`: how many locations Show Locations marks, and within how many meters (3, 1000).
- `ClaimSurvey`: the survey's range in meters (2000; 0 = the whole world), refresh interval (30 s) and how many each trader stocks (1). Its price is in `Config/items.xml`, its icons and colours in `Config/nav_objects.xml`.
- `FailedLocationDays`: days a failed location stays failed (0 = the world's loot respawn days).
- `Log`: extra log lines. **On in this test version**; if something goes wrong, the `[OCQ]` lines in the game log help us find it.

The log shows `[OCQ] Settings loaded: ...` and `[OCQ] Open Contract Quests v0.8.4 active` at startup.

## Console (testing)
`ocq` shows the location you stand in: name, tier, claim state, emptied containers and sleeper rooms. `help ocq` lists the test commands (`ocq claim`, `ocq wild`, `ocq list`, `ocq stock`, ...).

## Build
The source is in `Source/`: `dotnet build -c Release` there (add `-p:GameDir="/path/to/7 Days To Die"` if the game is installed elsewhere). The DLL lands in the mod folder.
