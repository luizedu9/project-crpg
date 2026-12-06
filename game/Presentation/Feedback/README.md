# game/Presentation/Feedback

**Purpose:** Floating numbers, projectiles and ability effects in world space (PROJECT_SPEC §6, §7).
**Depends on:** `Crpg.Core.Magic` (`PoolKind`), `game/Presentation/Units` (`AbilityMotion`), Godot
**Used by:** `game/Presentation/Events` (presenters), `game/Presentation/Board` (`BoardView.Feedback`)
**Rules:** Godot 4 API only. Pure presentation: never decides outcomes. Effects free themselves when done.

## Files

### `FeedbackLayer.cs` — `partial class FeedbackLayer : Node2D`
Layer above the units (`Board/Feedback`).
- `[Export] VfxLibrary Vfx`; colors/sizes: `DamageColor`, `MissColor`, `CriticalColor`, `FontSize`, `RiseDistance`, `FloatSeconds`, `TextOffset`
- `void ShowDamage(Vector2 world, int amount)`, `void ShowHeal(Vector2 world, int amount)` (`HealColor`, green), `void ShowMiss(Vector2 world)`, `void ShowCritical(Vector2 world)`, `void ShowGraze(Vector2 world)` — fire-and-forget.
- `void ShowInfo(Vector2 world, string text)` ("Pushed 3"), `void ShowCondition(Vector2 world, string text)` ("Overheated!", `ConditionColor`), `void ShowResource(Vector2 world, string text, PoolKind pool, int delta, int row = 0)` (row 1 = one line higher)
  — above the damage numbers (`ResourceTextLift`); colors `InfoColor`, `HeatColor`, `ColdColor`, `KineticColor`, `ManaColor`.
- `IAbilityEffect CreateEffect(string visualId)` — instantiates the `VfxLibrary` scene without playing it (the presenter reads
  its `Motion` first); `Task PlayEffectAsync(IAbilityEffect effect, Vector2 fromWorld, Vector2 toWorld)` adds and plays it,
  awaiting impact; `Task PlayEffectAsync(string visualId, …)` does both.

### `VfxLibrary.cs` — `[GlobalClass] partial class VfxLibrary : Resource` (`content/themes/vfx_library.tres`)
- `[Export] Dictionary<string, PackedScene> Effects`, `[Export] PackedScene DefaultEffect`
- `PackedScene Resolve(string visualId)` — unknown ids → `DefaultEffect` (PROJECT_SPEC §7); throws if that is unset too.

### `IAbilityEffect.cs` — interface `IAbilityEffect`
- `AbilityMotion Motion` — the caster's body motion for a spell with this effect (weapon / innate abilities always strike).
- `Task PlayAsync(Vector2 from, Vector2 to)` — local to the feedback layer; completes on impact.

### `EffectParticles.cs` — sealed class `EffectParticles`
Plain particle list for code-drawn effects: `Add(position, velocity, life, size, color, gravity, drag, streak)`,
`Step(delta)`, `Draw(CanvasItem)` (fading dots, or streaks along the velocity).

### `SpellEffect.cs` — abstract `partial class SpellEffect : Node2D, IAbilityEffect`
Base of the spell effects. Stays at the layer origin and draws in layer coordinates. Exports `Motion`, `Color` (school),
`AccentColor`, `CellSize` (64), `FeetOffset` (unit position → feet, 22), `LingerSeconds`, `FadeSeconds`. Helpers:
`Sparks` (`EffectParticles`), `FinishLater` (linger, fade, free), `CellsWithin(radius)` (Rulebook §4.2 distance),
`DrawArea` (fills those cells and outlines the edge), `DrawGroundRing`, `DrawGlow`.

### `BoltEffect.cs` — `partial class BoltEffect : SpellEffect` (+ `enum BoltShape { Orb, Shard, Flask, Rock }`)
Projectile with a trail, straight or lobbed (`ArcHeight`), bursting on impact (`BurstParticles`, `BurstRadius`,
`HeavyBurst` for splashes); `AreaRadius` ≥ 0 lights that area at the target. Exports `Shape`, `Size`, `Speed`, `TrailRate`.

### `AreaEffect.cs` — `partial class AreaEffect : SpellEffect` (+ `enum AreaMotion { Orbit, Rise, Fall, Inward, Burst, Arcs }`)
Lights every cell within `Radius` (−1 = none, 0 = the cell) around the target or the caster (`AtTarget`), sends a ring
across it (inward for `Inward`) and fills it with particles for `Seconds`; `ArcSparks` adds flickering arcs. Completes
after `ImpactSeconds`. Exports `Rate`, `FillAlpha`, `ParticleSize`.

### `ConeEffect.cs` — `partial class ConeEffect : SpellEffect`
The 53° wedge (Rulebook §4.7) `Length` cells long toward the target: fill, a front that reaches the end in
`TravelSeconds` (impact), streaks or droplets (`Streaks`) and optional rolling `Waves`.

