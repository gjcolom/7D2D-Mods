# Original proposal (starting point)

The user had ChatGPT write this before the design discussion on 2026-12-26. It is kept here for reference. **`DESIGN.md` wins where the two differ.** The main changes:
- Contracts are items bought from traders and are not stackable.
- They pay out only at the trader who sold them.
- Only POIs cleared through a mission stay clear. Clearing by exploring does not count.
- Any failed mission on a claimed POI makes it wild again.
- Bedrolls and land claims near a POI make it ineligible.
- Claimed POIs are protected from Chunk Reset.
- Keeping POIs clear and the vanilla missions each have an XML toggle.

---

# 7 Days to Die — Mission and POI Reclamation Overhaul

## 1. Overview

The purpose of this mod is to overhaul the trader mission assignment system to provide greater player agency, encourage organic exploration, and allow players to have a persistent impact on the world.

Rather than traders assigning missions to predetermined POIs from a limited selection of locations, traders issue open contracts. Players can explore the world and select any compatible POI at which to execute their contracted mission.

Additionally, cleared POIs will remain cleared of sleeper zombies until deliberately reactivated through a Reclaim contract.

The mod should leverage existing vanilla systems wherever possible, preserving mission mechanics, difficulty scaling, rewards, and trader progression while removing unnecessary geographic and progression restrictions.

## 2. Design Philosophy

The fundamental principles of the mod are:

- The trader determines the mission type.
- The player determines the mission location and difficulty.
- The difficulty of the mission determines the rewards and progression points.
- Cleared POIs remain cleared until deliberately reclaimed.
- Player capability, rather than artificial progression restrictions, determines which missions are practical.
- Existing vanilla mechanics should be preserved wherever possible.

The mod is intended to increase player freedom without inherently reducing the difficulty of the game.

## 3. Open Contract System

Instead of assigning a specific POI, the trader provides the player with a mission claim object associated with a particular mission type.

The player can carry this object while exploring the world and use it to designate a compatible POI as the mission location.

### Mission Workflow

1. The player accepts a contract from a trader.
2. The player receives the corresponding mission claim object.
3. The player explores the world and identifies a suitable POI.
4. The player uses the claim object to designate the POI.
5. The mod validates the POI's eligibility.
6. The mission is bound to the selected POI.
7. A standard vanilla mission rally point is generated.
8. The player activates and completes the mission using existing vanilla mechanics.
9. The player returns to the issuing trader to receive rewards and progression points.

The claim object is consumed only upon successfully designating an eligible POI.

Invalid claim attempts should provide an explanation without consuming the object.

## 4. Supported Mission Types

| Mission Type | Supported | Rationale |
|---|---|---|
| Clear | Yes | Requires elimination of all required quest zombies. |
| Fetch/Clear | Yes | Requires elimination of all required quest zombies and retrieval of supplies. |
| Infested Clear | Yes | Provides an additional combat challenge using vanilla infestation mechanics. |
| Restore Power | Yes | Requires clearing zombies and restoring power at a compatible POI. |
| Fetch | No | Allows players to potentially bypass the majority of a POI's combat difficulty. |
| Buried Supplies | No | Is not a POI-based mission and therefore does not benefit from the claim system. |

All supported contract types require the player to overcome the combat challenge associated with the selected POI.

Buried Supplies may remain available through the conventional trader mission interface, independently of the new contract system.

### Restore Power

Restore Power contracts must retain their existing vanilla requirements:

- The selected POI must support Restore Power missions.
- All required quest zombies must be eliminated.
- The required generators must be activated.
- Existing nighttime mission restrictions must remain in effect.

Players should be permitted to claim compatible POIs during daylight, allowing them to scout and prepare for the mission before returning at night to activate it.

## 5. Unrestricted POI Difficulty Selection

Contracts are not associated with a predetermined difficulty tier.

Players may claim any compatible POI regardless of their:

- Character level.
- Game stage.
- Equipment quality.
- Current trader progression.
- Highest unlocked vanilla mission tier.

For example, a player who has not yet completed a Tier I mission may attempt a Tier V POI.

The mod should not prevent players from attempting missions beyond their current capabilities. The inherent difficulty of the selected POI provides the natural restriction.

A player who successfully completes a difficult mission using inferior equipment has legitimately earned the associated rewards.

## 6. Rewards and Trader Progression

Mission rewards and trader progression points are determined by the effective mission tier, rather than the player's currently unlocked trader tier.

Existing vanilla reward and progression calculations should be retained wherever possible.

| Selected POI Tier | Mission Type | Effective Mission Tier |
|---|---|---|
| I | Clear | I |
| II | Fetch/Clear | II |
| III | Clear | III |
| III | Infested Clear | IV |
| IV | Infested Clear | V |
| V | Infested Clear | VI |

Infested Clear missions retain their existing vanilla effective tier increase.

There shall be:

- No reward ceilings based on trader progression.
- No progression point ceilings based on trader progression.
- No artificial difficulty restrictions.
- No additional penalties for attempting higher-tier missions.

Players may accelerate their trader progression by successfully completing more difficult missions.

Conversely, experienced players may continue completing lower-tier missions if they prefer shorter, less resource-intensive encounters.

The risk, time, ammunition, medical supplies, and equipment required to complete a mission provide the natural economic balance.

## 7. POI Eligibility and Validation

Before binding a mission to a POI, the mod must validate that the location is eligible.

Validation should consider:

- Compatibility with the selected mission type.
- Existing player land claims.
- Existing player bedrolls.
- Other active missions associated with the POI.
- Whether the POI has previously been cleared.
- Whether the player possesses the appropriate Claim or Reclaim contract.

Existing vanilla POI metadata and quest eligibility checks should be utilized wherever possible.

