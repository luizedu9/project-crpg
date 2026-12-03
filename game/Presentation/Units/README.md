# game/Presentation/Units

**Purpose:** One view per unit; visuals sit behind `IUnitVisual` so art can be swapped (PROJECT_SPEC §7).
**Depends on:** `Crpg.Core.Units`, Godot
**Used by:** `game/Presentation/Board`, `game/Presentation/Events`
**Rules:** Godot 4 API only. Views show events; they never read Core objects to decide anything and never decide outcomes.

## Files

### `IUnitVisual.cs` — interface `IUnitVisual`
- `void Initialize(UnitVisualSetup setup)` — once, after being added to its `UnitView`.
- `float TopOffset` — pixels from the cell center up to the top of the figure; `UnitView` puts the HP bar above it.
- `Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath)` — path starts at the current cell.
- `Task PlaySlideAsync(IReadOnlyList<Vector2> worldPath)` — forced move (push), ~0.08 s per cell, no walk cycle.
- `void SetTemperature(float heat)` — thermal tint, −1 (blue) … 0 … +1 (red) (PROJECT_SPEC §5).
- `Task PlayAbilityAsync(AbilityMotion motion, Vector2 targetWorld, bool withWeapon)` — plays the motion's animation;
  `withWeapon` (a `Weapon`-sourced ability) shows the weapon for the swing
- `Task PlayHitAsync(bool critical)`, `Task PlayMissAsync()`, `Task PlayDeathAsync()` (hides the unit at the end)
- `Task PlayDownedAsync()` — a Downed hero (Rulebook §3.3) lies on its cell, dimmed (sprites: the death animation's last
  frame, back to it after a hit; shapes: flattened); `void ShowLying()` — lies down at once (a hero spawned Downed or
  Unconscious); `Task PlayGetUpAsync()` — stands again. Objects do nothing.
- `void SetFacing(Vector2 direction)`, `void SetState(UnitVisualState state)`
- `void SetCrouched(bool crouched)` — sneaking (Rulebook §18 stealth): a lower, fainter figure whose steps take longer;
  tweened in and out. Visual only (the walk's speed is the world clock's).
- `void SetWeapon(Texture2D? weaponSprite)` — the equipped weapon's own sprite; null = empty hand (Rulebook §8). It stays hidden
  except during a weapon attack.

### `AbilityMotion.cs` — `enum AbilityMotion`
`Strike` (attack swing), `Cast` (hand thrust), `Raise` (both arms up), `Sweep` (wind-up and sweep) — chosen by the
spell's effect scene; weapon and innate abilities always `Strike`.

### `ItemSprites.cs` — class `ItemSprites`
- `ItemSprites(IReadOnlyDictionary<string, Texture2D?> sprites)` — from `EncounterContent.ItemSprites`.
- `Texture2D? For(string? itemId)` — weapon sprite in hand / inventory icon; null for nothing or items without art.

### `UnitVisualSetup.cs` — `sealed record UnitVisualSetup(Node2D Body, Faction Faction, string Label)`
`Body` is the node the visual moves (the `UnitView`).

### `UnitVisualState.cs` — `enum UnitVisualState`
`Idle`, `Selected`, `ActiveTurn`, `Dimmed`.

### `ShapeUnitVisual.cs` — `partial class ShapeUnitVisual : Node2D, IUnitVisual` (scene `ShapeUnitVisual.tscn`)
v1 circle with initials; tweens for walk, lunge, hit flash, miss sidestep, death fade. Exports: `Radius`, `PlayerColor`,
`EnemyColor`, `ActiveRingColor`, `FontSize`, `StepSeconds`, `SlideStepSeconds`, `LungeDistance`, `LungeSeconds`, `HitSeconds`,
`DeathSeconds`, `CrouchHeight`, `CrouchStepFactor`, `CrouchAlpha`, `CrouchSeconds` (crouched: squashed vertically,
faint, slower steps). The temperature tint multiplies the fill.

