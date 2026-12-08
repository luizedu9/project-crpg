# src/Crpg.Core/Magic/Kinetic

Kinetic school: motion, forced movement, weapon strikes.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §10, §4.4.

| File | What |
|---|---|
| `KineticStepsAndManaCost.cs` | kinetic in whole steps of N (as many as held) + mana — Momentum Strike |
| `PushEffect.cs` | Push / Wind / Shockwave shove |
| `PushResolver.cs` | forced movement: slide, push, pull, collisions |
| `SlideEffect.cs` | Juggernaut: passed enemies slide aside |
| `SurgeEffect.cs` | extra Stride move points this turn |
| `MomentumStrikeEffect.cs` | melee hit + bonus dice per kinetic spent |
| `WeaponStrikeEffect.cs` | Sweep, Knockback: weapon hit on each unit reached |
| `BounceEffect.cs` | Ricochet: bounce to a second enemy |
| `DashEffect.cs` | Dash Strike: dash in a line, then a weapon blow |
| `ChargeEffect.cs` | Juggernaut: caster charges to a cell |
| `RestoreTokensEffect.cs` | Haste: regain spent action tokens |
| `DeflectEffect.cs` | reaction: Defense bonus vs a projectile |
| `SpellMoves.cs` | pure movement helpers shared by validator, execution and UI |