The claim object should provide contextual feedback regarding the targeted POI, including its difficulty tier, mission compatibility, clearance status, and any conditions preventing the claim.

## 8. Persistent POI Clearance

Under vanilla gameplay, sleeper zombies can eventually respawn in previously cleared POIs.

This mod introduces persistent POI clearance. Once a POI has been completely cleared, its sleeper zombies should not naturally respawn.

This allows players to systematically eliminate zombie populations from buildings, neighborhoods, towns, and cities.

Persistent clearance should apply to both:

- POIs cleared through trader missions.
- POIs completely cleared through ordinary exploration.

The suppression of sleeper respawning must not affect other zombie spawning systems, including:

- Wandering zombies.
- Wandering hordes.
- Screamer hordes.
- Blood Moon hordes.
- Other unrelated dynamic spawning systems.

A cleared POI is not necessarily a permanently safe location. Zombies may still enter it through normal world activity, but its original sleeper population will not spontaneously regenerate.

## 9. Claim and Reclaim Contracts

The contract system distinguishes between two categories of POI missions.

### Claim

A Claim contract allows the player to initiate a mission at a POI that has not previously been completely cleared.

Claim contracts support all four eligible mission types.

### Reclaim

A Reclaim contract allows the player to deliberately reactivate a previously cleared POI.

Reclaim contracts also support all four eligible mission types.

Upon activating a Reclaim mission, the POI undergoes the standard vanilla quest reset, restoring its mission-related contents and zombie population.

Once the mission is successfully completed, the POI returns to its persistent cleared state.

Reclaim missions provide the same rewards and trader progression points as equivalent Claim missions. Previously completing a POI does not reduce its effective difficulty tier or compensation.

Players may also select a different mission type when reclaiming a POI. For example, a factory initially completed through a Clear mission may subsequently be reclaimed through an Infested Clear mission.

## 10. POI Lifecycle

The intended POI lifecycle is:

**Uncleared POI**

- Normal sleeper spawning behavior.
- Eligible for compatible Claim contracts.
- May be cleared through ordinary exploration or mission completion.

**Cleared POI**

- Natural sleeper respawning is disabled.
- Clearance state persists across game sessions.
- Eligible for compatible Reclaim contracts.

**Reactivated POI**

- Initiated through a Reclaim mission.
- Standard vanilla quest reset and mission spawning occur.
- The player must complete the selected mission objectives.

**Cleared POI**

- Successful mission completion returns the POI to its cleared state.
- Natural sleeper respawning is once again suppressed.
- The POI remains eligible for future Reclaim contracts.

This cycle may be repeated indefinitely at the player's discretion.

Mission abandonment, failure, partial clearance, and interrupted mission activation will require explicit state transition rules during implementation.

## 11. Technical Implementation Strategy

The mod should minimize modifications to existing vanilla systems and focus on three primary areas:

### 11.1 Deferred POI Assignment

Intercept the trader mission assignment process so that the mission location and effective difficulty tier are determined when the player successfully claims a POI.

Two potential implementation approaches should be investigated:

- Create the vanilla quest when accepting the contract and defer its POI assignment.
- Store the contract independently and instantiate the corresponding vanilla quest when the player claims a POI.

The preferred approach should be determined after examining the game's assemblies.

### 11.2 Persistent POI State

Maintain persistent clearance information for individual POI instances.

POIs must be identified by their world instance or location, rather than solely by their prefab name, since multiple instances of the same prefab may exist within a world.

The clearance state must survive:

- Saving and loading.
- Game restarts.
- Chunk unloading and reloading.
- Multiplayer server restarts.

For multiplayer environments, clearance state and mission claim validation should be server-authoritative.

### 11.3 Sleeper Respawn Management

Suppress natural sleeper respawning in cleared POIs while preserving the ability of vanilla quest activation to reset and repopulate them.

Existing mods establish precedent for independently controlling natural sleeper respawning and quest-triggered spawning.

Relevant projects for technical investigation include:

- No Sleeper Respawns  
  https://www.nexusmods.com/7daystodie/mods/430

- StayClear  
  https://github.com/ryuyan-ninja/7dtdmod-StayClear

- NoZombieSleeperRespawn  
  https://www.nexusmods.com/7daystodie/mods/11576

These projects should be examined to identify relevant game systems and potential Harmony patch locations. Compatibility with the target game version must be verified before adopting any implementation approach.

## 12. Potential Future Enhancements

The following features may be considered after the core functionality has been implemented and tested:

- World map indicators for cleared and uncleared POIs.
- Contextual POI information while holding a claim object.
- Regional clearance statistics.
- Town and city completion tracking.
- Optional restrictions or cooldowns for Reclaim contracts.
- Configurable availability of conventional vanilla missions.

These features are not required for the initial implementation.

## 13. Expected Gameplay Impact

The mod transforms trader missions from predetermined errands into player-directed contracts.

Players can establish a permanent base within a town, systematically clear the surrounding buildings, and gradually attempt more difficult POIs as their capabilities improve.

They are no longer required to travel increasingly long distances simply because the trader's mission selection system repeatedly assigns undesirable locations.

Persistent POI clearance also provides a tangible sense of accomplishment. Players can observe the lasting consequences of their actions while retaining the ability to deliberately regenerate content through Reclaim contracts.

The world becomes something the player can progressively reclaim rather than merely survive within.

## 14. Core Design Summary

- Player-directed POI selection.
- Unrestricted mission difficulty.
- Difficulty-appropriate rewards and progression points.
- Combat-based mission objectives.
- Persistent POI clearance.
- Deliberate POI reactivation through Reclaim contracts.
- Maximum preservation of vanilla mission mechanics.
- Minimal artificial restrictions on player freedom.

**The trader provides the work. The player chooses the challenge. The game determines the compensation. The world remembers the accomplishment.**
