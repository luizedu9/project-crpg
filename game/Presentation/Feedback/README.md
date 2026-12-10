# game/Presentation/Feedback

**Purpose:** Floating numbers, projectiles and ability effects in world space (PROJECT_SPEC §6, §7).
**Depends on:** `Crpg.Core.Magic` (`PoolKind`), `game/Presentation/Units` (`AbilityMotion`), Godot
**Used by:** `game/Presentation/Events` (presenters), `game/Presentation/Board` (`BoardView.Feedback`)
**Rules:** Godot 4 API only. Pure presentation: never decides outcomes. Effects free themselves when done.

## Files

| File | What |
|---|---|
| `AreaEffect.cs` | How the particles of an `AreaEffect` move. |
| `BeamEffect.cs` | A line spell from the caster to the target: a straight beam (light) or a wavy whip or tendril (water, gravity) that… |
| `BoltEffect.cs` | What a `BoltEffect` throws. |
| `BuffEffect.cs` | Which way the motes of a `BuffEffect` move. |
| `CloudEffect.cs` | A cloud filling the cells within `Radius` of the target: soft puffs swell in and drift (steam and mist `Rising`, a… |
| `ConeEffect.cs` | A cone spell (Rulebook §4.7: 53° wide, `Length` cells long) from the caster toward the target: the wedge lights up… |
| `DamageColors.cs` | The colour of each damage type (Fire red, Ice frost, Electric blue, Chemical green, Luminous gold, Physical rust brown), shared by floating numbers, dice and damage text. |
| `DashEffect.cs` | A body hurled from the caster to the target: a glowing head with fading afterimages and speed lines along the path… |
| `EffectParticles.cs` | A tiny particle list for code-drawn effects: motes and streaks that move, fall, slow down and fade. |
| `FeedbackLayer.cs` | World-space layer above the units for floating numbers and ability effects. |
| `FloatingText.cs` | Code-only floating label (PROJECT_SPEC §10 allows code trees for tiny dynamic nodes): rises, fades, frees itself. |
| `IAbilityEffect.cs` | An ability effect scene (projectile, impact…) looked up by `VisualId` (PROJECT_SPEC §7). |
| `ImpactEffect.cs` | Default effect: an expanding, fading ring at the target (used for melee and unknown visual ids). |
| `LightningEffect.cs` | Electric effect (PROJECT_SPEC §5): a jagged bolt from the caster (or the last unit reached) to the target that… |
| `ProjectileView.cs` | v1 projectile (arrow, javelin): a short line flying from user to target at constant speed. |
| `PulseEffect.cs` | Rings that roll across an area one after another: a shockwave, a sound blast (`Dashed` rings, like sound marks), a… |
| `RiseEffect.cs` | What grows out of the ground in a `RiseEffect`. |
| `SigilEffect.cs` | An alchemical circle drawn on the ground: two rings turning against each other with rune marks and a star of… |
| `SlashEffect.cs` | A weapon spell's blow: bright crescents cut across the target (`Arcs` of them, crossing), or one full circle around… |
| `SpellEffect.cs` | Base for the code-drawn spell effects (PROJECT_SPEC §7): school colours, a particle list, grid helpers and a… |
| `StreamEffect.cs` | Motes flow along wavy paths from the caster to the target (or back with `Reverse`), then flash where they arrive. |
| `VfxLibrary.cs` | Maps ability `VisualId`s to effect scenes; unknown ids use `DefaultEffect` (PROJECT_SPEC §7). |
