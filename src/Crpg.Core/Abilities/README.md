# src/Crpg.Core/Abilities

**Purpose:** Ability definitions, range targeting, attack resolution and preview numbers (weapons are items: `Items/`).
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`, `Crpg.Core.Magic` (spell data), `Crpg.Core.Conditions` (catalog)
**Used by:** `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types. Rule numbers come from `RulesConfig`, never literals.

## Files

### `AbilityId.cs` — `readonly record struct AbilityId(string Value)`
Ability identity, unique within a unit.

### `AbilitySource.cs` — `enum AbilitySource`
`Weapon` (usable while that weapon is in hand), `Innate` (the body), `Spell` (Rulebook §9), `Aid` (every hero's
Stabilize and Administer, from `RulesConfig`; Rulebook §3.3). Must match where the ability is listed (checked at setup).

### `AidKind.cs` — `enum AidKind`
`None`, `Stabilize`, `Administer`: what an aid ability does to a Downed ally (Rulebook §3.3).

### `Delivery.cs` — `enum Delivery`
`Melee`, `Ranged` (Rulebook §3). Set in content, not derived from distance; decides the defense used against the
ability and which melee / ranged rules (Overheated, Frostbite, AI choices) apply — spells included.

### `TargetRule.cs` — `enum TargetRule`
`Enemy`, `Ally` (same faction, not self), `Self`, `AnyUnit`, `Cell`, `OtherUnit` (any living unit but the user),
`SelfOrAlly` (the user or its faction: reaction spells), `DownedAlly` (a Downed unit of its faction: aid abilities).

### `DamageType.cs` — `enum DamageType`
`Physical`, `Fire`, `Ice`, `Electric`, `Chemical`, `Luminous` (Rulebook §2.3); Resistance and Vulnerability are per type.

### `AttackAttribute.cs` — `enum AttackAttribute`
`Finesse`, `Intellect`, `None` (no roll): what an ability adds to its d20 (Rulebook §2.2, the Attack column).

### `RollOutcome.cs` — `enum RollOutcome`
`Miss`, `Graze`, `Hit`, `Critical` — lowest first, so a downgrade is one step down (Rulebook §2.2).

### `AbilityCost.cs` — `enum AbilityCost`
`Tokens` (action tokens: a spell its `Tokens`, a weapon attack 1 then 2 — `Unit.TokenCost`), `Reaction` (reaction spells: offered at their trigger, never used with a command; Rulebook §5.2).

