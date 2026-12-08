# src/Crpg.Core/Magic/Atmosphere

Atmosphere school: weather zones, wind, steam and condensation.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §13.

| File | What |
|---|---|
| `Weather.cs` | weather zones and clouds on the board |
| `WeatherCentre.cs` | the centre cell of each weather zone |
| `Tailwind.cs` | Slipstream's tailwind zone |
| `WindEffect.cs` | Wind: clear air, then push |
| `VaporizeEffect.cs` | boil wet/icy cells, hit units on them |
| `RimeEffect.cs` | freeze wet cells, gain Heat, chill units |
| `CondenseEffect.cs` | dry cells become wet; fire boils to steam |
| `QuenchEffect.cs` | reaction: cancel a heating effect on allies |