### `BeamEffect.cs` — `partial class BeamEffect : SpellEffect`
Caster → target line that grows in `GrowSeconds` (impact): straight beam, or a whip / tendril with `Amplitude` and
`Waves`; holds `HoldSeconds`, then fades from the caster's end or, with `Retract`, pulls back. Splash at the target.

### `RiseEffect.cs` — `partial class RiseEffect : SpellEffect` (+ `enum RiseShape { Spike, Pillar, Crystal, Claws }`)
Grows out of the ground at the target's feet — `Across` 3 adds the two cells beside it, square to the caster (walls,
barriers) — with debris, holds `HoldSeconds`, fades. Exports `Height`, `Width`, `RiseSeconds`.

### `StreamEffect.cs` — `partial class StreamEffect : SpellEffect`
`Count` motes flow on wavy paths caster → target (`Reverse`: back), optionally arched (`ArcHeight`), and flash on
arrival; when caster and target are the same cell they gather in from around it. Exports `TravelSeconds`,
`SpreadSeconds`, `Wobble`, `MoteSize`.

### `BuffEffect.cs` — `partial class BuffEffect : SpellEffect` (+ `enum BuffFlow { Up, Down, Inward }`)
On the target unit: ground rings, motes rising, falling or drawn in (`Streaks` for speed lines) for `Seconds`, and an
optional `Shell` flashing around the body.

### `SlashEffect.cs` — `partial class SlashEffect : SpellEffect`
Weapon spells: `Arcs` crossing crescents cut the target (`Radius`, `Thickness`, `CutSeconds`), or with `AroundCaster` one
full sweep round the caster. `Heavy` adds a ground crack, shock ring and dust; `Shards` bursts the target into ice.

### `PulseEffect.cs` — `partial class PulseEffect : SpellEffect`
`Rings` rings roll across the cells within `Radius` of the target or the caster (`AtTarget`), `Interval` apart, each
`RingSeconds`: out, or closing in (`Inward`); broken arcs for sound (`Dashed`); flat on the ground (`Ground`) with
`Dust` thrown out. Shockwaves, sound blasts, gravity fields.

### `CloudEffect.cs` — `partial class CloudEffect : SpellEffect`
Soft puffs swell over the cells within `Radius` (`Density`, `Opacity`): `Rising` steam and smoke, a `Swirl`ing storm,
`Rain` streaks per second, lightning `Flashes`, heat `Shimmer` lines, toxic `Bubbles`. Holds `Seconds`; impact at
`ImpactSeconds`.

### `SigilEffect.cs` — `partial class SigilEffect : SpellEffect`
Transmutation's circle: two counter-turning rings with rune marks and a star of `Points` draw themselves in
`DrawSeconds` over the cells within `Radius` (−1: at the target's feet), flash, and send motes up (`Rate`). `Link` adds
a circle at the caster with motes flowing both ways (exchanges, swaps).

### `DashEffect.cs` — `partial class DashEffect : SpellEffect`
A glowing body rushes caster → target (`Speed`, lobbed by `ArcHeight`) leaving `Ghosts` afterimages and speed lines;
lands with a shock ring and dust (`Heavy`: wider). The unit's real move follows from its own event.

### `ProjectileView.cs` — `partial class ProjectileView : Node2D, IAbilityEffect` (scene `ProjectileView.tscn`)
Line flying user → target (arrows, javelins). Exports: `Motion` (Strike), `Speed`, `Length`, `Width`, `Color`.

### `ImpactEffect.cs` — `partial class ImpactEffect : Node2D, IAbilityEffect` (scene `ImpactEffect.tscn`)
### `LightningEffect.cs` — `partial class LightningEffect : Node2D, IAbilityEffect` (scene `LightningEffect.tscn`)
A jagged bolt between the two points, redrawn with new bends `Flickers` times (`FlickerSeconds` each), then fading
(`FadeSeconds`). Exports `Motion` (Cast), `Color`, `Width`, `Segments`, `Jitter`. Used for chain jumps (`lightning`) and,
through `content/vfx/`, Spark, Arc Discharge and Conduit Line.

Default effect: expanding fading ring at the target (melee weapons, bites). Exports: `Motion` (Strike), `MaxRadius`,
`Seconds`, `Color`.

### `FloatingText.cs` — `partial class FloatingText : Node2D` (code-only)
- `static FloatingText Spawn(Node parent, Vector2 position, string text, Color color, int fontSize, float rise, float seconds)` — rises, fades, frees.

## Notes
- Mapping (`content/themes/vfx_library.tres`): `arrow`, `javelin` → projectile; `lightning` → bolt; every spell's
  `VisualId` is its id → its own scene `content/vfx/<spell id>.tscn` (one of the effects above, with the school's
  colours, the caster's motion and the spell's real radius / cone length; `ricochet` also plays the bounce); `slash`, `stab`, `thrust`, `bite` and anything unknown →
  impact ring.
- `vfx_library.tres` uses a typed dictionary; edit it in the Godot inspector rather than by hand.
