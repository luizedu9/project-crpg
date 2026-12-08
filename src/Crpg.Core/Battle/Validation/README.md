# src/Crpg.Core/Battle/Validation

**Purpose:** The single command validator used by previews and execution (Rulebook §5, PROJECT_SPEC §3.3).
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Battle.Commands`, `Crpg.Core.Grid`, `Crpg.Core.Abilities`, `Crpg.Core.Units`
**Used by:** `Crpg.Core.Battle` (`BattleEngine`, `CommandExecutor`), `game/UI` (reason → text)
**Rules:** Pure; never changes state or rolls dice. Player errors are `ValidationResult`s, never exceptions.

## Files

| File | What |
|---|---|
| `CommandValidator.cs` | The single validator for every command, used by previews and execution alike (Rulebook §5, PROJECT_SPEC §3.3). |
| `ValidationReason.cs` | Why a command is invalid; the UI translates it to text (PROJECT_SPEC §3.3). |
| `ValidationResult.cs` | Outcome of validating a command: valid, or the first rule it broke. |
