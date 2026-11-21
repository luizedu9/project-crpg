# game/Presentation/Units

**Purpose:** One view per unit; visuals sit behind `IUnitVisual` so art can be swapped (spec §7).
**Depends on:** `Crpg.Core.Units`, Godot
**Used by:** `game/Presentation/Board`, `game/Presentation/Events`
**Rules:** Godot 4 API only. Views show events; they never read Core objects to decide anything and never decide outcomes.

## Files

### `IUnitVisual.cs` — interface `IUnitVisual`
- `void Initialize(UnitVisualSetup setup)` — once, after being added to its `UnitView`.
- `Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath)` — path starts at the current cell.
- `Task PlayAbilityAsync(string visualId, Vector2 targetWorld)`
- `Task PlayHitAsync(bool critical)`, `Task PlayMissAsync()`, `Task PlayDeathAsync()` (hides the unit at the end)
- `void SetFacing(Vector2 direction)`, `void SetState(UnitVisualState state)`

### `UnitVisualSetup.cs` — `sealed record UnitVisualSetup(Node2D Body, Faction Faction, string Label)`
`Body` is the node the visual moves (the `UnitView`).

### `UnitVisualState.cs` — `enum UnitVisualState`
`Idle`, `Selected`, `ActiveTurn`, `Dimmed`.

### `ShapeUnitVisual.cs` — `partial class ShapeUnitVisual : Node2D, IUnitVisual` (scene `ShapeUnitVisual.tscn`)
v1 circle with initials; tweens for walk, lunge, hit flash, miss sidestep, death fade. Exports: `Radius`, `PlayerColor`,
`EnemyColor`, `ActiveRingColor`, `FontSize`, `StepSeconds`, `LungeDistance`, `LungeSeconds`, `HitSeconds`, `DeathSeconds`.

### `HealthBar.cs` — `partial class HealthBar : Node2D`
- `[Export] Vector2 Size`, `[Export] Color BackColor`, `[Export] Color FillColor`
- `void SetHealth(int hp, int maxHp)` — throws if `maxHp <= 0`.

### `UnitView.cs` — `partial class UnitView : Node2D` (scene `UnitView.tscn`)
- `[Export] PackedScene VisualScene` — root must implement `IUnitVisual`; `[Export] HealthBar HealthBar`
- `UnitId Id`, `IUnitVisual Visual` (throws before `Setup`)
- `void Setup(UnitId id, Faction faction, string name, int hp, int maxHp, Vector2 worldPosition, PackedScene? visualScene = null)`
  — `visualScene` (from `UnitResource.VisualScene`) overrides `VisualScene`.
- `void SetHealth(int hp)`

### `UnitViewRegistry.cs` — class `UnitViewRegistry`
- `IEnumerable<UnitView> All`, `void Add(UnitView view)` (throws on duplicate), `UnitView Get(UnitId id)` (throws if missing).

## Notes
- `IUnitVisual.Initialize` is an addition to the §7 interface: visuals need their body, faction and label.
- Art swap (M8): set `UnitResource.VisualScene` to a sprite visual scene; nothing else changes.
