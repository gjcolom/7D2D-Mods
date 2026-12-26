# Open Contract Quests: things to sort out

Review notes, 2026-12-26, written after M1 and before M2. Vanilla behavior was checked in the decompiled V 3.5.0 (b16) code; nothing here was tested in game.

**Ground rule (user):** if an exploit already exists in vanilla, we don't fix it. Only close holes this mod opens.

| # | Issue | Needed by | Status |
|---|---|---|---|
| 1 | Failed Claims can be repeated for loot | M2c | Solution proposed by the user, details below |
| 2 | Early legendary parts from Infested contracts | M2c | User to decide |
| 3 | A party member's failure counts as the mission's failure | M2c | Small fix |
| 4 | An abandoned Contested POI fits neither contract | M3 | Small fix |
| 5 | Party sharing is tested last | M2c | Suggest moving it up |
| 6 | Work could run dry late in the game | M3–M4 | Watch in testing |

## 1. Failed Claims can be repeated for loot

**Problem.** A failed Claim leaves the POI wild, so another cheap Claim works on it. A player could claim a Tier 5 POI, activate the rally point (which refills it), take the loot, abandon, and repeat.

**Is it a vanilla exploit?** Partly:
- **Quitting mid-mission: yes, leave it alone.** On login, vanilla puts the owner's unfinished mission back at the rally point (`login_rally_reset`, set on all our mission types). Activating it again resets the POI again, for free, as often as you like.
- **Abandoning and taking the same POI again: no, this mod opens it.** In vanilla, activating the rally point marks the POI as used for that trader and tier, and the trader avoids it until the list resets. Contracts skip that, because the player picks the POI.

**Solution (user).** Once a contract fails, only a Reclaim can be used on that POI.

**Details to settle when building it:**
- This needs a new saved state, for example **Failed**: sleepers respawn as in vanilla, Claim is refused, Reclaim is allowed.
- It should only apply after the rally point has reset the POI, like the Contested rule. Dropping a contract you never started costs only the contract.
- `QuestLockPOI` currently records only Claimed POIs. It would also have to record a wild POI when a contract starts there.
- A failed **Reclaim** should lead to Failed too. Today it makes the POI wild, which would reopen it to cheap Claims.
- Suggested: failed **vanilla** missions keep today's rules. The player didn't choose that POI.
- Finishing any clear-type mission there makes it Claimed, so a vanilla mission is also a way out.
- Quitting and logging back in doesn't fail the owner's mission, so it doesn't trigger this.

**Trade-off.** Honest failures are locked too, such as leaving the area by accident. With 1–2 random Reclaims per restock, a matching one may take a while. If that feels harsh, raise the Reclaim stock before weakening the rule.

## 2. Early legendary parts from Infested contracts

**Problem.** The crafting mod relies on legendary parts being scarce. Tier 6 missions always offer 1 legendary part as a reward choice; Tier 5 missions don't guarantee one. In vanilla you must first work up to Tier 6. An Infested contract on a Tier 5 POI counts as Tier 6, with no trader progress needed.

At 3–4 Infested Claims per restock, that is up to 3–4 guaranteed parts per trader per restock for anyone who can win those fights.

**This may be fine.** It is a hard fight, the part replaces another reward, and it fits both "deserves the win" and "one super weapon by mid-game".

**If it turns out too generous,** the lightest fix is fewer Infested Claims per restock. That needs no code and no cap on the player.

**To test:** count the parts a focused player earns per week.

## 3. A party member's failure counts as the mission's failure

**Problem.** Each party member has their own copy of a shared mission, and M1 reports a failure from any copy. If one member leaves the area or relogs, their copy fails and the Contested POI turns wild while the others are still fighting. Today the owner finishing sets it back to Claimed, so little harm is done. With the rule from #1, it could wrongly mark the POI Failed.

**Fix.** In `Patch_Quest_CloseQuest`, ignore failures of shared copies (`SharedOwnerID != -1`). Only the owner's result counts.

## 4. An abandoned Contested POI fits neither contract

**Problem.** Claim needs wild and Reclaim needs claimed, so Contested fits neither. A normal relog is fine, because the mission resumes. But if the owner never comes back, or their save is lost, the POI stays Contested.

**Fix.** Let a Reclaim work on a Contested POI once no mission is active there. Vanilla's quest lock already tells us that.

## 5. Party sharing is tested last

Whether a contract mission can be shared is still an open question, and it is scheduled for M5. If it fails, the way the quest is built may have to change. **Suggestion:** do one quick two-player share test as part of M2c, and keep the full co-op pass in M5.

## 6. Work could run dry late in the game

As an area is cleared, Claims lose their targets and the 1–2 Reclaims per restock become the main source of work. Vanilla missions fill that gap, but not when they are turned off. **Suggestion:** when testing that toggle, check whether Reclaim stock should be higher with vanilla missions off.

## Nice to have

**Map markers for claimed POIs.** The original proposal lists them as a later idea. "The world remembers" is stronger when a cleared town is visible on the map.
