# game/Presentation/Events

**Purpose:** Plays battle events in order, awaiting each presenter.
**Depends on:** `Crpg.Core.Battle`, `game/Presentation/Units`, `game/Presentation/Feedback`
**Used by:** `game/Battle`
**Rules:** Godot 4 API only; node classes are `public partial class`. Presenters may take time; they never change game state.

## Files

_None yet._ Planned in M3: `EventPlayer`, `IEventPresenter<T>`, one presenter per event type.

## Notes
spec §7.
