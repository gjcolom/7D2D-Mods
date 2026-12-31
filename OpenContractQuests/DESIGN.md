# Open Contract Quests: design notes

Own mod, planned 2026-12-26 on V 3.5.0 (b16). **Status: design agreed, nothing built yet.**

The starting write-up is `ORIGINAL_PROPOSAL.md`, written by ChatGPT for the user. Where the two differ, this file wins: the user changed several points while we discussed it.

## Goal
Traders sell **contracts** for a mission type. The player picks the POI and with it the difficulty. Rewards and trader progress follow the mission's tier. POIs cleared through a mission stay clear until someone deliberately reclaims them.

> The trader provides the work. The player chooses the challenge. The game determines the compensation. The world remembers the accomplishment.

## Decisions (user, 2026-12-26)

### Contracts
- **Contract types:** Clear, Fetch/Clear, Infested Clear, Restore Power.
  - Not Fetch: it lets players skip the fighting.
  - Not Buried Supplies: it isn't POI-based. It stays as a normal vanilla mission.
- **Claim and Reclaim are separate items,** 4 + 4 = 8 items.
  - **Claim** works only on a *wild* POI.
  - **Reclaim** works only on a *claimed* POI, a *Failed* one, or a *Contested* one with no active mission (2026-12-27, see `OPEN_QUESTIONS.md`).
  - Purpose: a player can't repeatedly run cheap Claims on the same cleared POI. Reclaims are special and rarer.
- **Bought from traders, as items.**
  - Stock: fixed counts per type that grow with trader tier (user, 2026-12-27; replaces "about 15, a little random"):
    - **Claims:** 4 of each at tier 1 (Clear, Fetch/Clear), 5 of each at tier 2 when Infested and Restore Power join, +1 per tier, so 9 of each at tier 6.
    - **Reclaims:** from tier 2, 1 of each, +1 per tier, so 5 of each at tier 6.
    - **Ratios changed (user, 2026-12-28, v0.8.2):** at tier 6, Infested is twice the other types and Restore Power half, rounded down. Infested is the most popular, and vanilla's top-tier missions are all Infested; few locations offer Restore Power. Claims: Infested 10 at tier 2, +2 per tier (18 at tier 6); Restore Power 1 at tier 2, +0.75 per tier (1/1/2/3/4). Reclaims: Infested 2, +2 per tier (10); Restore Power 1, +0.25 per tier (1/1/1/1/2). `perTier` accepts fractions; each tier's total is rounded down. Clear and Fetch/Clear unchanged.
    - Totals per trader: 8, 24, 32, 40, 48, 56 (table in `OPEN_QUESTIONS.md`).
  - Reclaims cost more. The tier used is the highest tier with that trader among players online at restock.
  - **Infested and Restore Power are stocked only if a player online at restock has trader tier 2** with that trader, as in vanilla (2026-12-27). No check on buying or using one.
  - All numbers are to be tuned.
- **Not stackable (stack size 1).** Each contract appears in the trader's stock as its own entry. Players should buy only what they need, and it discourages co-op players hoarding contracts.
- **Can't be sold back** (`SellableToTrader="false"`), so they can't be bought and resold for profit.
- **Pays out only at the trader who sold it.** That trader's turn-in, rewards and trader-tier points.

### Using a contract
- While holding a contract, **hold R** to open a wheel with **"Start Claim"** and **"Check Eligibility"**.
- The target is the POI the player is **standing in**.
- **Check Eligibility** shows:
  - the POI name and tier,
  - the effective mission tier,
  - Wild or Claimed,
  - and if not eligible, the reason.
- **Start Claim** on an ineligible POI plays vanilla's denied buzz and shows "This contract cannot be used at this site" plus the reason.
- **Start Claim** on an eligible POI opens vanilla's quest offer window (Accept/Decline) with that tier's quest and rewards.
  - Accept uses up the contract; Decline keeps it.
  - From then on it is a normal vanilla quest: rally point, POI reset, objectives, return to the trader.

