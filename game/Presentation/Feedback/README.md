# game/Presentation/Feedback

**Purpose:** Floating numbers, projectiles and ability effects in world space (PROJECT_SPEC §6, §7).
**Depends on:** `Crpg.Core.Magic` (`PoolKind`), Godot
**Used by:** `game/Presentation/Events` (presenters), `game/Presentation/Board` (`BoardView.Feedback`)
**Rules:** Godot 4 API only. Pure presentation: never decides outcomes. Effects free themselves when done.

## Files

### `FeedbackLayer.cs` — `partial class FeedbackLayer : Node2D`
Layer above the units (`Board/Feedback`).
- `[Export] VfxLibrary Vfx`; colors/sizes: `DamageColor`, `MissColor`, `CriticalColor`, `FontSize`, `RiseDistance`, `FloatSeconds`, `TextOffset`
- `void ShowDamage(Vector2 world, int amount)`, `void ShowHeal(Vector2 world, int amount)` (`HealColor`, green), `void ShowMiss(Vector2 world)`, `void ShowCritical(Vector2 world)`, `void ShowGraze(Vector2 world)` — fire-and-forget.
- `void ShowInfo(Vector2 world, string text)` ("Pushed 3"), `void ShowCondition(Vector2 world, string text)` ("Overheated!", `ConditionColor`), `void ShowResource(Vector2 world, string text, PoolKind pool, int delta, int row = 0)` (row 1 = one line higher)
  — above the damage numbers (`ResourceTextLift`); colors `InfoColor`, `HeatColor`, `ColdColor`, `KineticColor`, `ManaColor`.
- `Task PlayEffectAsync(string visualId, Vector2 fromWorld, Vector2 toWorld)` — instantiates the `VfxLibrary` scene, awaits impact.

### `VfxLibrary.cs` — `[GlobalClass] partial class VfxLibrary : Resource` (`content/themes/vfx_library.tres`)
- `[Export] Dictionary<string, PackedScene> Effects`, `[Export] PackedScene DefaultEffect`
- `PackedScene Resolve(string visualId)` — unknown ids → `DefaultEffect` (PROJECT_SPEC §7); throws if that is unset too.

### `IAbilityEffect.cs` — interface `IAbilityEffect`
- `Task PlayAsync(Vector2 from, Vector2 to)` — local to the feedback layer; completes on impact.

### `ProjectileView.cs` — `partial class ProjectileView : Node2D, IAbilityEffect` (scene `ProjectileView.tscn`)
Line flying user → target. Exports: `Stride`, `Length`, `Width`, `Color`. `ThermalBoltEffect.tscn` (orange) is a thicker,
slower instance of it.

### `ImpactEffect.cs` — `partial class ImpactEffect : Node2D, IAbilityEffect` (scene `ImpactEffect.tscn`)
### `LightningEffect.cs` — `partial class LightningEffect : Node2D, IAbilityEffect` (scene `LightningEffect.tscn`)
A jagged bolt between the two points, redrawn with new bends `Flickers` times (`FlickerSeconds` each), then fading
(`FadeSeconds`). Exports `Color`, `Width`, `Segments`, `Jitter`. Used for `spark`, `arc_discharge`, `conduit_line` and chain
jumps (`lightning`) in `content/themes/vfx_library.tres`.

Default effect: expanding fading ring at the target. Exports: `MaxRadius`, `Seconds`, `Color`. `IceGraspEffect.tscn`
is a larger, slower light-blue burst.

### `FloatingText.cs` — `partial class FloatingText : Node2D` (code-only)
- `static FloatingText Spawn(Node parent, Vector2 position, string text, Color color, int fontSize, float rise, float seconds)` — rises, fades, frees.

## Notes
- Current mapping: `arrow`, `javelin` → projectile; `thermal_bolt` → its bolt; `ice_grasp` → the icy burst; `slash`, `stab`, `push`
  and anything unknown → impact ring.
- `vfx_library.tres` uses a typed dictionary; edit it in the Godot inspector rather than by hand.
