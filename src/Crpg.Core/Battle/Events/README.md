# src/Crpg.Core/Battle/Events

**Purpose:** Battle events — immutable, ordered records of what happened, used to drive presentation (PROJECT_SPEC §3.3, §7).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Magic`
**Used by:** `Crpg.Core.Battle`, `game/Presentation/Events`, `game/UI`
**Rules:** Records only; each carries enough data to animate without querying state.

## Files

| File | What |
|---|---|
| `AbilityUsed.cs` | `User` used `Ability` on `Target`; `VisualId` drives presentation and `Source` tells whether the weapon in hand was… |
| `AreaEffectChanged.cs` | `Effect` filled `Added` or cleared from `Removed` (round end, Wind, end of combat), row by row (Rulebook §4.9). |
| `AttackDeflected.cs` | Deflect (Rulebook §10): `Reactor` raised `Target`'s Defense by `DefenseBonus` against `Attacker`'s projectile; the… |
| `AttackMiraged.cs` | Mirage (Rulebook §15): `Reactor` (the target) lowered `Attacker`'s attack one tier; the `AttackRolled` that follows… |
| `AttackRolled.cs` | An attack roll (Rulebook §2.2): natural d20, total with the ability's attack attribute, the current Defense it was… |
| `BattleEnded.cs` | Only `Winner` has living units left; no further commands are accepted. |
| `BattleStarted.cs` | Initiative was rolled; `TurnOrder` is the resulting order. |
| `BleedingChanged.cs` | A Downed hero's Bleeding dropped to `Bleeding` (Rulebook §3.3): at its turn start, or because it took damage… |
| `CheatUsed.cs` | A debug cheat (`CheatCommand`) was used on `Unit`: `Detail` says what it did. |
| `CombatEnded.cs` | Every enemy in the combat is defeated while others remain on the map (Rulebook §18); the clean-up events (pools to… |
| `CombatJoined.cs` | Enemies outside the combat joined it (Rulebook §18: they saw a party member or were hurt), after their initiative… |
| `CombatStarted.cs` | `Spotter` saw `Seen` (Rulebook §18); `Combatants` fight, in placement order. |
| `ConditionApplied.cs` | `Unit` gained (or refreshed) a condition lasting `Turns` turns of `Clock` (the caster, or the bearer itself —… |
| `ConditionRemoved.cs` | `Unit`'s condition ran out (at the end of its own turn). |
| `DamageAbsorbed.cs` | Braced (Rulebook §7): of `Incoming` damage, `Unit` prevents `Prevented`; the reduced `DamageDealt` and the kinetic… |
| `DamageDealt.cs` | `Target` took `Amount` damage and now has `HpAfter` HP (floor 0). |
| `DiceRolled.cs` | Dice were rolled — emitted for every roll, just before the event it decides (`AttackRolled`, `DamageDealt`,… |
| `DropCollected.cs` | `Unit` collected `Drop` into its bag after the fight (Rulebook §8.6, §18); it now holds `Total` of that item. |
| `ExperienceGained.cs` | Defeating the enemy `Defeated` gave every hero `Amount` XP (Rulebook §3.4). |
| `ExplorationStarted.cs` | The party explores (PROJECT_SPEC §4.7): at the start of an exploration encounter and after each won combat. |
| `FieldRest.cs` | A combat was won (Rulebook §18): Field Rest (`UnitHealed` per surviving hero) and Attunement (`ResourceChanged` with… |
| `GoldGiven.cs` | `From` handed `Amount` gold to `To` (Rulebook §8.1); they hold `FromGold` and `ToGold` now. |
| `GroundChanged.cs` | Why a ground state changed (Rulebook §4.9). |
| `HpSpent.cs` | `Unit` paid `Amount` HP to cast with HP (Rulebook §9.3) and now has `HpAfter`. |
| `IBattleEvent.cs` | Immutable record of something that happened; carries enough data to animate without querying state. |
| `InitiativeRolling.cs` | Initiative is about to be rolled by `Rollers`, in this order (Rulebook §5): at a battle's start, a combat's start,… |
| `ItemBought.cs` | `Buyer` bought `Quantity` `Item` (one offer, a bundle for ammunition) from `Vendor` for `Price` gold (Rulebook… |
| `ItemConsumed.cs` | One `ItemId` in `Slot` was spent (a shot arrow, a thrown javelin); `Remaining` are left there (0 = the slot is now… |
| `ItemEquipped.cs` | `Unit` now has the item `ItemId` in `Slot`. |
| `ItemGiven.cs` | `From` handed `Stack` to `To` (Rulebook §8.1); the recipient holds `Total` of that item now. |
| `ItemUnequipped.cs` | The item `ItemId` left `Slot` for `Unit`'s bag (unequipped, or displaced by another item). |
| `ItemUsed.cs` | `Unit` used one consumable `ItemId` from its bag; `Remaining` are left (0 = gone). |
| `ItemsDropped.cs` | The defeated `Unit` dropped everything it carried on `Cell` (Rulebook §8.6): its equipment, then its bag. |
| `LevelReached.cs` | The hero `Unit` reached `Level` (Rulebook §3.4); one event per level gained. |
| `LightningJumped.cs` | Arc Discharge (Rulebook §14) jumped from `From` to `To`, a Charged or Wet enemy; the cast's d20 is judged against it next. |
| `MovePointsGained.cs` | Surge (Rulebook §10): `Unit` gains `Points` movement points this turn. |
| `MovementAnchored.cs` | Anchor (Rulebook §11): `Reactor` held `Target` in place against `Source`'s shove, pull or slide; the movement (and… |
| `OrbitLockChanged.cs` | Orbit Lock (Rulebook §11): `First` and `Second` were linked (`Locked`) or their link ended — they met, the… |
| `ObjectCreated.cs` | An object appeared (a stone wall or pillar, Rulebook §4.8): `Unit` covers `Cells` (its position first) with `Hp`. |
| `ObjectMelted.cs` | An object that doesn't last after combat goes away when the combat ends (Rulebook §18); `UnitDefeated` follows and… |
| `OpportunityAttackMade.cs` | `Attacker` spends its reaction on an opportunity attack with `Ability` against `Target`, who is leaving its reach… |
| `OrbStruck.cs` | `Caster`'s Ball Lightning on `Orb` strikes `Target` at a round's end (Rulebook §5.4, §14); its `AttackRolled` and… |
| `PartyArrived.cs` | The party came in from another map of the campaign (Rulebook §18); `Units` — its living heroes, in order — stand on… |
| `ReactionLost.cs` | Resonant Pulse (Rulebook §15): `Unit` loses its available reaction until its next turn. |
| `ReactionUsed.cs` | `Reactor` spends its reaction on `Ability` (a reaction spell; opportunity attacks use `OpportunityAttackMade`); its… |
| `ResourceChanged.cs` | `Unit`'s `Pool` went from `Before` to `After` (Rulebook §3.2, §9.2, §5.3). |
| `RollCheck.cs` | The number a roll had to reach (a Defense) and its outcome tier. |
| `RollPurpose.cs` | What a `DiceRolled` was for (the presentation labels and may hide rolls by purpose). |
| `RoundStarted.cs` | A new round began (first round is 1). |
| `ShotRicocheted.cs` | Ricochet (Rulebook §10): the shot that hit `From` bounced to `To`, another enemy; the shot's d20 is judged against it next. |
| `SneakChanged.cs` | A hero entered (`Sneaking` true) or left stealth by choice (Rulebook §18). |
| `TokensRestored.cs` | Haste (Rulebook §10): `Unit` regained `Tokens` spent action tokens (for Strides and weapon attacks only) and now has… |
| `TurnDelayed.cs` | Dilation (Rulebook §11): `Unit`'s place in the initiative moved to the end; `TurnOrder` is the new order. |
| `TurnEnded.cs` | `Unit`'s turn ended. |
| `TurnStarted.cs` | `Unit`'s turn began with fresh resources. |
| `UnitDefeated.cs` | `Unit` reached 0 HP: out of the turn order, its cell is free (Rulebook §3.3). |
| `UnitDowned.cs` | The hero `Unit` reached 0 HP and is Downed with `Bleeding` (Rulebook §3.3): it keeps its cell, items and turns, but… |
| `UnitGotUp.cs` | The Downed or Unconscious hero `Unit` stands again on `Cell` with `Hp` (Rulebook §3.3): healed in the fight (a… |
| `UnitHealed.cs` | `Unit` regained `Amount` HP (after the cap at max HP), now `HpAfter`. |
| `UnitMoved.cs` | `Unit` walked `Path` (start cell first) for `CostSpent` points. |
| `UnitPushed.cs` | Forced move (Rulebook §10): `Unit` slid along `Path` (start cell first; may be just the start when it couldn't move). |
| `UnitStabilized.cs` | `Helper` stabilized the Downed hero `Unit` (Rulebook §3.3): its Bleeding stops dropping at its turn start. |
| `UnitTeleported.cs` | `Unit` teleported from `From` to `To` (the god-mode teleport, PROJECT_SPEC §4.12). |
| `UnitTurned.cs` | A patrolling enemy turned to look `Facing` (Rulebook §18); its vision cone turns with it. |
| `UnitUnconscious.cs` | The Downed hero `Unit` ran out of Bleeding and is Unconscious (Rulebook §3.3): out of the turn order, still lying on… |
| `UnitsWalked.cs` | Units walked outside combat on one world tick (PROJECT_SPEC §4.7, Rulebook §18): the party's step and the patrols'… |
