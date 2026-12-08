# src/Crpg.Core/Magic/Thermal

Thermal school: heating, chilling, Heat, fire and water on the ground.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §9.5, §9.6, §12.

| File | What |
|---|---|
| `Temperature.cs` | heating/chilling effects on units and cells, overloads |
| `HeatingEffect.cs` | heating effect on the target |
| `ChillingEffect.cs` | chilling effect on the target |
| `GainHeatEffect.cs` | caster gains Heat per Hit/unit |
| `SiphonHeatEffect.cs` | Siphon Heat: remove heat from a unit or cell |
| `BurnCellsEffect.cs` | area burns for N rounds (Flame Line, Inferno) |
| `ChosenBoilEffect.cs` | Flashpoint: picked wet cells boil |
| `CryoSnapEffect.cs` | reaction: chill a melee attacker |
| `Water.cs` | soak, freeze, boil, thaw cells |