### `AbilityDefinition.cs` — `sealed record AbilityDefinition(...)`
Fields as in PROJECT_SPEC §4.2: `Id, Name, Description, Source, Delivery, MinRange, MaxRange, RequiresLineOfSight, TargetRule, Damage, DamageType, Cost, VisualId, ConsumesWeapon = false, SpellDefinition? Spell = null, AmmoType? Ammunition = null`.
No attack bonus: attack rolls use the user's Finesse and damage adds its Might (Rulebook §3).
`ConsumesWeapon`: using it removes the granting weapon (e.g. the javelin's Hurl).
`Ammunition`: each use spends one of that type from the Ammunition slot, hit or miss (Shoot: arrows; Rulebook §8).
- `bool IsAttack` — a weapon or innate attack (not a spell, not aid). `bool IsAid` — `Source == Aid`; `AidKind Aid`
  (init) — what it does.
- `bool DealsDamage` — a weapon / innate attack, or a spell with a damage, Momentum Strike, push or slide effect
  (what Overheated / Frostbite downgrade, Rulebook §7).
- `bool IsSpell` — `Source == Spell`; `Spell` holds school, energy cost and effects (`Magic/`). For spells `Damage` is only the previewed dice.
- `int Tokens` (init, 1) — action tokens a spell or aid ability costs (1–3); weapon attacks ignore it.
- `bool IsPhysicalProjectile` — ranged and spends ammunition or throws its weapon (Shoot, Fling, Hurl): what Accelerate
  Shot and Deflect act on. `bool IsReaction` — `Cost == Reaction`.

### `RulesConfig.cs` — `sealed record RulesConfig`
- `static RulesConfig Default` — the Rulebook's numbers.
- `ExplorationRules Exploration` — vision, joining and following outside combat (`Exploration/`).
- `AttackDieSides` (20), `InitiativeDieSides` (20), `AutomaticMissRoll` (1), `CriticalRoll` (20),
  `CriticalDiceMultiplier` (2), `MinimumDamageOnHit` (1), `GrazeBand` (4), `TokensPerTurn` (3),
  `BasicAttackTokens` (1), `ExtraAttackTokens` (2), `BaseDefense` (10, Rulebook §3.2: before armor, natural armor and shield), `EquipTokenCost` (1), `RangedMinRange` (2), `Magic` (`MagicRules.Default`), `Conditions` (`ConditionCatalog.Default`).
- Criticals roll the damage dice `CriticalDiceMultiplier` times as often and add the bonus once (`1d8` + Might 3 → `2d8+3`).
- `Attributes` (`AttributeRules.Default`, `Units/`). `Elite` (`EliteRules.Default`, `Units/`; Rulebook §19). `Levels` (`LevelRules.Default`, `Units/`; Rulebook §3.4).
- `AbilityDefinition UnarmedStrike` — the Strike of an empty-handed character (Rulebook §8.1, §8.2): id `unarmed`, "Strike",
  innate, melee 1, `1d4` Physical, Finesse, tokens; `Unit.Abilities` adds it (no weapon equipped; not for objects).
- `int DownedBleeding` (3) — a hero's Bleeding when it goes Downed; `int GetUpHp` (1) — HP Downed heroes
  get up with after a won combat, and Unconscious ones with a Rousing Draught (Rulebook §3.3).
- `AbilityDefinition Stabilize` (`◆`, id `stabilize`) and `Administer` (`◆ ◆`, id `administer`) — aid abilities, range
  1, `DownedAlly`, no roll; `Unit.Abilities` gives them to every hero (Rulebook §3.3).

### `AttackRoll.cs` — `sealed record AttackRoll(int NaturalRoll, int Total, RollOutcome Outcome)`
The d20 part of an attack; shared by weapon attacks and the spell attack roll. `bool Hit` (Hit or Critical), `bool Critical`,
`bool Graze`, `bool Landed` (not a Miss); `AttackRoll Downgraded()` — one tier lower (at most one per attack).

### `AttackOutcome.cs` — `sealed record AttackOutcome(int NaturalRoll, int Total, RollOutcome Outcome, int Damage)`
`Damage` is 0 on a miss and halved on a graze.

### `AttackResolver.cs` — static class `AttackResolver` (Rulebook §2.2, §2.3)
- `AttackOutcome Resolve(AbilityDefinition ability, int attackBonus, int damageBonus, int targetDefense, IDiceRoller dice, RulesConfig rules, DiceExpression? extraDice = null)`
  — roll then damage unless it misses (`extraDice`: the ammunition's bonus dice; halved on a graze).
- `AttackRoll RollToHit(int attackBonus, int targetDefense, IDiceRoller dice, RulesConfig rules)` — the d20, judged by `Judge`.
- `RollOutcome Judge(int natural, int total, int defense, RulesConfig rules)` — natural 20 Critical, natural 1 Miss, Hit at
  `defense` or more, Graze within `GrazeBand` below, else Miss (also re-judges after Deflect).
- `int RollDamage(DiceExpression damage, int damageBonus, bool critical, IDiceRoller dice, RulesConfig rules, DiceExpression? extraDice = null, ICollection<DieResult>? faces = null)`
  (also an overload with `IReadOnlyList<DiceExpression> extraDice`: ammunition, then Accelerate Shot) — `faces` collects every die rolled
  — dice (then `extraDice`) + Might; critical: all dice × `CriticalDiceMultiplier`, bonuses once; at least `MinimumDamageOnHit`.
- `int Graze(int damage, RollOutcome outcome)` — halved on a graze, rounded up, at least 1; `int Reduce(int amount, RollOutcome
  outcome)` — a reduced effect (thermal shift, slide) on a graze: half, toward zero.
- `double HitChance(int attackBonus, int targetDefense, RulesConfig rules, bool downgraded = false)` / `double GrazeChance(...)` —
  the share of the 20 naturals that Hit (or Crit) / Graze; `downgraded`: each outcome one tier lower (Overheated, Frostbite).
- `int MinDamage(DiceExpression damage, int damageBonus, RulesConfig rules, DiceExpression? extraDice = null)` / `int MaxDamage(...)` — non-critical damage range, at least `MinimumDamageOnHit`.

### `AbilityTargeting.cs` — static class `AbilityTargeting`
- `bool IsInRange(AbilityDefinition ability, GridPos from, GridPos to)` — octagonal distance in `MinRange..MaxRange`.
- `IReadOnlyList<GridPos> RangeCells(GridMap map, AbilityDefinition ability, GridPos from)` — in-range cells, row by row; ignores LOS and units.

## Notes
- Ranged abilities (weapons and spells) never target adjacent units: their `MinRange` is at least
  `RulesConfig.RangedMinRange` (2), checked at setup (PROJECT_SPEC §4.2).
- Target-rule and LOS checks need battle state and live in `Battle/Validation/CommandValidator`.
- `AbilityPreview` lives in `Battle/` because it carries a `ValidationReason`.
