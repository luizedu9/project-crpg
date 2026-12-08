# src/Crpg.Core/Magic/Chemistry

Chemistry school: components, oil, toxins, chemical states.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §9.8, §9.9, §16.

| File | What |
|---|---|
| `Chemistry.cs` | oil, drying, components, chemical states |
| `ComponentCost.cs` | Catalyst/Solvent/Precipitate + mana |
| `OilEffect.cs` | Oil Slick: oil the area |
| `ToxicCloudEffect.cs` | Toxic Cloud on the area |
| `QuicklimeEffect.cs` | fire vs Wet units, dries the area |
| `GainComponentEffect.cs` | Refine / Crystallize: gain a component |
| `DistillEffect.cs` | gain Solvent from poison, cloud or water |
| `ChainReactionEffect.cs` | spread chemical conditions between enemies |
| `ReactiveSalveEffect.cs` | reaction: heal a hurt ally |
