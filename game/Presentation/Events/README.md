# game/Presentation/Events

**Purpose:** Plays battle events in order, awaiting each presenter (PROJECT_SPEC §7).
**Depends on:** `Crpg.Core.Battle.Events`, `game/Presentation/Units`, `game/Presentation/Board`, `game/Presentation/Feedback`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Presenters may take time; they never change game state. One presenter per event type.

## Files

### `IEventPresenter.cs` — interface `IEventPresenter<in T> where T : IBattleEvent`
- `Task PresentAsync(T battleEvent)`

### `EventPlayer.cs` — class `EventPlayer`
- `EventPlayer(Node host)` — host supplies the scene tree for pauses.
- `event Action<IBattleEvent>? EventStarting` — raised as each event starts presenting (HUD log / turn order listen here).
- `void Register<T>(IEventPresenter<T> presenter)`, `void Ignore<T>()`
- `Task PlayAsync(IEnumerable<IBattleEvent> events)` — in order; throws for an unregistered event type.
- `Task PauseAsync(double seconds)` — readability pause (game time).

### `EventPlayerFactory.cs` — static class `EventPlayerFactory`
- `EventPlayer CreateDefault(Node host, BoardView board, IReadOnlyBattleState state, ItemSprites itemSprites, IEventPresenter<DiceRolled>? dice = null)`
  — registers every presenter below, and `dice` (the HUD's `DiceTray`) for `DiceRolled` (ignored when null); `BattleStarted`, `RoundStarted`, `TurnEnded` and `BattleEnded` have no board animation (ignored here, shown by the HUD); nor has `CheatUsed` (the log tells
  it; its changes follow as their own events).

### Presenters (each `sealed class … : IEventPresenter<TEvent>`)
- `TurnStartedPresenter.cs` — `TurnStartedPresenter(UnitViewRegistry units)`: active unit `ActiveTurn`, others `Idle`.
- `UnitMovedPresenter.cs` — `UnitMovedPresenter(UnitViewRegistry units, GridLayout layout)`: walks the path.
- `AbilityUsedPresenter.cs` — `AbilityUsedPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)`:
  creates the `VisualId` effect, the user plays its motion toward the target (the swing for weapon and innate
  abilities), then the effect plays (projectile, area, cone, beam…).
- `AttackRolledPresenter.cs` — `AttackRolledPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: hit reaction (+ "Critical!")
  or miss reaction (+ "Miss").
- `DamageDealtPresenter.cs` — `DamageDealtPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floating damage, health bar.
- `UnitDefeatedPresenter.cs` — `UnitDefeatedPresenter(UnitViewRegistry units)`: death animation.
- `LevelReachedPresenter.cs` — `LevelReachedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Level N!" over the hero and updates its health bar to the new HP and max HP (Rulebook §3.4). `ExperienceGained` is ignored (the log and the unit sheet tell it).
- `UnitDownedPresenter.cs` — `UnitDownedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Downed · Bleeding N", empties the health bar, `PlayDownedAsync` (Rulebook §3.3).
- `BleedingChangedPresenter.cs` — `BleedingChangedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Bleeding N".
- `UnitStabilizedPresenter.cs` — `UnitStabilizedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Stabilized".
- `UnitUnconsciousPresenter.cs` — `UnitUnconsciousPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Unconscious"; the figure keeps lying on its cell.
- `UnitGotUpPresenter.cs` — `UnitGotUpPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)`: shows the view on its cell again, sets the health bar, floats "Back up", `PlayGetUpAsync`.
- `ItemEquippedPresenter.cs` — `ItemEquippedPresenter(UnitViewRegistry units, ItemSprites sprites)`: a right-hand weapon's sprite (shown on weapon attacks).
- `ItemUnequippedPresenter.cs` — `ItemUnequippedPresenter(UnitViewRegistry units)`: empty hand when the right hand is emptied.
- `UnitHealedPresenter.cs` — `UnitHealedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "+N" (green) and updates the health bar.
- `HpSpentPresenter.cs` — `HpSpentPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: casting with HP — floats the HP paid like damage and updates the health bar.
- `ItemConsumedPresenter.cs` — `ItemConsumedPresenter(UnitViewRegistry units)`: empty hand when the weapon is used up (thrown); arrows show nothing.
- `UnitPushedPresenter.cs` — `UnitPushedPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)`:
  slides the unit (no walk cycle), floats "Pushed N", hit reaction when it stopped early.
- `ResourceChangedPresenter.cs` — `ResourceChangedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`:
  `Cost` / `Item` changes and Heat gains float text ("−2 Heat", "+3 Heat", "−4 kin", "−2 mana"); kinetic from walking
  and the resets after combat float nothing (the HUD bars show the numbers).
- `ConditionAppliedPresenter.cs` — `ConditionAppliedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Scorched!" / "Overheated!" and shows its badge (`UnitView.SetCondition`, with the stacks); Charged also shows the unit's Charged mark (`UnitView.SetCharged`).
- `OpportunityAttackMadePresenter.cs` — `OpportunityAttackMadePresenter(UnitViewRegistry units, FeedbackLayer feedback)`:
  floats "Opportunity attack!" over the reacting unit; its swing plays on the following `AbilityUsed`.
