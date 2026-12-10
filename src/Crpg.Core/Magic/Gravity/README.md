# src/Crpg.Core/Magic/Gravity

Gravity school: pull, wells, levitation and drops, time dilation, orbit links and warped projectiles.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §11.

| File | What |
|---|---|
| `Gravity.cs` | gravity zones (Gravity Well, Warp Field), their round-end pulls, Dilation's turn delay |
| `PullEffect.cs` | pull the target toward the caster |
| `GravityWellEffect.cs` | units slide toward a centre (also Cyclone) |
| `DropEffect.cs` | drop a Levitated unit + shockwave |
| `AnchorEffect.cs` | reaction: stop a forced movement |
| `DelayTurnEffect.cs` | Dilation: the target's turn moves to the end of the initiative |
| `OrbitLockEffect.cs` | Orbit Lock: two enemies linked and drawn together |
| `Orbit.cs` | Orbit Lock's links (`OrbitLink`): drawing, meeting, round ends |
| `Warp.cs` | Warp Field: projectiles ±2, its side's ignore line of sight |
