# src/Crpg.Core/Magic/Areas

Areas of effect (Rulebook §4.7).

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §4.7.

| File | What |
|---|---|
| `SpellArea.cs` | abstract area: `Cells(map, caster, clicked)` |
| `RadiusArea.cs` | cells within a radius |
| `LineArea.cs` | straight line from the caster |
| `RayArea.cs` | line from the caster at any angle, within a radius |
| `SquareArea.cs` | 2×2 block |
| `ConeArea.cs` | 53° cone from the caster |
