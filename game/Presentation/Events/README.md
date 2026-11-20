# game/Presentation/Events

**Purpose:** Plays battle events in order, awaiting each presenter (spec §7).
**Depends on:** `Crpg.Core.Battle.Events`, `game/Presentation/Units`, `game/Presentation/Board`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Presenters may take time; they never change game state. One presenter per event type.

## Files

### `IEventPresenter.cs` — interface `IEventPresenter<in T> where T : IBattleEvent`
- `Task PresentAsync(T battleEvent)`

### `EventPlayer.cs` — class `EventPlayer`
- `EventPlayer(Node host)` — host supplies the scene tree for pauses.
- `void Register<T>(IEventPresenter<T> presenter)`, `void Ignore<T>()`
- `Task PlayAsync(IEnumerable<IBattleEvent> events)` — in order; throws for an unregistered event type.
- `Task PauseAsync(double seconds)` — readability pause (game time).

### `EventPlayerFactory.cs` — static class `EventPlayerFactory`
- `EventPlayer CreateDefault(Node host, UnitViewRegistry units, GridLayout layout)` — registers every presenter below;
  ignores `BattleStarted`, `RoundStarted`, `TurnEnded`, `BattleEnded` until the HUD (M5).

### Presenters (each `sealed class … : IEventPresenter<TEvent>`)
- `TurnStartedPresenter.cs` — `TurnStartedPresenter(UnitViewRegistry units)`: active unit `ActiveTurn`, others `Idle`.
- `UnitMovedPresenter.cs` — `UnitMovedPresenter(UnitViewRegistry units, GridLayout layout)`: walks the path.
- `AbilityUsedPresenter.cs` — `AbilityUsedPresenter(UnitViewRegistry units, GridLayout layout)`: user animates toward target.
- `AttackRolledPresenter.cs` — `AttackRolledPresenter(UnitViewRegistry units)`: target hit/critical or miss reaction.
- `DamageDealtPresenter.cs` — `DamageDealtPresenter(UnitViewRegistry units)`: health bar from `HpAfter`.
- `UnitDefeatedPresenter.cs` — `UnitDefeatedPresenter(UnitViewRegistry units)`: death animation.

## Notes
New event types fail loudly in `PlayAsync` until they are registered or ignored in the factory.
