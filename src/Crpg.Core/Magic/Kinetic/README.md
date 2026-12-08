# src/Crpg.Core/Magic/Kinetic

Kinetic school: motion, forced movement, weapon strikes.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §10, §4.4.

| File | What |
|---|---|
| `AllKineticAndManaCost.cs` | all kinetic (min N) + mana — Momentum Strike |
| `PushEffect.cs` | Push / Wind / Shockwave shove |
| `PushResolver.cs` | forced movement: slide, push, pull, swing, launch, collisions |
| `SlideEffect.cs` | Juggernaut: passed enemies slide aside |
| `SurgeEffect.cs` | extra Stride move points this turn |
| `MomentumStrikeEffect.cs` | melee hit + bonus dice per kinetic spent |
| `SwingEffect.cs` | target moves round the caster |
| `WeaponStrikeEffect.cs` | Sweep: weapon hit on each unit in the area |
| `BounceEffect.cs` | Ricochet: bounce to a second enemy |
| `LaunchEffect.cs` | fling an ally to a landing cell |
| `ChargeEffect.cs` | Juggernaut: caster charges to a cell |
| `RestoreTokensEffect.cs` | Haste: regain spent action tokens |
| `DeflectEffect.cs` | reaction: Defense bonus vs a projectile |
| `SpellMoves.cs` | pure movement helpers shared by validator, execution and UI |
