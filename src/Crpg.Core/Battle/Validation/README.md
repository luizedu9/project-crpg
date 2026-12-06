# src/Crpg.Core/Battle/Validation

**Purpose:** The single command validator used by previews and execution (Rulebook §5, PROJECT_SPEC §3.3).
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Battle.Commands`, `Crpg.Core.Grid`, `Crpg.Core.Abilities`, `Crpg.Core.Units`
**Used by:** `Crpg.Core.Battle` (`BattleEngine`, `CommandExecutor`), `game/UI` (reason → text)
**Rules:** Pure; never changes state or rolls dice. Player errors are `ValidationResult`s, never exceptions.

## Files

### `ValidationReason.cs` — `enum ValidationReason`
`None`, `BattleNotStarted`, `BattleOver`, `UnknownUnit`, `UnitDefeated`, `NotYourTurn`, `OutsideMap`, `AlreadyThere`,
`NotWalkable`, `Occupied`, `NoTokensLeft`, `Unreachable`, `UnknownAbility`, `OutOfRange`,
`InvalidTarget`, `NoLineOfSight`, `ItemNotCarried`, `AlreadyEquipped`, `WrongSlot`, `HandBlocked`, `SlotEmpty`,
`NoAmmunition`, `NotEnoughResources` (spell costs: mana, kinetic for Kinetic spells, Heat for Fire spells — Rulebook §9.2),
`Blinded`, `TargetInDarkness` (the target stands in darkness, the user outside beyond melee reach — an area aimed at a unit too,
Blinding Flash, but not Flare; Rulebook §4.9) (a Blind unit — in
steam — using a ranged ability; checked right after ammunition), `NotUsable` (not a consumable),
`NoEffect` (using the item would change nothing — a Mana Shard at full mana, a Vitality Salve at full HP),
`ReactionPending` (only the pending reaction's answer is accepted), `NoReactionPending`, `NotYourReaction` (a
`ReactCommand` from another unit), `ReactionOnly` (a reaction spell used as a command), `NoMeleeAttack` (Momentum Strike
without a melee weapon or innate attack),
`TargetLacksCondition` (Detonate / Shatter on a target that isn't Overheated / Frostbitten), `SecondTargetMissing` (a two-target spell given one target), `TargetsOutOfSight` (lightning's two targets
can't see each other), `TargetsTooFar` (beyond its pair range: Forked Spark 3), `Levitated` (a melee attack by or at a
Levitated unit, Rulebook §7), `NoChargeToSpend` (a Draw finds no Charged unit — the caster or one within 2, or for a Waves area spell one in its
area; Rulebook §9.7, §15), `Silenced` (a spell by a Silenced unit or one inside a Hush, checked right after ammunition;
a sound spell can be cast while Blind; Rulebook §15), `TargetVeiled` (an enemy farther than 1 targets a Veiled unit directly), `InvalidChosenCell` (chosen cells a spell can't take: more than its limit, repeated, outside its
area, not wet, or a spell that picks none), `NotAVendor`, `NotForSale`, `SoldOut`, `NotEnoughGold`, `InvalidRecipient`
(not another living hero), `InvalidAmount` (Rulebook §8.1, §8.7), `InvalidWalkers` (an unlinked world tick that also
names a party destination or walks one hero twice), `AlreadyStabilized` (Stabilize on a stabilized ally), `NoSalve`
(Administer with no Vitality Salve in the bag; Rulebook §3.3), `InvalidOption` (an option the spell doesn't offer at
its target, or one given to a spell without options), `NotConnected` (Transpose's or Solidify's cells aren't one
group), `NothingChosen` (Transpose or Permute with no cell picked yet; Rulebook §17).

### `ValidationResult.cs` — `readonly record struct ValidationResult(ValidationReason Reason)`
- `static ValidationResult Ok`, `static ValidationResult Fail(ValidationReason reason)`, `bool IsValid`

### `CommandValidator.cs` — internal class `CommandValidator`
- `ValidationResult Validate(ICommand command)` — throws for null or unknown command types.
- `ReachableArea Reachable(Unit unit)` — Stride points and tokens left and parity, on the current map (objects are walls);
  other living units block.

### Exploration (PROJECT_SPEC §4.7)
While exploring, turn commands (move, abilities, End Turn) fail with `NotInCombat`; equip / unequip and consumables
are accepted for any living party member and cost nothing (Rulebook §8.1). `CollectDropCommand`: `BattleNotStarted`,
`BattleOver`, `InCombat` (any combat running), `UnknownUnit`, `UnitDefeated`, `NotInParty`, `NoSuchDrop`. Trading
(Rulebook §8.1, §8.7) has the same first checks, then — `BuyItemCommand`: `NotAVendor`, `NotForSale`, `SoldOut`,
`NotEnoughGold`; `GiveItemCommand`: `InvalidRecipient`, `ItemNotCarried` / `AlreadyEquipped`, `InvalidAmount`;
`GiveGoldCommand`: `InvalidRecipient`, `InvalidAmount` (below 1), `NotEnoughGold`. `CheatCommand`: `Battle/Cheats.Validate`
(PROJECT_SPEC §4.12). No unit rule matches a neutral
character as a target (`InvalidTarget`; Rulebook §18). `WorldTickCommand`: from a living party member (`NotInParty`
otherwise), any time between `Start()` and the end; a destination (the party's, or each `Solo` walker's — those also
`UnknownUnit` / `UnitDefeated` / `NotInParty`, and `InvalidWalkers`) fails with `InCombat` for a hero in the combat or
in a plain battle, then the move checks (`OutsideMap`, `NotWalkable`, `Occupied`, `Unreachable`; its own cell is
fine). `SneakCommand`: between `Start()` and the end, a living hero (`NotInParty`), outside combat in an exploration
encounter (`InCombat`).

## Notes
Check order (first failure wins):
- **React:** `NoReactionPending`, `NotYourReaction` — nothing else (the reactor acts outside its turn).
- **Any other command while a reaction is pending:** `ReactionPending`.
- **All commands:** `BattleNotStarted`, `BattleOver`, `UnknownUnit`, `UnitDefeated`, `NotYourTurn`.
- **Move:** `OutsideMap`, `AlreadyThere`, `NotWalkable`, `Occupied`, `NoTokensLeft` (no points and no tokens), `Unreachable` (beyond the points and tokens left).
- **UseAbility:** `UnknownAbility` (not usable with the weapon in hand), `ReactionOnly`, `NoTokensLeft` (`Unit.TokenCost`),
  `NoAmmunition` (the ability
  needs ammunition the Ammunition slot doesn't hold), `OutsideMap`, `OutOfRange`,
  `InvalidTarget` (a wall spell also needs a straight neighbour with at least one free wall cell), `NoLineOfSight`,
  `TargetInDarkness`, `TargetVeiled` (also for a second target, and Flare's unit; Rulebook §15 — Flare needs no line of
  sight to a target in darkness), `Levitated` (a melee weapon attack, or a melee spell aimed at a unit it rolls against, by or at a
  unit with `NoMeleeAttacks`; never an area),
  `NoMeleeAttack` (Momentum Strike), `InvalidTarget` for Siphon
  Heat on a cell with nothing to draw (no Scorched / Overheated unit, no fire),
  `TargetLacksCondition` (Wet counts for lightning whose conductor is required — Conduit Line),
  then a two-target spell's second target (missing → `SecondTargetMissing`; outside, the same
  cell, out of range, wrong rule, out of sight, lacking the condition, beyond the pair range → `TargetsTooFar`, or —
  lightning only — out of the first's sight → `TargetsOutOfSight`), then the chosen cells (`InvalidChosenCell`; Flashpoint), then
  Transmutation's own checks (`Magic/Transmutation.Reason`: an input must exist, the option, connected cells), then for spells the energy cost (`NotEnoughResources`) — last, so a refused cast
  pays nothing.
- **EquipItem:** `ItemNotCarried` (or `AlreadyEquipped` when it is in a slot), `WrongSlot` (the item doesn't list the
  slot, or lists none), `HandBlocked` (left hand under a two-handed weapon), `NoTokensLeft` (the equip cost).
- **UnequipItem:** `SlotEmpty`, then the equip cost.
- **UseItem:** `ItemNotCarried` (or `AlreadyEquipped`), `NotUsable`, `NotInCombat` (a playstyle consumable while
  exploring, Rulebook §8.4), `NoTokensLeft` (the item's cost; not while exploring), `NoEffect` (no effect would change
  anything: full HP / mana, max kinetic, max Heat or no Heat pool, the condition already held).
