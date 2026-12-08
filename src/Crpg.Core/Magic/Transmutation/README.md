# src/Crpg.Core/Magic/Transmutation

Transmutation school: change, move and swap states, cells and units.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §17.

| File | What |
|---|---|
| `Transmutation.cs` | options, cell choices and validation for this school |
| `TransmuteEffect.cs` | convert a ground state on connected cells |
| `TransposeEffect.cs` | move a field to chosen cells |
| `FixationEffect.cs` | remove states from chosen cells |
| `ExchangeEffect.cs` | move a condition between units |
| `EquivalenceEffect.cs` | reaction: block an affliction |
| `SolidifyEffect.cs` | raise wall sections |
| `WallRaiser.cs` | builds raised wall objects (Solidify, saves) |
| `PermuteEffect.cs` | allies swap places in a cycle |
| `FissionEffect.cs` | bonus damage per chemical state, then consume |