### Eligibility (a real check, vanilla's where possible)
- **Message priority (user, 2026-12-27):** what can never change at the location comes first; then the claim state, because a bedroll or land-claim message would imply removing those makes a claimed location usable; then lasting reasons before temporary ones, so a player is never told to come back later when the contract still won't work then. One message per check (user: no combined "claimed and wrong type" message needed).
  - **One unfinished job per trader (user, 2026-12-27):** a quest from the contract's trader that is still in progress (vanilla or contract, your own, not shared) blocks starting another of that trader's contracts. Quests with only the turn-in left (their last stage: return to and talk to the trader) don't block, so contracts can be run back to back and turned in together. The trader's own job board keeps the vanilla rule (hidden until every job from him is turned in, contract jobs included).
  - **Claim contract:** not from a trader; your own job for that trader still in progress ("Finish your current job for {trader} first."); not at a location; tier 0, no sleepers or wrong mission type ("cannot be used at this location"); claimed; failed; contested (job in progress if someone is on it, otherwise "needs a Reclaim contract"); bedroll or land claim; then the temporary ones: job in progress, the 2-hour cooldown after a mission ends, another player inside.
  - **Reclaim contract (M3):** not from a trader; your own job for that trader still in progress; not at a location; tier 0, no sleepers or wrong mission type; not claimed; bedroll or land claim; then the temporary ones.
