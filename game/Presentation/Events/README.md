# game/Presentation/Events

**Purpose:** Plays battle events in order, awaiting each presenter (PROJECT_SPEC §7).
**Depends on:** `Crpg.Core.Battle.Events`, `game/Presentation/Units`, `game/Presentation/Board`, `game/Presentation/Feedback`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Presenters may take time; they never change game state. One presenter per event type.

## Files

| File | What |
|---|---|
| `AbilityUsedPresenter.cs` | Plays the user's ability animation toward the target — the swing for weapon and innate abilities, the effect's… |
| `AreaEffectChangedPresenter.cs` | Shows steam, a Toxic Cloud or darkness filling (floats its name on the first new cell) or clearing (Rulebook §4.9). |
| `AttackDeflectedPresenter.cs` | Floats "Deflected" over the target (Rulebook §10); the miss plays on the following `AttackRolled`. |
| `AttackRolledPresenter.cs` | Shows the target reacting: hit (with "Critical!" text on a crit) or miss (with "Miss" text). |
| `BleedingChangedPresenter.cs` | A Downed hero bleeds (Rulebook §3.3): floats what Bleeding is left. |
| `CombatStartedPresenter.cs` | Floats "!" over the enemy that spotted the party and over every enemy joining a combat (Rulebook §18), then holds a… |
| `ConditionAppliedPresenter.cs` | Floats the condition's name (e.g. |
| `ConditionRemovedPresenter.cs` | Floats "<Name> ends" over the unit when a condition runs out; hides its badge and the Charged / Wet mark. |
| `DamageAbsorbedPresenter.cs` | Floats "Absorbed N" over the unit (Rulebook §10); the reduced damage and the kinetic gain follow. |
| `DamageDealtPresenter.cs` | Floats the damage number and updates the target's health bar from the event. |
| `EventPlayer.cs` | Plays battle events in order, awaiting each presenter; a run of attack results plays together (PROJECT_SPEC §7). |
| `EventPlayerFactory.cs` | Wires the default presenter for every battle event type. |
| `GroundChangedPresenter.cs` | Updates the board's ground tiles (Rulebook §4.9); floats "Fire!" where oil ignites. |
| `HpSpentPresenter.cs` | Casting with HP (Rulebook §9.3): floats the HP paid like damage and updates the health bar. |
| `IEventPresenter.cs` | Presents one event type; the task completes when its animation is done. |
| `ItemConsumedPresenter.cs` | Empties the unit's hand when its weapon is used up (the javelin is thrown); spent arrows show nothing. |
| `ItemEquippedPresenter.cs` | Puts a weapon equipped in the right hand in the unit's hand; other slots have no board visual. |
| `ItemUnequippedPresenter.cs` | Empties the unit's hand when the right-hand weapon goes back to the bag. |
| `LevelReachedPresenter.cs` | A hero reaches a new level (Rulebook §3.4): floats "Level N!" over it and updates its health bar to the new HP and… |
| `LightningJumpedPresenter.cs` | Draws a lightning bolt from the unit the chain left to the enemy it jumps to (its own roll follows). |
| `MovePointsGainedPresenter.cs` | Floats "Surge +2" over the unit that gained movement (Rulebook §10). |
| `ObjectCreatedPresenter.cs` | Spawns the view of a newly raised object (Solidify's Stone Wall, Rulebook §17) on its cells. |
| `ObjectMeltedPresenter.cs` | Floats "Melts!" over a melting object; the fade itself plays on the following `UnitDefeated`. |
| `OpportunityAttackMadePresenter.cs` | Floats "Opportunity attack!" over the reacting unit; its attack plays on the following `AbilityUsed`. |
| `OrbStruckPresenter.cs` | Ball Lightning (Rulebook §14): a bolt from the orb's cell to the enemy it strikes (its roll follows). |
| `ReactionUsedPresenter.cs` | Floats the reaction spell's name ("Deflect!") over the unit that reacted (Rulebook §6.1). |
| `ResourceChangedPresenter.cs` | Spell costs, consumables and Heat gains float text such as "−2 Heat", "+3 Heat" or "−4 kin" (PROJECT_SPEC §5);… |
| `ShotRicochetedPresenter.cs` | Flies Ricochet's shot from the unit it hit to the enemy it bounces to (its own roll follows; Rulebook §10). |
| `TokensRestoredPresenter.cs` | Floats "Haste +2 ◆" over the unit that regained action tokens (Rulebook §10). |
| `TurnStartedPresenter.cs` | Marks the unit whose turn starts; every other view returns to idle. |
| `UnitDefeatedPresenter.cs` | Plays the defeated unit's death. |
| `UnitDownedPresenter.cs` | A hero goes Downed (Rulebook §3.3): floats "Downed" and lays the figure down on its cell. |
| `UnitGotUpPresenter.cs` | A Downed or Unconscious hero gets up (Rulebook §3.3): on its cell, its health bar set, standing. |
| `UnitHealedPresenter.cs` | Floats the healed amount ("+5") and updates the unit's health bar from the event. |
| `UnitMovedPresenter.cs` | Walks the unit along the event's path, cell by cell. |
| `UnitPushedPresenter.cs` | Slides a pushed unit along its path (no walk cycle, no facing change) and floats "Pushed N". |
| `UnitStabilizedPresenter.cs` | A Downed hero is stabilized (Rulebook §3.3): floats "Stabilized" over it. |
| `UnitTeleportedPresenter.cs` | A teleport (god mode, PROJECT_SPEC §4.12): a bolt from where the unit stood to where it lands, then the unit snaps there. |
| `UnitTurnedPresenter.cs` | A patrol turned (Rulebook §18): its sprite faces the new direction at once (the cone is redrawn after). |
| `UnitUnconsciousPresenter.cs` | A Downed hero bleeds out (Rulebook §3.3): floats "Unconscious"; the figure keeps lying on its cell (it already lies… |
| `UnitsWalkedPresenter.cs` | Walks every unit of a world tick at once (PROJECT_SPEC §4.7, Rulebook §18: the party and the patrols): all paths… |
