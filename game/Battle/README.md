# game/Battle

**Purpose:** Owns the `BattleEngine`, runs the turn flow, routes player intents and AI commands, feeds events to the presenter.
**Depends on:** `Crpg.Core`, `game/Data`, `game/Presentation/Events`, `game/Input`
**Used by:** Main scene
**Rules:** Godot 4 API only; node classes are `public partial class`. No timing (timers, tweens) here. One `async Task RunAsync()` loop; no `async void`.

## Files

_None yet._ Planned in M3: `BattleController`, `TurnFlow`.

## Notes
`Battle.tscn` is the main scene (currently empty). Turn flow: spec §6.5.