- **Player-facing text stays minimal (user, 2026-12-27):** the player needs to know whether a job can start here, and if not, a short reason (e.g. "Land Claim or Bedroll is too close"). No explanation of the rules behind it. See the text rules in ROADMAP.md.
- The POI must carry **all** of the mission's quest tags (vanilla `Prefab.GetQuestTag` = `Test_AllSet`). So Fetch/Clear and Restore Power only work on POIs that support them. Infested works on almost every POI.
- **Tier-0 POIs** (traders and a few others) are refused: they have no mission tier. Some tier-0 POIs still carry quest tags (seen in M0's test: Fats Foods `fastfood_04` is tier 0 with `clear, fetch`), but vanilla never sends missions to them either, because its search matches the tier exactly.
- **Wild or claimed:** Claim needs wild, Reclaim needs claimed.
- **Vanilla lockouts**, each reported with its reason:
  - a quest lock (another active mission),
  - another player inside who isn't in your party,
  - a bedroll (inside the POI plus the bedroll dead zone): "A bedroll is too close to this site",
  - a land claim whose area overlaps the POI: "A land claim is too close to this site".

### Effective tier and rewards
- The quest built is vanilla's own quest for that tier, so rewards and trader-tier points are vanilla.
- There is no cap from the player's level or trader tier. A low-level player who clears a Tier 5 POI "deserves the win".

| Contract | Quest used | POI tiers |
|---|---|---|
| Clear | `tierT_clear` | 1–5 |
| Fetch/Clear | `tierT_fetch_clear` (**adds `tier1_fetch_clear`**) | 1–5 |
| Infested Clear | `tier(T+1)_clear_infested`, vanilla's own +1 | 1–5 → mission tier 2–6 |
| Restore Power | `tierT_restore_power` (**adds `tier1_` and `tier5_restore_power`**) | 1–5 |

- The added quests are built in XML from the vanilla templates, with rewards taken from the neighbouring tiers. The user agreed (2026-12-26).
- POIs per tag and tier in vanilla 3.5 (T1/T2/T3/T4/T5):
  - clear 147/138/107/66/26
  - fetch 111/137/105/66/26
  - infested 132/131/102/64/25
  - restore_power 10/20/25/45/23
- **Restore Power at night:** the vanilla rally point only activates 22:00–01:00 (`allowed_start_hour`/`allowed_end_hour`). Claiming isn't the rally point, so you can claim in daylight and return at night.

### Wild and claimed POIs
- The mod keeps a **claimed-POI list**:
  - on the server, saved per world in the save folder,
  - keyed by the POI's bounding-box position.
- **Which missions claim a POI:** any mission that requires clearing, completed: contract or vanilla Clear, Fetch/Clear, Infested or Restore Power. Vanilla Fetch doesn't count, because it doesn't make you clear the building.
- **Clearing a POI without a mission does not claim it.** Its sleepers can come back on vanilla's timer.
- **On a claimed POI, cleared sleeper volumes never respawn.** XML toggle (user request).
  - Wandering zombies, hordes, screamers and blood moons are unaffected: they aren't sleeper volumes.
- **Vanilla missions may target claimed POIs** (user: "fine").
- **Any mission on a claimed POI that fails or is abandoned makes it wild again.** That includes Reclaims and vanilla missions, and leaving the POI, which vanilla counts as failure.
  - **Refinement found while building M1:** this only applies once the mission's rally point has **reset** the POI. A third state, **Contested**, covers it:
    - A rally point resetting a claimed POI makes it Contested (server patch on `QuestEventManager.QuestLockPOI`).
    - Clearing it makes it Claimed again.
    - A failed or abandoned mission makes a Contested POI wild.
  - So dropping a mission you never started leaves a claimed POI claimed (nothing was reset), and abandoning after the POI is cleared keeps it claimed. Respawn suppression covers both Claimed and Contested.
  - **A completed vanilla Fetch on a claimed POI also makes it wild** (user, 2026-12-26). Its rally point resets the POI and brings the sleepers back, but Fetch doesn't require clearing them.
  - **Superseded for contracts (2026-12-27):** a failed Claim or Reclaim, after its rally point reset the POI, makes it **Failed**: sleepers respawn as in vanilla, only a Reclaim works, and it turns wild again after the respawn time (setting). Vanilla clear-type missions (Clear, Fetch/Clear, Infested, Restore Power) follow the **same** rule (user: "so we are not stuck tracking completely different things"). Vanilla Fetch keeps the rule above (completing or failing it after its reset makes the POI wild). In a party, the POI fails only when the last member still on the mission fails. Details in `OPEN_QUESTIONS.md`.
- **On a claimed POI, emptied loot containers never refill** (user, 2026-12-27: "The whole point of the claim is that the location is preserved as is. Also, nobody deserves to re-loot if they don't also re-fight"). XML setting `RespawnLootInClaimed`, default false. Loot comes back only through a mission there, whose rally point resets zombies and loot together.
- **No Chunk Reset protection (dropped 2026-12-27).** It was built for M4 and then removed, code and all. See "Decision: Chunk Reset protection dropped" below.

### Vanilla missions
- Kept by default. An XML toggle removes POI-based vanilla missions from the trader's list; Buried Supplies stays.
- With it off there is no Fetch mission at all. User: "I can live with that".

## Game code findings (vanilla 3.5)
- **Using a preset POI:**
  - `ObjectiveRandomPOIGoto.GetPosition` skips its random search when the quest already has `POIPosition` set.
  - The trader path (`EntityTrader.PopulateQuestList`) does `CreateQuest`, then sets `QuestGiverID`, `QuestFaction`, and `QuestGiver`/`TraderPosition`, then calls `SetupTags`/`SetupPosition`. We do the same, but set the POI ourselves.
- **Offering a quest from an item:** `XUiC_QuestOfferWindow` with `OfferTypes.Item` (used by treasure maps) takes the item on Accept.
- **Trader-tier points:** `QuestJournal.AddQuestFactionPoint(faction, DifficultyTier)` when the quest completes, so the tier of the quest we hand out decides it.
- **Turn-in:** `Quest` accepts either `QuestGiverID` or someone within 3 m of the saved `QuestGiver` position.
- **POI check:**
  - `DynamicPrefabDecorator.ValidPrefabForQuest`: quest tags plus has sleeper volumes.
  - `QuestEventManager.CheckForPOILockouts`: quest lock, player inside, bedroll, land claim.
  - `GameUtils.CheckForAnyPlayerHome`: bedroll inside the POI plus `BedrollDeadZoneSize`; land-claim area overlaps the POI.
  - Vanilla messages: `poiLockoutBedroll`, `poiLockoutLandClaim`, `poiLockoutPlayerInside`, `poiLockoutQuestActiveQuesters`, `poiLockoutQuestLock`.
- **Hold-R wheel:** override `ItemAction.HasRadial`/`SetupRadial` (example: `ItemActionReplaceBlock`). `PlayerMoveController` opens it.
- **Respawn:**
  - `SleeperVolume.ClearedUpdate` sets `respawnTime` from `LootRespawnDays`; 0 or less means never.
  - `wasCleared` and `respawnTime` are saved with the chunk.
  - `UpdatePlayerTouched` resets the volume once the timer has passed.
  - A quest's POI reset (`World.ResetPOIS`, then `DespawnAndReset`) clears both, so quest spawning still works.
- **"Cleared" signal:** `Quest.CloseQuest` calls `HandleUnlockPOI` on *every* ending, failures included, so it can't be used. Use `QuestActionUnlockPOI.PerformAction` instead: the phase-4 action, which only runs after every objective is done.
  - Quests run on the owning player's machine, so a client sends the server a message.
- **Failure signal:** `Quest.CloseQuest` with Failed or Cancelled, when the quest's POI is on the claimed list.
- **Trader stock:** `TraderInfo.SpawnItem` clamps the count to the item's max stack, so a non-stackable item listed with `count="3,4"` spawns only **1**.
  - Use groups instead: each group pick (`SpawnLootItemsFromList`, with replacement unless `unique_only`) spawns one item.
  - Plan: one single-item group per Claim type with `count="3,4"`, giving 12–16 Claims total with a steady mix, plus one 4-item Reclaim group with `count="1,2"`.
- **Stacking:** `ItemStack.CanStackWith` compares only the item type, not metadata. That's another reason for stack size 1: different traders' stamps can never merge.
- **Stamping the trader:** restock runs on the server and the stock is in `TraderData.PrimaryInventory`. The stamp goes into the item's metadata while it is in stock, and `ItemActionEntryPurchase` copies the `ItemValue` along with it.
  - Check in testing: metadata reaches clients through `NetPackageTraderData`.
- **Loot respawn** (Loot Respawn Days drives two separate timers):
  - Sleepers: `SleeperVolume.ClearedUpdate` / `UpdatePlayerTouched` (see Respawn above).
  - Containers: `TEFeatureStorage.UpdateTick` (server) refills an emptied, touched, non-player container (`itemGrid.Reset()`) once its touched time is that many days old; within those days a player inside 16 m restarts the timer. We skip only the refill in claimed/contested POIs and leave the timer alone.

## Shape
- Harmony DLL plus XML, so **EAC off, and every player installs it** (custom items, wheel, network messages). Same as Crafted Bonuses.
- Settings in `OpenContractQuestsSettings.xml` in the mod folder:
  - keep claimed POIs clear,
  - vanilla POI missions: no setting of ours; vanilla's sandbox option "POI Quests" turns them off (user, 2026-12-27),
  - respawn loot in claimed POIs,
  - tier mapping.
- Stock counts and prices go in `Config/traders.xml` and `Config/items.xml`, where modders expect them.
- **Multiplayer:** the server decides everything.
  - The client sends "check" or "claim"; the server checks and answers.
  - The client opens the offer window.
  - The server marks a POI cleared or wild when the client reports it.

## Build order
1. **Claimed-POI list plus respawn suppression** (toggle). Completed vanilla clear-type missions mark POIs, so this can be tested with normal missions before contracts exist. Failure makes POIs wild.
2. **Claim contracts:**
   - the 4 items, trader stock and stamp, the wheel, the eligibility check and its messages, building the quest, the offer window,
   - the added quest tiers.
3. **Reclaim contracts:** the 4 items, rare stock, claimed-only.
4. **Claimed loot stays looted** (`RespawnLootInClaimed`, default false). No vanilla-missions toggle: vanilla's "POI Quests" sandbox option does it. (Originally Chunk Reset protection; dropped, see below.)

## Show Locations (M5, user design 2026-12-27)
- A toggle on the contract's wheel marks the nearest eligible locations (default 3 within 1 km, XML) using the game's own nav objects: map icon and label, compass icon, on-screen icon with live distance. Tinted like the contract. One set at a time, per player, cleared on accepting a contract quest or when no matching contract is carried.
- Why: rare types (Restore Power) were hard to find on stream. Markers aren't a job, so the one-job-per-trader rule doesn't block them.

## Claim Survey (M6, user design 2026-12-31; built as v0.9.0, partly user-tested 2026-12-31, see ROADMAP M6)
- **Purpose:** purely informational. Shows the player which nearby locations are Claimed, Contested or Failed, so they can plan where to claim next. Wild locations are not marked: anything unmarked is wild (user).
- **Item:** "Claim Survey".
  - Reusable (not used up), stack size 1.
  - Sold by traders: 1 in stock per trader, price 1000 (user). It can't be sold back, like the contracts.
  - Trader tab: the same "Contracts" tab as the contracts (user, 2026-12-31): `Group` = `Special Items,OCQContracts`, the same value as the contract items (v0.8.4).
  - Not a contract: not stamped, no trader tie, and not blocked by the one-job-per-trader rule (marks aren't a job).
  - Icon: vanilla's treasure map (`treasureQuestMaster`) tinted highlighter yellow `FBF719` (251, 247, 25). The tint sets it apart from a real Buried Supplies map and from the contracts' colours (user chose the map over the white scrap of paper).
- **Wheel (hold R):**
  - **Show all:** turns every type on and shows the marks.
  - **Hide all:** clears the marks.
  - **Claimed / Contested / Failed:** one on/off toggle per type, lit when on (the game's highlighted radial entry, as on the block-replace tool's wheel). A change applies at once to the marks showing.
- **Marks:** the game's nav objects, like Show Locations. Map icon, compass icon, and an on-screen icon with live distance. **No names or labels** (user): the type is shown by icon and colour.
  | State | Icon | Colour |
  |---|---|---|
  | Claimed | flag (custom sprite shipped by OCQ in `UIAtlases/UIAtlas/`; the game's atlas has no flag) | green |
  | Contested | `ui_game_symbol_run_and_gun` (vanilla Run and Gun perk icon; user chose it over `ui_game_symbol_knife`) | amber |
  | Failed | `ui_game_symbol_x` (vanilla) | red |
  - One nav class per state in `Config/nav_objects.xml`, so icons and colours are editable there.
  - The flag sprite is our own drawing (the repo is public). Shown to the user before it ships.
- **Persistence (user, 2026-12-31):** the marks stay up while the player carries a Claim Survey. They clear on Hide all, when no Claim Survey is carried (checked every second, as Show Locations does), and on leaving the world.
  - While up, they refresh every `RefreshSeconds` (default 30) and on every wheel change, so they follow the player and pick up state changes (a Claim finishing, a Failed location turning wild).
  - They are separate from Show Locations: both sets can be up at once and clear independently.
- **Range:** `<ClaimSurvey range="2000" .../>` in `OpenContractQuestsSettings.xml`, default 2 km (user: useful for planning the next claim); `0` = unlimited (the whole world).
  - Cheap at any range: the server looks only through the claimed-location list (`ClaimStore` entries), never every location in the world.
  - With unlimited range a long world can put many icons on the compass and screen; the per-type toggles are the answer, and the setting's comment says so.
- **Network:** `ClaimStore` exists only on the server. As with Show Locations, the client asks (`NetPackage` with the player and the enabled types) and the server answers with each location's box position, size and state. Attached parts are never in the list, so only the location gets a mark.
- **Logging:** each refresh logs the range, the count per state, and each location with state and distance (`[OCQ] Claim Survey: ...`). Marks shown and cleared (with the reason) are logged on the client, like Show Locations.
- **Decided (user, 2026-12-31: "go with your proposals"):**
  - Quick tap of R (released before the wheel shows) switches between Show all and Hide all.
  - The per-type toggles are remembered for the session, per player, and not saved.
  - Colours: Claimed green, Contested amber, Failed red.
  - Refresh every 30 seconds while the marks are up (`RefreshSeconds`, in the settings).
- **Still to approve:** the item's description and wheel text (drafted in v0.9.0, see ROADMAP M6), and the flag sprite (`UIAtlases/UIAtlas/ocq_flag.png`, a white flag drawn in code; the game tints it).
- **Build notes (v0.9.0):** item `ocqClaimSurvey` (Action0 class `OCQ.ClaimSurvey` = `ItemActionClaimSurvey`); `Source/ClaimSurvey.cs` (wheel, `SurveyFinder` server lookup via `ClaimStore.NonWildLocations`, `SurveyMarkers` client marks, `NetPackageOcqSurveyRequest`/`Result`). The server returns every non-wild location in range and the client filters by the toggles, so a toggle redraws without a network round trip. Toggling a type while hidden turns the marks on. Stock is added in `ContractStock.OnRestock` (quest traders only), unstamped. Nav classes `ocq_survey_claimed` / `_contested` / `_failed` in `Config/nav_objects.xml`; the wheel reads their map colours.

## ClaimsOnly setting (user, 2026-12-28; v0.8.2, not tested in game yet)
- For players who don't want the Claim/Reclaim balance. `<ClaimsOnly value="false"/>`, **default off**.
- On: traders stock no Reclaim contracts (whatever the Reclaim stock numbers say; the restock log says "Reclaim: none (ClaimsOnly)"). A Claim works wherever a Claim or a Reclaim would: wild, claimed, failed, or contested with nobody on it. A mission in progress still refuses it; bedroll, land claim and cooldown rules are unchanged. Show Locations follows, since it runs the same check.
- Reclaims players already own keep working (user: rare, since a server owner would set this when the world starts). Claim stock is unchanged.
- Everything else stays: claim states, protection, Failed timer, prices, rewards. Server-side (stock and eligibility run on the server).
- **Claim text, made true in both modes (user chose the wording):** every Claim description gains "The location resets at the rally point." (vanilla resets a location at the rally point even when it is wild). Reclaim descriptions unchanged.
- **Test:** set it true; restock (`ocq restock`) shows no Reclaims; Check Eligibility with a Claim on a claimed location says OK; start it, clear it, it stays Claimed; Show Locations for a Claim lists claimed locations too. Then set it back to false and confirm a Claim on a claimed location is refused again.

## Decision: Chunk Reset protection dropped (2026-12-27)
- **What was built:** M4 v0.7.0 first added `ProtectClaimedFromChunkReset`: a postfix on `RegionFileManager.UpdateChunkProtectionLevels` flagged the chunks of claimed POIs so the game's Chunk Reset (`MaxChunkAge`, "reset unprotected chunks on load") skipped them.
- **Why it was wrong:** it misread the design. The goal is that a claimed location stays as the player left it. In normal play a POI is only fully reset by a mission's rally point or an admin command. What actually undoes a cleared location is **Loot Respawn Days**: it brings back sleepers (already handled since M1) and refills containers (not handled). Chunk Reset Time is a separate, opt-in sandbox option, off by default.
- **What testing showed:** the game protects neighbouring POIs as one chunk group, so a single claim also protected nearby wild houses, and the player's own vehicle and drone protected the same group, so the effect could not be tested cleanly.
- **Decision (user):** remove it completely rather than shelve it ("It was never part of the plan and doesn't need to be preserved"). M4 became loot respawn in claimed POIs. If a server ever needs it, the notes above are enough to rebuild it.

## AEC check (Windows PC, 2026-12-27)
Read from the files and the decompiled game, OCQ v0.8.0 against AEC AIO Boss Extreme Edition 3.1.3. **Code and file reading only: no AEC mission has been run with OCQ in game yet.** OCQ v0.8.0 has been installed next to AEC on the Windows PC since 2026-12-27.

**No conflict:**
- IDs: AEC's quests are all `questAEC...`; no installed mod uses OCQ's item or quest IDs, and AEC doesn't change vanilla's tier quests.
- Traders: AEC only appends items to vanilla trader stock. Its Huntmaster is a trader entity but has no `quest_faction` (so 0), which `ContractStock.OnRestock` skips: he won't sell our contracts.
- One job per trader: AEC missions start from items, not from a vanilla trader, so they shouldn't block contracts.
- Harmony: no other DLL installed on the Windows PC patches a method OCQ patches.

**Conflict: AEC missions claim a location before it is cleared.**
- 78 AEC missions go to a building and carry vanilla's clear tag (from `ClearSleepers`), so OCQ treats them as clear-type.
- Vanilla runs the `UnlockPOI` action after the clear objective. **56 of the 78 put both in phase 3**, with a 3-second delay on the action, so it fires about 3 seconds after the rally point (e.g. `questAECDoomlordHordeShotgun`). `Patch_QuestActionUnlockPOI_PerformAction` takes that as "cleared": Contested -> Claimed straight away.
- Effect: failing or abandoning the mission leaves a location Claimed that nobody cleared (the failure is ignored because it is no longer Contested). It then refuses Claim contracts, needs a Reclaim, and its loot and cleared rooms don't come back.
- 21 have the rally point and the clear in phase 2 and unlock in phase 3: fine in the normal order. Not checked: clearing the location before using the rally point.
- 1 (`questAECKamikazeDefense`) has no `UnlockPOI`: finishing it leaves the location Contested until a Reclaim.

**Fix postponed (user, 2026-12-27); don't start it unasked.** The user's requirement: without AEC, OCQ must behave exactly as it does now. Until then, a location claimed wrongly can be set back with `ocq wild` while standing in it.

**Design to review before building:**
1. Missions whose `UnlockPOI` comes in a later phase than the clear keep today's code path unchanged.
2. For the others (same phase, or no `UnlockPOI`), ignore `UnlockPOI` and report "cleared" when the `ClearSleepers` objective completes.
3. Failure handling stays as it is.

**Check first:** every vanilla and contract mission falls under rule 1; whether the clear objective can complete early, and how it completes for party members; the 21 missions above. Retest one vanilla Clear and one contract after the change.

## Bug: attached parts stay Contested (found 2026-12-27, fixed in v0.8.1, owner rule corrected in v0.8.3, 2026-12-28)
- **Seen in the co-op log:** the rally point at `xcpv_Ntt_Hq_01_ZZTong` set the building and 8 `part_...` prefabs attached to it (billboards, water tank, delivery areas, utility pole) to Contested. Clearing it set only the building to Claimed; the 8 parts are still Contested in `OpenContractQuests.xml`.
- **Cause:** `Patch_QuestEventManager_QuestLockPOI` marks everything `GetPrefabsFromWorldPosInside` returns, but claiming and failing change only the POI at the mission's position.
- **Effect (from the code, not seen in game):** none while the building is Claimed. If it later becomes Failed or Wild, the parts still count as protected, so loot inside their boxes doesn't refill and any sleeper volumes of their own don't respawn. `ocq wild` on the building doesn't clear them.
- **Second problem, same cause (from the code):** standing on a part when using a contract could look up the part instead of the building (vanilla's `GetPrefabAtPosition` prefers the later of two overlapping boxes), giving "This location doesn't offer this kind of job".
- **Fix (user decision 2026-12-28: "concur with recommendations"):**
  - Parts follow their location. A part (prefab tagged `part`) is never stored; its state is the state of the largest non-part location whose box overlaps it (vanilla's `GetPrefabsIntersecting` rule for what a rally point resets with a POI). `ClaimStore.Owner` resolves it, and Get, Set, protection and the loot boxes all go through it, so a claimed location also protects the loot and sleepers of its parts.
  - A contract used while standing on a part counts as its location (also the `ocq` console command, which says so).
  - The rally point marks only the mission's own location (quest tag, box holds the mission's position). Other overlapping locations keep their own state.
  - Part entries left in `OpenContractQuests.xml` from earlier versions are dropped on load, with a log line.
- **Tested 2026-12-28 at farm_04 (Animal Hospital), v0.8.2: passed.** `ocq` in the field named farm_04; a Clear Claim from the field was accepted; only farm_04 went Wild -> Contested -> Claimed; no part entries in the file.
- **Owner rule corrected in v0.8.3 (user OK 2026-12-28):** the same log showed town parts (driveways, bus stops) owned by invisible city-block prefabs (e.g. `gravestowne_city_blk_01`, tier 0, no quest tags), the largest overlapping prefab. Now the largest overlapping prefab **with quest tags** wins, falling back to the largest one. Offline check of all Navezgane parts: downtown_building_05's driveway moves to the building; the other pieces keep their owner; about 26 town pieces touch no mission location and stay with their city block (harmless: never claimed). User doesn't plan to test it actively ("I don't care about driveways and such all too much"); check incidental logs: the `Part ... belongs to ...` lines.
- **Original test plan (vanilla Navezgane has parts):** farm_04 (T2, a field inside it), house_modern_12 (T1, a driveway), downtown_building_05 (T2, a driveway). Start a Clear Claim at farm_04 while standing in the field; the log should show `Part part_farm60_field_03 ... belongs to farm_04`, only farm_04 going Contested and then Claimed, and no part entries in the file.

## Still to check or test
- **See `OPEN_QUESTIONS.md`**: review issues, all decided 2026-12-27 (Failed state, tier-2 gate, party failures, stock per tier).
- Party sharing of a quest that started from a contract: **works in co-op, both directions (2026-12-27).** See ROADMAP.md, M5.
- Stamp metadata reaching clients in multiplayer trader stock.
- Which `trader_info` IDs belong to the 5 vanilla traders. Modded traders get no contracts unless added.
- **AEC** (boss-quest pack, Windows PC only): checked 2026-12-27, one conflict, fix postponed. See "AEC check" above.
- Starting prices: Claim about the value of a Tier 1–2 reward, Reclaim 5–10× that. To be tuned.