### `SpriteUnitVisual.cs` — `partial class SpriteUnitVisual : Node2D, IUnitVisual`
Sprite-animated visual (v2 art) with up to **8 facings**. `AnimatedSprite2D` whose `SpriteFrames` has `idle`, `walk`,
`attack`, `hit`, `death` — each per direction (`walk_south_east`, from the sprite builder) or undirected (drawn facing
east); checked in `_Ready`; non-looping ones return to `idle`.
- `SetFacing` snaps to the nearest of 8 facings (`FacingDirection`) and swaps animation keeping the current frame.
  Missing direction → its mirror flipped → the undirected/east one flipped. Walking turns at every path step.
- Starts facing east (player) / west (enemy).
- `[Export] Sprite2D Weapon` (in-hand weapon sprite, swings on attack), placed at the SpriteFrames' `hands` metadata for
  the drawn facing (mirrored when flipped) minus `WeaponGrip`; behind the body for `weapon_behind` facings.
  `Vector2 WeaponOffset` is the fallback position when there is no `hands` entry. `float WeaponSwing`.
- `TopOffset` is measured from the first idle frame's highest opaque pixel.
- `[Export] AnimatedSprite2D Sprite`, `int ImpactFrame` (overridden by the SpriteFrames' `impact_frame` metadata from the
  sprite builder) (`PlayAbilityAsync` completes on this attack frame, so effects
  and reactions land on the blow), `StepSeconds`, `SlideStepSeconds`, `MissDistance`, `MissSeconds`, `DeathFadeSeconds`, `CriticalFlash`,
  `ActiveRingColor`, `RingRadius`.
- Instances are content: `content/visuals/<unit>_visual.tscn` for vanguard, emberwarden, arcwright, ash_kin_marauder, ash_kin_skirmisher, crag_hound and the other units,
  all using the placeholder sheets (`assets/placeholder/units/<unit>_sheet.png` / `<unit>_frames.tres`, single direction,
  flipped for west; the Stone Colossus has its own stone-golem sheet with 96×72 frames). Units that hold a weapon
  (Vanguard, Emberwarden, Arcwright, Stonewright, Marauder, Skirmisher) set the `hands` metadata in their
  `_frames.tres` to the drawn hand, so the weapon sprite sits in it. Casters (heroes, Pyromancer, Volt-Caller,
  Tide-Shaper) also have `cast`, `raise` and `sweep` (3 frames, impact on frame 1); a sheet without them plays `cast`,
  then `attack`. Real art goes in `assets/art/<unit>/` through the sprite builder (`addons/crpg_tools`).

