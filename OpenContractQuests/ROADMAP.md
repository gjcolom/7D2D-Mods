# Open Contract Quests: roadmap

The decisions and code findings are in `DESIGN.md`; this file is the order of work.

Each milestone ends with:
- a build,
- an install on the Linux PC,
- **your in-game test**,
- a commit.

The next one starts only after you OK the previous one.

Every tuning value goes in XML: the toggles in `OpenContractQuestsSettings.xml`, stock and prices in `Config/traders.xml` and `Config/items.xml`.

---

## Player-facing text (every milestone)
Each milestone's player-facing text is drafted for the user's approval before it ships, and M5 does a final consistency pass. Rules (user, 2026-12-27): **"just enough info to get the player going."** Players need to know whether they can start a job somewhere, not the rules behind it (quest failures, eligibility details). Say "location", not "POI". Names follow "Claim Contract: Clear".

## M0: Skeleton (small)
- **What I build:**
  - the mod folder `OpenContractQuests/OpenContractQuests/` with `ModInfo.xml`, `Source/` (Harmony, same setup as Crafted Bonuses and BDB), and the settings file and its loader,
  - `releases/` added to `.gitignore`'s allow-list.
- **Debug console command `ocq`:** shows the POI you're standing in (name, tier, wild or claimed, sleeper volume states). Every later milestone uses it for testing.
- **You test:** the mod loads, the log shows `[OCQ] Open Contract Quests vX active`, and `ocq` prints your current POI.
- **Status:** v0.1.0 built and installed on the Linux PC 2026-12-26. **User-tested 2026-12-26: works.**
  - Loads cleanly.
  - The log showed a fully cleared POI (5/5), outside a POI, and a fresh motel cleared step by step (1 → 2 → 4 → 5 of 5).
  - `ocq` output is also written to the game log (`[OCQ] ocq:`), so test results can be read from the log.
  - No release zip for work-in-progress versions.

## M1: Claimed POIs stay clear (core, medium)
- **What I build:**
  - **Claimed-POI list:** on the server, saved as a file in the world's save folder, loaded on world start and saved with the world.
  - **Marking a POI claimed:** a vanilla clear-type mission's phase-4 action (`QuestActionUnlockPOI`) runs, then the server is told.
  - **Making a POI wild:**
    - a mission on a claimed POI fails or is abandoned (`Quest.CloseQuest`),
    - or a vanilla Fetch on it completes.
  - **Respawn suppression:** cleared sleeper volumes inside claimed POIs never respawn (`SleeperVolume` patches). Toggle: `KeepClaimedPOIsClear`.
  - **A small network message** so clients can report claimed and wild changes to the server.
- **You test:** set Loot Respawn Days to 1 to make respawns fast, then:
  1. Finish a vanilla Clear mission. `ocq` says Claimed.
  2. Wait more than a day and walk back in: no sleepers.
  3. Clear a POI without a mission: it respawns as in vanilla.
  4. Fail or abandon a mission on a claimed POI: it goes wild.
  5. Complete a vanilla Fetch on a claimed POI: it goes wild.
  6. Save, quit and reload: claimed POIs are still claimed.
  7. Toggle off: vanilla behavior.
- **Risk:** low. The patch points are clear in the code.
- **Status:** v0.2.0 built and installed on the Linux PC 2026-12-26. **User-tested 2026-12-26 (results read from the log):**
  - Respawn suppression after a jump to day 15: the claimed Motel Seven stayed empty; the wild Fats Foods respawned.
  - A vanilla Clear mission claimed Mercy Point Camp.
  - The claimed list survived save, quit and reload.
  - Abandoning before the rally point left the POI Claimed.
  - Rally point → Contested; cancel → Wild.
  - A Fetch on a wild POI didn't claim it.
  - **Fetch on a claimed POI: passed 2026-12-27.** The Burns Cabin (`cabin_14`): `ocq claim`, then rally point (Contested), then Fetch completed (Wild), with vanilla respawn timers back on the cleared rooms.
  - States: Wild / Claimed / Contested (see DESIGN.md).
  - `ocq` now shows the claim state and, for each volume, "respawn: never (claimed)" or the vanilla timer.
  - Testing subcommands: `ocq list`, `ocq claim`, `ocq wild`.
  - The list is saved to `OpenContractQuests.xml` in the world's save folder.