- `ReactionUsedPresenter.cs` — `ReactionUsedPresenter(UnitViewRegistry units, FeedbackLayer feedback, IReadOnlyBattleState state)`:
  floats the reaction spell's name ("Deflect!") over the reactor.
- `AttackDeflectedPresenter.cs` — `AttackDeflectedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Deflected"
  over the target; the miss plays on the following `AttackRolled`.
- `DamageAbsorbedPresenter.cs` — `DamageAbsorbedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Absorbed N".
- `MovePointsGainedPresenter.cs` — `MovePointsGainedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Surge +2".
- `TokensRestoredPresenter.cs` — `TokensRestoredPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Haste +2 ◆".
- `ConditionRemovedPresenter.cs` — `ConditionRemovedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Overheated ends"; hides its badge (`UnitView.ClearCondition`) and the Charged / Wet mark when Charged / Wet ends.
- `UnitTeleportedPresenter.cs` — `UnitTeleportedPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)`: Arc Step — the `lightning` bolt from the old cell to the new, then the unit snaps there.
- `OrbStruckPresenter.cs` — `OrbStruckPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)`: Ball Lightning — the `lightning` bolt from the orb's cell to its target.
- `LightningJumpedPresenter.cs` — `LightningJumpedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: a
  lightning bolt (`VisualId` `lightning`) from the unit the chain left to the enemy it jumps to.
- `ShotRicochetedPresenter.cs` — `ShotRicochetedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: Ricochet's
  bounce (`VisualId` `ricochet`, for now the Fling effect) from the first enemy hit to the next.
- `ObjectCreatedPresenter.cs` — `ObjectCreatedPresenter(BoardView board, IReadOnlyBattleState state)`:
  spawns the object's view on its cells (`BoardView.SpawnObject`).
- `GroundChangedPresenter.cs` — `GroundChangedPresenter(GroundLayer ground, GridLayout layout, FeedbackLayer feedback)`:
  applies the change to the board's ground tiles; floats "Fire!" where oil ignites.
- `AreaEffectChangedPresenter.cs` — `AreaEffectChangedPresenter(GroundLayer ground, GridLayout layout, FeedbackLayer feedback)`:
  shows / clears steam, Toxic Cloud or darkness; floats its name on the first new cell.
- `ObjectMeltedPresenter.cs` — `ObjectMeltedPresenter(UnitViewRegistry units, FeedbackLayer feedback)`: floats "Melts!"
  over an object that goes away when the combat ends; the fade plays on the following `UnitDefeated`.

### `UnitsWalkedPresenter.cs` — `UnitsWalkedPresenter(UnitViewRegistry, GridLayout) : IEventPresenter<UnitsWalked>`
Every walker of a world tick (party and patrols) plays its path at the same time (a repeated cell is a step spent
waiting; trailing waits dropped).

### `UnitTurnedPresenter.cs` — `UnitTurnedPresenter(UnitViewRegistry) : IEventPresenter<UnitTurned>`
A patrol faces its new direction at once (the controller redraws the cones after).

### `CombatStartedPresenter.cs` — `CombatStartedPresenter(UnitViewRegistry, FeedbackLayer, Func<double, Task> pause) : IEventPresenter<CombatStarted>, IEventPresenter<CombatJoined>`
Shows the fighters' views (ambushers lying hidden reveal themselves, Rulebook §18), floats "!" over the spotter (or
each joiner), then pauses `AlarmSeconds` (0.6).

## Notes
- `ExplorationStarted`, `CombatEnded` and `PartyArrived` have nothing to animate (ignored; the HUD logs them).
New event types fail loudly in `PlayAsync` until they are registered or ignored in the factory.
