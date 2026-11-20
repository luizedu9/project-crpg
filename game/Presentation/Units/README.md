# game/Presentation/Units

**Purpose:** One view per unit; visuals sit behind `IUnitVisual` so art can be swapped.
**Depends on:** `Crpg.Core.Units`, `game/Presentation/Board`
**Used by:** `game/Presentation/Events`
**Rules:** Godot 4 API only; node classes are `public partial class`. Views read from events, never decide outcomes.

## Files

_None yet._ Planned in M3: `UnitView` (scene), `IUnitVisual`, `ShapeUnitVisual`.

## Notes
Art swap design: spec §7.
