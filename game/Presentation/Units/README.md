# game/Presentation/Units

**Purpose:** One view per unit; visuals sit behind `IUnitVisual` so art can be swapped (PROJECT_SPEC §7).
**Depends on:** `Crpg.Core.Units`, Godot
**Used by:** `game/Presentation/Board`, `game/Presentation/Events`
**Rules:** Godot 4 API only. Views show events; they never read Core objects to decide anything and never decide outcomes.

## Files

| File | What |
|---|---|
| `AbilityMotion.cs` | How the user's body moves when it uses an ability (picks the sprite animation). |
| `ChargedMarker.cs` | The Charged mark (Rulebook §14) under a unit: a pale blue, slowly pulsing ring of crackle dashes, shown while the… |
| `ConditionBadges.cs` | Placeholder condition marks (Rulebook §7): a centered row of small chips above the health bar, one per active… |
| `FacingDirection.cs` | The 8 sprite facings, named like the sprite builder's animation suffixes (`walk_south_east`). |
| `HealthBar.cs` | Small HP bar drawn above a unit. |
| `HeatStage.cs` | Ice / Warm / Fire by thirds of a unit's max Heat (Rulebook §9.5): which Heat look it shows (PROJECT_SPEC §6). |
| `IUnitVisual.cs` | How a unit looks and animates (PROJECT_SPEC §7). |
| `ItemSprites.cs` | Item id → sprite (content); weapons use it in the holder's hand, the inventory as icons. |
| `ObjectBlockVisual.cs` | Placeholder visual for a raised object (Solidify's Stone Wall; `StoneObjectVisual.tscn`, Rulebook §17): one block… |
| `ShapeUnitVisual.cs` | v1 placeholder visual (PROJECT_SPEC §6, §7): a colored circle with initials, animated with short tweens. |
| `SpriteUnitVisual.cs` | Sprite-animated visual (PROJECT_SPEC §6 v2, Rulebook §10) with up to 8 facings; optional Heat looks (`HeatFrames`). |
| `UnitView.cs` | One unit on the board (PROJECT_SPEC §7): a swappable visual plus a health bar. |
| `UnitViewRegistry.cs` | Unit views by `UnitId` — identity across layers is the id, never node references (PROJECT_SPEC §3.3). |
| `UnitVisualSetup.cs` | What a visual needs to know about its unit: the body node it moves, the faction and a short label. |
| `UnitVisualState.cs` | Persistent look of a unit visual between animations (PROJECT_SPEC §7). |
| `WetMarker.cs` | The Wet mark (Rulebook §4.9) under a unit: a deep blue ring with drops that slowly fall around it, shown while the… |
