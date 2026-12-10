# src/Crpg.Core/Dice

**Purpose:** Dice expressions (`NdS+B`) and rolling.
**Depends on:** nothing
**Used by:** `Crpg.Core.Abilities`, `Crpg.Core.Battle`
**Rules:** No Godot types. All randomness in the rules goes through `IDiceRoller` (Rulebook §2.1).

## Files

### `DiceExpression.cs` — `readonly record struct DiceExpression`
- `DiceExpression(int count, int sides, int bonus = 0)` — throws when count or sides < 1.
- `int Count`, `int Sides`, `int Bonus`
- `int Min` / `int Max` — all dice 1 / all dice max, plus bonus.
- `static DiceExpression Parse(string text)` — `"2d6+1"`, `"1d8"`, `"1d4-1"` (spaces, `D` allowed); `FormatException` otherwise.
- `static bool TryParse(string? text, out DiceExpression result)`
- `int Roll(IDiceRoller roller, int diceMultiplier = 1, ICollection<DieResult>? faces = null)` — rolls `Count × multiplier`
  dice, adds `Bonus` once; each die is appended to `faces` when given.
- `DiceExpression Stepped(int steps, int sidesPerStep = 2)` — the dice `steps` sizes bigger (`d4 → d6 → … → d14`;
  Rulebook §3.4); dice below `d4` and 0 steps unchanged.
- `string ToString()` — canonical `1d8+3`.

### `DiceText.cs` — static class `DiceText`
- `string Stepped(string text, int steps, int sidesPerStep = 2)` — every `NdS` written in rules text made `steps` sizes
  bigger (a spell's or a condition's one line); a bare `d20` is left alone.

### `DieResult.cs` — `readonly record struct DieResult(int Sides, int Value)` — one rolled die.

### `IDiceRoller.cs` — interface `IDiceRoller`
- `int Roll(int sides)` — one die, `1..sides`.

### `SeededDiceRoller.cs` — class `SeededDiceRoller : IDiceRoller`
Production roller; same seed ⇒ same sequence (replays).
- `SeededDiceRoller(int seed)`, `int Seed`

### `FixedDiceRoller.cs` — class `FixedDiceRoller : IDiceRoller`
Returns a fixed sequence; for tests.
- `FixedDiceRoller(params int[] rolls)`, `int Remaining`
- `Roll` throws when exhausted or when a value exceeds `sides`.

## Notes
Dice are consumed in a fixed order: initiative (one d20 per unit, placement order), then per attack
the d20 and, on hit, the damage dice. Tests rely on this order.