## M2: Claim contracts (largest, done in 3 parts, each tested)
**M2a: items and trader stock**
- **Status:** user-tested 2026-12-27 (v0.3.0): stock 4+4 at tier 1 with the tier-2 gate, every contract its own entry and stamped, "Issued by" text, not resellable, 1500 Dukes at Rekt (base 500).
- **What I build:**
  - 4 Claim items: stack size 1, not sellable, a vanilla icon tinted per type.
  - Trader stock, added in code at restock (plain XML stock groups can't depend on who is online):
    - 4 of each Claim type at trader tier 1, +1 per tier. Infested and Restore Power from tier 2 (5 each there). Fixed counts, no randomness.
    - The tier is the highest with that trader among players online at restock. Counts are in the settings XML.
  - The selling trader stamped on each contract at restock; the tooltip shows "Issued by: <trader>".
- **You test:** contracts show up as separate entries, about 15 per restock with a mix of types, each stamped, can't be sold. With only tier-1 players online: no Infested or Restore Power.

**M2b: wheel and eligibility**
- **Status:** user-tested 2026-12-27 (v0.4.0): wheel, icons (quest, search) and text approved; results read from the log: trader (tier 0) refused, no location refused, Clear at Garage 1st Construction (tier 1) eligible for Check and Start, claimed refused, wild again eligible. Not tested: bedroll, land claim, another player inside (vanilla's own check), Fetch/Clear at tier 2+. Until M2c adds `tier1_fetch_clear`, `tier1_restore_power` and `tier5_restore_power`, those combinations report "cannot be used at this location" (tested for tier 1 Fetch/Clear).
- **What I build:**
  - **Hold-R wheel** with "Start Claim" and "Check Eligibility".
  - **The server check, using vanilla's:**
    - the POI carries the mission's tags,
    - tier 1–5,
    - wild,
    - quest lock,
    - players inside,
    - bedroll or land claim too close.
  - **Messages:** each failed check gives its own reason, with the denied buzz.
  - Check Eligibility shows the POI, its tier, the mission tier and wild or claimed.
- **You test:** each refusal reason at a real POI: wrong type (Restore Power on a POI without it), bedroll, land claim, tier 0 (a trader). Then a valid POI.

**M2c: the mission itself**
- **Added (user, 2026-12-27): one unfinished job per trader.** See DESIGN.md message priority. **User-tested 2026-12-27: all behaved as expected** (vanilla job blocks contracts until done or cancelled; contract job blocks the next contract and the job board; cancel releases both; after an OCQ mission was completed and turned in, the trader's own jobs were available again). Not yet seen: done-but-not-turned-in no longer blocking contracts, and several finished jobs turned in on one visit.
- **Decided (user, 2026-12-27): keep Tier 1 Fetch/Clear.** It works mechanically (109 of 155 Tier 1 locations have both the clear and fetch tags), so `tier1_fetch_clear` stays. Tier 1 Restore Power stays as built too (not raised separately).
- **Status:** v0.5.0 committed 2026-12-27. User-tested: Fetch/Clear and Clear contracts start, lock, claim and turn in; cooldown message; one job per trader. Still to see: Failed path ("needs a Reclaim contract"), Fetch/Clear refused at a Tier 1 location without a fetch tag (e.g. `diner_01`), claimed outranking cooldown/bedroll, Decline keeping the contract, another trader refusing the turn-in. Text and new-quest rewards in Localization.csv / quests.xml still to be approved in the M5 text pass. Also includes the review decisions: Failed state (wild again after `FailedLocationDays`, default the world's loot respawn days), clear-type rally points on wild or failed locations make them Contested, a failure only counts when nobody else is on vanilla's quest lock.
- **What I build:**
  - Start Claim builds the vanilla quest for that tier with the POI preset and the stamped trader as quest giver.
  - Vanilla's offer window: Accept uses up the contract, Decline keeps it.
  - XML: add `tier1_fetch_clear`, `tier1_restore_power` and `tier5_restore_power`.
- **You test, one of each type:**
  - Rally point, POI reset, objectives.
  - Turn in at the selling trader only, with rewards and trader points at the right tier. Try a Tier 5 POI early to check there's no cap.
  - Restore Power: claim by day, rally only works at night.
  - Infested gives +1 tier.
  - The POI becomes Claimed (ties into M1).
  - Failing a clear-type mission (contract or vanilla) after the rally point makes the POI **Failed**; it turns wild again after the respawn time (setting).
  - Party: the POI fails only when the last member still on the mission fails (vanilla's quest lock list). Only members who finish get a reward. This is an open verification, done when two players can test.
- **Risk:** medium. Building a quest outside the trader's own code may show quirks, such as the map marker, quest text or POI name, that only show up in game.

## M3: Reclaim contracts (small, reuses M2)
- **Status:** v0.6.0 user-tested and committed 2026-12-27: Reclaims stocked at trader tier 2 (1 each); Reclaim refused on a wild location ("isn't claimed"); Infested Reclaim on a claimed location ran Claimed -> Contested -> Claimed; abandoning a Claim after the rally point made the location Failed (wild again in 7 days), a Claim there was refused ("needs a Reclaim contract") and a Reclaim only waited out vanilla's 2-hour cooldown; two finished jobs turned in on one visit. Fixed during the test: a finished job waiting for turn-in blocked new contracts, because vanilla keeps a quest InProgress until the player is back at the trader; the check now looks at the quest's last stage (return to / talk to the trader only), which every vanilla trader quest has. Not seen: Failed turning wild after its days; a Reclaim on a stale Contested location (the user doubts it can happen in normal play, since leaving fails the quest; it is a safety net for crashes or a party member's lock). User-approved (2026-12-27): price 1000 base, names "Reclaim Contract: X", description, "This location isn't claimed. Use a Claim contract.", same quests and rewards as Claims. Added without a separate ask: wheel label "Start Reclaim" and the `challengeQuestMaster` note icon (tinted per type) so Reclaims stand apart from Claims.
- **What I build:**
  - 4 Reclaim items with a high price.
  - Reclaim stock from trader tier 2: 1 of each type, +1 per tier (5 each at tier 6). Numbers in the settings XML; same tier rule as Claims.
  - Eligible on Claimed and Failed POIs, and on Contested ones once no mission is active there. Message priority: wrong mission type first, then "not claimed", bedroll or land claim, then temporary lockouts (DESIGN.md). A Claim is refused on them with "needs a Reclaim contract".
- **You test:**
  - Reclaim a POI with a different mission type than the first time.
  - Finish it: the POI is still claimed.
  - Fail one: the POI goes Failed, a Claim is refused, and after the respawn time it is wild again.

## M4: Claimed loot stays looted
- **Test commands (added 2026-12-27, uncommitted):** `ocq failed`, `ocq contested` (with nobody on it = stuck in progress), `ocq expire` (a failed location's timer runs out now; the next check turns it wild). For the "not seen" M3 cases and later tests.
- **Decided (user, 2026-12-27):**
  - **No vanilla-missions toggle.** Vanilla's sandbox option "POI Quests" (`POIQuestsEnabled`, game options, Tasks) already removes POI jobs from trader lists and keeps Buried Supplies ("No = only buried quests"); it filters in `QuestEntry.CheckRequirement`, which contract quests never go through, so contracts keep working with it off. The README will point to it.
  - **Loot in claimed locations never refills** (`RespawnLootInClaimed`, default false, clearly commented in the settings XML). "The whole point of the claim is that the location is preserved as is. Also, nobody deserves to re-loot if they don't also re-fight."
  - **Chunk Reset protection dropped.** It was first built as M4, then removed after the user's test showed it guarded the wrong event. Full reasoning in DESIGN.md, "Decision: Chunk Reset protection dropped".
- **Status:** rebuilt 2026-12-27 as v0.7.0 and installed. **Passed (user, 2026-12-27):** after a 10-day skip (`settime 32 12 0`) the wild location's loot respawned and the claimed one's didn't; the log held 4 containers in `house_construction_03` and `house_old_mansard_03` ("Kept loot container …"). Claimed locations also stayed cleared of sleepers. A first run had failed to show anything: `setgamepref LootRespawnDays` does nothing (sandbox option) and too few days were skipped.
- **How it works:** a prefix on `TEFeatureStorage.UpdateTick` (server) checks vanilla's refill condition (touched, empty, not player-placed, touched time older than Loot Respawn Days). Only when a refill is due and the container is inside a claimed or contested POI does it skip the tick, so the refill doesn't happen. The container's timer is untouched, so vanilla takes over as soon as the POI stops being claimed or the setting is on. The claimed-POI boxes are a short list rebuilt only when a state changes. Log: `[OCQ] Kept loot container at … in … empty (claimed POI …)`, once per container per session. `ocq` shows `Emptied loot containers: N, M past the respawn time (…)`.
- **You test:**
  1. Note the world's Loot Respawn Days (`gso` lists sandbox options; default 7). `setgamepref LootRespawnDays` does **not** work: it is a sandbox option, and `GamePrefs.GetInt` returns the sandbox value, so the console change is ignored.
  2. Empty a few containers in a claimed location and in a wild one. `ocq` in each shows the emptied count.
  3. Away from both (over 16 m), skip more than that many days (`settime <day> <hour> <minute>`, e.g. 8+ days for the default 7), then go back. `ocq` shows them past the respawn time.
  4. The wild containers are full again; the claimed ones are still empty, and the log has the "Kept loot container" lines.
  5. `ocq wild` in the claimed one: its containers refill on the next tick.

## M5: Co-op and release
- **Decided (user, 2026-12-27):**
  - **AEC check deferred:** AEC won't always be on the same PC as OCQ. **Done after all, 2026-12-27 on the Windows PC:** one conflict (56 AEC missions mark a location Claimed about 3 seconds after the rally point). **Fix postponed by the user;** details in DESIGN.md, "AEC check".
  - **Logging:** decided once the mod is final; a reason to keep it on is that outside players could send us logs.
  - **Text pass:** accepted. Claim descriptions say the location "stays as you leave it, and no zombies or loot come back"; Reclaim descriptions add "The location resets: zombies and loot come back."; wrong-location message is "This location doesn't offer this kind of job." "Infested Clear" kept as the name.
  - **Infested prices:** Claim 750, Reclaim 1500, via an optional `price` on each stock line (others keep 500 / 1000).
  - **Show Locations** (the map marker idea): a toggle on the contract's wheel, "Show Locations" / "Hide Locations"; turning it on again refreshes. Marks the nearest 3 locations within 1 km of the player that pass the full eligibility check (`<FindLocations count="3" range="1000"/>`). None: "No eligible locations within 1 km." Map label per contract, e.g. "Restore Power Claim: {name}", "Infested Reclaim: {name}" (user, after testing; replaced "Open Claim:" / "Reclaim at:"); the on-screen icon shows the live distance (the game's own quest-marker display; map labels can't show a live distance); tinted like the contract. One set at a time, only the player's own. Cleared on accepting a contract quest, when no contract of that kind and type is carried, and on leaving the world. An unfinished job for the trader doesn't block it (markers aren't a job).
- **Built 2026-12-27 as v0.8.0 and installed. First test (user): "everything looks good so far"; log shows searches, shows and hides working. Then labels made per contract type; range tested at 250 m: "none" for Restore Power Claim and Clear Reclaim (0 of 4 in range), 3 and then 2 Infested markers; user happy. Installed range back to 1000. Committed with README and release zip `releases/OpenContractQuests_v0.8.0.zip` (Log on) for the co-op test.**
  - Server: `LocationFinder` (distance first, then `Eligibility.CheckPoi` on the nearest until 3 pass). Log: `[OCQ] Show Locations: {player}, {contract}: N within 1000 m (M locations in range, K checked): name (d m), …`.
  - Client: `LocationMarkers` with nav class `ocq_location` (`Config/nav_objects.xml`); log `markers shown` / `markers cleared ({reason})`.
- **You test (v0.8.0):**
  1. Trader stock: Infested Claim costs about 750 before markup, Infested Reclaim about 1500, others unchanged. The `Settings loaded` line shows the prices and `find locations 3 within 1000 m`.
  2. Hold R on a Restore Power Claim: the wheel has "Show Locations". Pick it: up to 3 green markers on the map ("Open Claim: …"), compass and screen (with distance), or "No eligible locations within 1 km."
  3. Hold R again: "Hide Locations" removes them. Show again from somewhere else: the set refreshes.
  4. Show on a Clear Claim while Restore Power markers are up: replaced by blue ones.
  5. Start a quest from a contract and accept it: markers gone. Drop or sell the last matching contract: markers gone within a second.
  6. A Reclaim contract: markers only on claimed/failed locations, labelled "Reclaim at: …".
  7. Item descriptions and the wrong-location message show the new text.
- Set `<Log>` back to false in the shipped settings (on for development since 2026-12-27, user: always have log verbosity for tests).
- **Test with your brother:**
  - buying, checking and claiming as a client,
  - party sharing of a contract quest (a known open question),
  - turn-in,
  - claimed state on the server,
  - stamps reaching clients' trader stock.
- **Co-op test, 2026-12-27 (v0.8.0, Windows PC hosting, one joining player, about 2 h 40 min): passed, no OCQ errors in the host's log.**
  - 4 Infested Claims, 2 started by the host and 2 by the joining player: all Wild -> Contested -> Claimed, saved on the host. A vanilla Tier 6 Infested mission claimed its location too.
  - Sharing worked both ways, with both players taking part (user). The game's own auto-share option did it (`OptionsQuestsAutoShare`, on for the host; `[PartyQuests]` lines in the log). Sharing by hand wasn't tested separately.
  - Both players got contracts and collected several rewards after finishing several missions (user; turn-ins aren't logged).
  - Show Locations worked for both players. A Clear Claim on a claimed location was refused (AlreadyClaimed), and a Restore Power Claim there too (WrongSite).
  - Bug found: attached `part_` prefabs stay Contested. **Fixed in v0.8.1 (2026-12-28), not tested in game yet;** test at farm_04 (DESIGN.md, "Bug: attached parts stay Contested").
  - **Not covered in co-op:** Clear, Fetch/Clear and Restore Power contracts, any Reclaim, failing or abandoning (including the last-party-member rule), AEC missions.
- **Release:**
  - README, release zip, handoff and DESIGN status updated.
  - Install on the Windows PC (every player needs it). **Done 2026-12-27, v0.8.0 from the release zip.**
  - **AEC** conflict: fix postponed (DESIGN.md, "AEC check"). Once fixed, test one AEC building mission there: fail it before the clear (Failed) and finish one (Claimed).

---

- **v0.8.2 (2026-12-28): `ClaimsOnly` setting** (default off; no Reclaims, a Claim works on any location) and the Claim text line "The location resets at the rally point." Also new stock ratios: Infested doubled and Restore Power halved (rounded down) at tier 6, Claims and Reclaims; `perTier` takes fractions (DESIGN.md, Decisions).
- **Tested 2026-12-28 (v0.8.2, Linux PC): parts fix at farm_04 passed; ClaimsOnly passed (no Reclaim stock; Infested Claim accepted at a claimed location); stock at trader tier 3 as designed (Infested 12, Restore Power 1).**
- **v0.8.3 (2026-12-28):** a part's owner is the largest overlapping location that can host a mission, not a city-block prefab (DESIGN.md). Release zip `releases/OpenContractQuests_v0.8.3.zip`; v0.8.2 zip archived. Not actively tested; watch incidental logs. Installed on the Linux PC, not tested in game yet; test steps in DESIGN.md, "ClaimsOnly setting".
- **v0.8.4 (2026-12-31): "Contracts" tab in the trader window** (user request; contracts only showed under "All"). `Config/ui_display.xml` adds a `trader_category` named `OCQContracts` with `ui_game_symbol_quest`; the items' `Group` is now `Special Items,OCQContracts`. XML only (the DLL was rebuilt for the version number). The game orders tabs by stock order and contracts are stocked last, so the tab sits at the right end, unless a player sells the trader something from a category not in stock. **User-tested on the Windows PC 2026-12-31: works;** log clean, 62 contracts at Trader Joel. Not checked in co-op. Release zip `releases/OpenContractQuests_v0.8.4.zip` (now in `archive/`); v0.8.3 zip archived.

## M6: Claim Survey (built 2026-12-31 as v0.9.0; installed on the Linux PC; user-tested 2026-12-31 on Linux: Show All, per-type toggles, 30 s refresh, quick tap, failed and contested marks, leaving the world all OK; 2027-01-01: dropping the survey clears the marks within a second, and they stay if a second survey is still carried (user: acceptable); still untested: unlimited range, co-op). Release zip `releases/OpenContractQuests_v0.9.0.zip`.
- **Design:** DESIGN.md, "Claim Survey". A reusable trader item (1000) whose hold-R wheel shows Claimed, Contested and Failed locations within 2 km (setting; 0 = unlimited) as icon-only marks with live distance. Wild locations stay unmarked.
- **What I build (design fully decided 2026-12-31; starts when you OK the build):**
  - the item (tinted treasure map icon, stack 1, not sellable) and its trader stock line, in the "Contracts" tab (`Group` `Special Items,OCQContracts`, as the contracts);
  - the wheel: Show all, Hide all, three type toggles;
  - server lookup over the claimed list plus request/answer network messages;
  - client marks: three nav classes, a custom flag sprite, refresh timer, clear rules;
  - the settings line and logging;
  - player-facing text drafted for your approval.
- **You test:** the item is in stock at 1000, under the Contracts tab; Show all marks known Claimed/Contested/Failed locations (use `ocq` and the log to compare); each toggle hides and shows its type; the marks follow you as you move (refresh); dropping or storing the survey clears them within a second; Hide all clears them; range 0 covers the whole map; Show Locations and the survey marks can be up together.
- **Co-op:** a client sees the same states as the host.
- **Text drafted for approval (v0.9.0):**
  - Item: "Claim Survey". Description: "Hold R to mark nearby locations on your map, compass and screen: a flag where a location is claimed, the running-gunman icon where a job is under way, and an X where a job failed. Unmarked locations are wild. The marks stay up while you carry this survey. Tap R to show or hide them."
  - Wheel: "Show All Marks", "Hide All Marks", "Claimed: shown/hidden", "Job Under Way: shown/hidden", "Failed: shown/hidden" (lit when shown).
  - Messages: "Marked {n} locations within 2 km." / "...on the map." (unlimited range), "No claimed, failed or busy locations within 2 km.", "Survey marks hidden."
- **Log lines:** server `[OCQ] Claim Survey: {player}: N within 2000 m: a claimed, b contested, c failed: name State (d m), ...` (an unchanged refresh says "(unchanged)" without the list); client `[OCQ] Claim Survey: requesting marks ({why})`, `... N marks shown (...)`, `... {type} marks on/off`, `... marks cleared ({reason})`; restock line ends `; Claim Survey: 1`.
- **Later adjustments are 0.9.x** (user).

## Order and why
- **M1 comes before contracts:** it's the foundation, it's testable with plain vanilla missions, and it's valuable on its own.
- **M2 is split in three** so a problem in items, stock, eligibility or the quest build is easy to pin down.
- **M4 was first Chunk Reset protection;** dropped after testing as a misreading of the design (see DESIGN.md). It became loot respawn in claimed POIs.
