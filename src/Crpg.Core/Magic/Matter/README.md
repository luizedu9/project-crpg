# src/Crpg.Core/Magic/Matter

Matter school: convert, move, spread and release states.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §17.

| File | What |
|---|---|
| `Matter.cs` | options, cell choices and validation for this school |
| `TransmuteEffect.cs` | convert a ground state on connected cells |
| `TransposeEffect.cs` | move a field to chosen cells |
| `FixationEffect.cs` | clear the area's oil, Toxic Cloud and allies' chemical states; random components |
| `DiffusionEffect.cs` | spread a unit's chemical conditions to the enemies within 2 of it |
| `EquivalenceEffect.cs` | reaction: block an affliction |
| `SolidifyEffect.cs` | raise wall sections |
| `WallRaiser.cs` | builds raised wall objects (Solidify, saves) |
| `FusionEffect.cs` | a Wet target's water fuses: used up, a Luminous flash around it |
| `ChainReactionEffect.cs` | bonus damage per chemical state, then consume |
