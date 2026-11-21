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
- `void SetWeapon(Texture2D? weaponSprite)` — the equipped weapon's own sprite in hand; null = empty hand (§3.12).

### `WeaponSprites.cs` — class `WeaponSprites`
- `WeaponSprites(IReadOnlyDictionary<string, Texture2D?> sprites)` — from `EncounterContent.WeaponSprites`.
- `Texture2D? For(string? weaponId)` — null for unarmed or weapons without art.

### `UnitVisualSetup.cs` — `sealed record UnitVisualSetup(Node2D Body, Faction Faction, string Label)`
`Body` is the node the visual moves (the `UnitView`).

### `UnitVisualState.cs` — `enum UnitVisualState`
`Idle`, `Selected`, `ActiveTurn`, `Dimmed`.

### `ShapeUnitVisual.cs` — `partial class ShapeUnitVisual : Node2D, IUnitVisual` (scene `ShapeUnitVisual.tscn`)
v1 circle with initials; tweens for walk, lunge, hit flash, miss sidestep, death fade. Exports: `Radius`, `PlayerColor`,
`EnemyColor`, `ActiveRingColor`, `FontSize`, `StepSeconds`, `LungeDistance`, `LungeSeconds`, `HitSeconds`, `DeathSeconds`.

### `SpriteUnitVisual.cs` — `partial class SpriteUnitVisual : Node2D, IUnitVisual`
Sprite-animated visual (v2 art). `AnimatedSprite2D` whose `SpriteFrames` must have `idle`, `walk`, `attack`, `hit`,
`death` (checked in `_Ready`; non-looping ones return to `idle`). Sheets face right; `SetFacing` flips.
- `[Export] Sprite2D Weapon` (in-hand weapon sprite, mirrored with facing, swings on attack), `Vector2 WeaponOffset`, `float WeaponSwing`
- `[Export] AnimatedSprite2D Sprite`, `int ImpactFrame` (`PlayAbilityAsync` completes on this attack frame, so effects
  and reactions land on the blow), `StepSeconds`, `MissDistance`, `MissSeconds`, `DeathFadeSeconds`, `CriticalFlash`,
  `ActiveRingColor`, `RingRadius`.
- Instances are content: `content/visuals/<unit>_visual.tscn` for fighter, archer, goblin, goblin_archer and wolf
  (placeholder sheets and `SpriteFrames` in `assets/placeholder/<unit>_sheet.png` / `<unit>_frames.tres`).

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
- Art swap: set `UnitResource.VisualScene` to a visual scene. M8 proved it — every unit switched to sprites with a
  one-line data change each and no edits to Core, Battle or Data. `ShapeUnitVisual` remains the default when
  `VisualScene` is empty.
- Character sheets are drawn **empty-handed**; weapon art lives on the weapon (`WeaponResource.Sprite`,
  `assets/placeholder/weapons/*.png`) and is shown via `SetWeapon` (§3.12).
- Sheet layout (48×56 frames, facing right): row 0 idle (2), 1 walk (4), 2 attack (3, impact = frame 1), 3 hit (2),
  4 death (4). Sprites may be taller than a cell (§5).
- New sprite unit: draw a sheet (frames facing right), build a `SpriteFrames` with the five animations, make a scene
  with a `SpriteUnitVisual` root + `AnimatedSprite2D` child, set `ImpactFrame`, point the unit's `VisualScene` at it.
