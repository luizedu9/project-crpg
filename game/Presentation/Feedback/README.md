# game/Presentation/Feedback

**Purpose:** Floating numbers, projectiles and ability effects in world space (spec §5, §7.5).
**Depends on:** Godot
**Used by:** `game/Presentation/Events` (presenters), `game/Presentation/Board` (`BoardView.Feedback`)
**Rules:** Godot 4 API only. Pure presentation: never decides outcomes. Effects free themselves when done.

## Files

### `FeedbackLayer.cs` — `partial class FeedbackLayer : Node2D`
Layer above the units (`Board/Feedback`).
- `[Export] VfxLibrary Vfx`; colors/sizes: `DamageColor`, `MissColor`, `CriticalColor`, `FontSize`, `RiseDistance`, `FloatSeconds`, `TextOffset`
- `void ShowDamage(Vector2 world, int amount)`, `void ShowMiss(Vector2 world)`, `void ShowCritical(Vector2 world)` — fire-and-forget.
- `Task PlayEffectAsync(string visualId, Vector2 fromWorld, Vector2 toWorld)` — instantiates the `VfxLibrary` scene, awaits impact.

### `VfxLibrary.cs` — `[GlobalClass] partial class VfxLibrary : Resource` (`content/themes/vfx_library.tres`)
- `[Export] Dictionary<string, PackedScene> Effects`, `[Export] PackedScene DefaultEffect`
- `PackedScene Resolve(string visualId)` — unknown ids → `DefaultEffect` (spec §7.5); throws if that is unset too.

### `IAbilityEffect.cs` — interface `IAbilityEffect`
- `Task PlayAsync(Vector2 from, Vector2 to)` — local to the feedback layer; completes on impact.

### `ProjectileView.cs` — `partial class ProjectileView : Node2D, IAbilityEffect` (scene `ProjectileView.tscn`)
Line flying user → target. Exports: `Speed`, `Length`, `Width`, `Color`.

### `ImpactEffect.cs` — `partial class ImpactEffect : Node2D, IAbilityEffect` (scene `ImpactEffect.tscn`)
Default effect: expanding fading ring at the target. Exports: `MaxRadius`, `Seconds`, `Color`.

### `FloatingText.cs` — `partial class FloatingText : Node2D` (code-only)
- `static FloatingText Spawn(Node parent, Vector2 position, string text, Color color, int fontSize, float rise, float seconds)` — rises, fades, frees.

## Notes
- Current mapping: `arrow`, `javelin` → projectile; `slash`, `stab` and anything unknown → impact ring.
- `vfx_library.tres` uses a typed dictionary; edit it in the Godot inspector rather than by hand.