- The temperature tint multiplies the sprite's `SelfModulate` (together with the dimmed look).
- Crouching (no crouch art yet): the sprite squashes to `CrouchWidth` × `CrouchHeight` with its feet (the first idle
  frame's lowest opaque pixel) kept in place, fades to `CrouchAlpha`, and walks with steps `CrouchStepFactor` longer and
  the walk cycle at `CrouchWalkSpeed`; `CrouchSeconds` to crouch or stand.

### `CryoBarrierVisual.cs` — `partial class CryoBarrierVisual : Node2D, IUnitVisual` (scene `CryoBarrierVisual.tscn`)
Placeholder Cryo Barrier (Rulebook §12.4): a pale-blue block on each covered cell, more transparent as it warms toward
its melt point; flashes when hit, fades on defeat; ignores walking, attacks, facing and weapons. `[Export] bool FadesWithHeat`
(true); `StoneObjectVisual.tscn` uses the same script in grey with it off (Stone Pillar, Stone Wall; Rulebook §16).
`void SetCells(IEnumerable<Vector2> offsets, Vector2 cellSize)` — cell centers relative to the view (its first cell).

### `TemperatureTint.cs` — static class `TemperatureTint`
- `Color Cold`, `Color Hot`; `Color For(float heat)` — white at 0, lerped toward blue/red with |heat|.

### `FacingDirection.cs` — static class `FacingDirection`
- `IReadOnlyList<string> All` — `east, south_east, south, south_west, west, north_west, north, north_east`.
- `string FromVector(Vector2 direction)` — nearest facing (screen space, Y down).
- `string Mirror(string facing)` — east ↔ west; north/south unchanged. `bool FacesWest(string facing)`.

### `HealthBar.cs` — `partial class HealthBar : Node2D`
- `[Export] Vector2 Size`, `[Export] Color BackColor`, `[Export] Color FillColor`
- `void SetHealth(int hp, int maxHp)` — throws if `maxHp <= 0`.

### `ChargedMarker.cs` — `partial class ChargedMarker : Node2D`
The Charged mark (Rulebook §14): a pale blue ring of turning, pulsing dashes drawn by code (`Color`, `Radius`,
`Dashes`); `UnitView` adds it under the figure.

### `WetMarker.cs` — `partial class WetMarker : Node2D`
The Wet mark (Rulebook §4.9): a deep blue ring with drops falling around it, drawn by code (`Color`, `Radius`,
`Drops`); `UnitView` adds it under the figure.

### `ConditionBadges.cs` — `partial class ConditionBadges : Node2D`
Placeholder condition marks (Rulebook §7): a centered row of chips above the HP bar, one per condition, with a short
label (`Pi` Pinned, `Cr2` Corruption ×2; unknown ids: the name's initials) tinted red (harmful), green (helpful) or blue
(Wet, Charged, Levitated); colors, `FontSize`, `ChipHeight`, `Gap` exported. `void Set(string conditionId, string name,
int stacks = 1)` (adds or updates in place), `void Remove(string conditionId)`, `int Count`.

### `UnitView.cs` — `partial class UnitView : Node2D` (scene `UnitView.tscn`)
- `void SetCharged(bool charged)` — shows or hides a `ChargedMarker` under the unit (created on first use);
  `void SetWet(bool wet)` — the same with a `WetMarker`.
- `void SetCondition(string conditionId, string name, int stacks = 1)` / `void ClearCondition(string conditionId)` — the
  unit's `ConditionBadges`, created on first use `BadgeGap` (11) above the HP bar.
- `[Export] PackedScene VisualScene` — root must implement `IUnitVisual`; `[Export] HealthBar HealthBar`
- `UnitId Id`, `IUnitVisual Visual` (throws before `Setup`)
- `[Export] float HealthBarGap` — gap between the visual's `TopOffset` and the HP bar.
- `void Setup(UnitId id, Faction faction, string name, int hp, int maxHp, Vector2 worldPosition, PackedScene? visualScene = null)`
  — `visualScene` (from `UnitResource.VisualScene`) overrides `VisualScene`.
- `void SetHealth(int hp)`

### `UnitViewRegistry.cs` — class `UnitViewRegistry`
- `IEnumerable<UnitView> All`, `void Add(UnitView view)` (throws on duplicate), `UnitView Get(UnitId id)` (throws if missing), `UnitView? Find(UnitId id)` (null if missing).

## Notes
- `IUnitVisual.Initialize` is an addition to the PROJECT_SPEC §7 interface: visuals need their body, faction and label.
- Art swap: set `UnitResource.VisualScene` to a visual scene. M8 proved it — every unit switched to sprites with a
  one-line data change each and no edits to Core, Battle or Data. `ShapeUnitVisual` remains the default when
  `VisualScene` is empty.
- Character sheets are drawn **empty-handed**; weapon art lives on the weapon (`WeaponResource.Sprite`,
  `assets/placeholder/weapons/*.png`) and is shown via `SetWeapon` (Rulebook §8).
- Sheet layout (48×56 frames, facing right): row 0 idle (2), 1 walk (4), 2 attack (3, impact = frame 1), 3 hit (2),
  4 death (4). Sprites may be taller than a cell (PROJECT_SPEC §6).
- New sprite unit: export frames (facing right) into `assets/art/<unit>/` with a `sprite.json`, run
  **Project → Tools → CRPG: Build unit sprite frames** (see `addons/crpg_tools/README.md`), make a scene with a
  `SpriteUnitVisual` root + `AnimatedSprite2D` + `Weapon` children using the built frames, point the unit's `VisualScene` at it.
- Turn-order portraits (`UnitResource.Portrait`): placeholders in `assets/placeholder/portraits/<unit>.png`, a square cut
  from the top of the idle frame 0 of each sheet (wide figures like the Crag Hound keep the head side), 1 px transparent border.
- Textures render with the **Nearest** filter project-wide (`project.godot`), so pixel art stays crisp.
