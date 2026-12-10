# src/Crpg.Core/Magic/Costs

Spell costs (Rulebook §9.2). School-specific costs live in their school folder.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §9.2.

| File | What |
|---|---|
| `EnergyKind.cs` | enum: which pool a resource cost drains |
| `PoolChange.cs` | `PoolChange(Pool, Delta)` |
| `CostPlan.cs` | what a cost takes now, or why not |
| `Energy.cs` | give/take pool amounts as `CostPlan`s |
| `EnergyCost.cs` | abstract cost with `Plan(...)` overloads |
| `ManaCost.cs` | mana only |
| `ResourceAndManaCost.cs` | one pool amount + mana |
