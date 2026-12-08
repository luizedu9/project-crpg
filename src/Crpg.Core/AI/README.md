# src/Crpg.Core/AI

**Purpose:** Chooses commands for AI-controlled units, including which carried weapon to hold (PROJECT_SPEC §4.8, Rulebook §8).
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Items`, `Crpg.Core.Magic`, `Crpg.Core.Conditions`, `Crpg.Core.Terrain`
**Used by:** `game/Battle`
**Rules:** No Godot types. Brains only return commands (the same ones a player issues, equips included); they never
mutate state. Brains are stateless — all they know comes from `AiContext`, so each call re-derives the same plan.
Scoring reads effects and conditions as data (never spell or condition ids); its weights are AI tuning, not rules.

## Files

| File | What |
|---|---|
| `AiContext.cs` | Read-only window on a battle for brains: state and queries, but no way to execute commands. |
| `AiScoring.cs` | A candidate command, its expected value and the action tokens it costs. |
| `AiTactics.cs` | Building blocks shared by the brains (PROJECT_SPEC §4.8, Rulebook §8). |
| `AidBrain.cs` | Wraps a hero's brain so it helps Downed allies first (Rulebook §3.3; PROJECT_SPEC §4.8). |
| `BrainSelector.cs` | Picks the brain for a unit from its starting weapon's first ability (or its first innate ability when it starts… |
| `CasterBrain.cs` | Caster brain (PROJECT_SPEC §4.8) for units that fight with spells: 1. |
| `ConditionValue.cs` | How much a condition hurts (positive) or helps (negative) its bearer, read from its effects, never from its id… |
| `ConsumableBrain.cs` | Wraps a brain so the unit first uses consumables from its bag (PROJECT_SPEC §4.8, Rulebook §8). |
| `ExplorationBrain.cs` | The party's walk when players are AI (demo / headless runs, PROJECT_SPEC §4.7): the first living party member leads… |
| `IAiBrain.cs` | Chooses commands for an AI-controlled unit (PROJECT_SPEC §4.8). |
| `IdleBrain.cs` | Brain for units that do nothing (PROJECT_SPEC §4.8): Training Constructs with no weapon, innate ability or spell. |
| `MeleeBrain.cs` | Melee brain (PROJECT_SPEC §4.8, Rulebook §8): 1. |
| `RangedBrain.cs` | Ranged brain (PROJECT_SPEC §4.8, Rulebook §8) around its preferred (reusable) ranged weapon: 0. |
| `RangedOption.cs` | "Can I hit someone at range this turn with anything I carry?" — used by the melee brain when it cannot reach melee… |
| `ReactionBrain.cs` | How AI-controlled units answer reactions (Rulebook §6.2, PROJECT_SPEC §4.8): every offer is taken — opportunity… |
