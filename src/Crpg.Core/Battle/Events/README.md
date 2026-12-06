# src/Crpg.Core/Battle/Events

**Purpose:** Battle events — immutable, ordered records of what happened, used to drive presentation (PROJECT_SPEC §3.3, §7).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Magic`
**Used by:** `Crpg.Core.Battle`, `game/Presentation/Events`, `game/UI`
**Rules:** Records only; each carries enough data to animate without querying state.

## Files

### `IBattleEvent.cs` — marker interface `IBattleEvent`

### `InitiativeRolling.cs` — `InitiativeRolling(IReadOnlyList<UnitId> Rollers)` — initiative is about to be rolled by `Rollers` in this order (battle start, combat start, enemies joining); one `DiceRolled(Initiative)` per roller follows.
### `BattleStarted.cs` — `BattleStarted(IReadOnlyList<UnitId> TurnOrder)`
### `RoundStarted.cs` — `RoundStarted(int Round)` — first round is 1.
### `TurnStarted.cs` — `TurnStarted(UnitId Unit)`
### `UnitMoved.cs` — `UnitMoved(UnitId Unit, IReadOnlyList<GridPos> Path, int CostSpent)` — `Path` starts with the origin cell.
### `AbilityUsed.cs` — `AbilityUsed(UnitId User, AbilityId Ability, GridPos Target, string VisualId, AbilitySource Source)`
### `AttackRolled.cs` — `AttackRolled(UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetDefense, RollOutcome Outcome, Delivery Delivery)`
`Total` = d20 + the ability's attack attribute; `TargetDefense` = the target's current Defense; `bool Hit` / `Critical` / `Graze`.
### `DiceRolled.cs` — `DiceRolled(UnitId Roller, UnitId? Target, RollPurpose Purpose, IReadOnlyList<DieResult> Dice, int Modifier, int Total, RollCheck? Check = null, DamageType? DamageType = null)`
Every roll, just before the event it decides. `Dice` in roll order; `Modifier` = expression bonus + attribute; `Total` = the
value used (raised by the minimum damage on hit; before condition changes and the HP/mana cap). `Check` only for rolls vs Defense.
### `RollPurpose.cs` — `enum RollPurpose` — `Initiative`, `Attack`, `Damage`, `CollisionDamage`, `OverloadDamage`, `ActivationDamage`, `BurnDamage`, `ShockDamage` (an electrified cell, Rulebook §14), `Healing`, `ManaRestore`, `Absorb` (damage prevented while Braced), `PoisonDamage` (Poisoned at a turn
start).
### `RollCheck.cs` — `RollCheck(int TargetNumber, RollOutcome Outcome)` — the Defense a roll had to reach and its tier; `bool Success` (Hit or Critical), `Critical`, `Graze`.
### `DamageDealt.cs` — `DamageDealt(UnitId Target, int Amount, DamageType Type, int HpAfter, int Adjusted = 0)` — `HpAfter` floors at 0; `Adjusted`: how much the target's Resistance (negative) or Vulnerability (positive) changed it (Rulebook §2.3).
### `UnitDefeated.cs` — `UnitDefeated(UnitId Unit)` — also an object broken, or gone when the combat ends (its cells are freed). Heroes are never defeated: they go down (below).
### `UnitDowned.cs` — `UnitDowned(UnitId Unit, int Bleeding)` — a hero reached 0 HP and is Downed (Rulebook §3.3): it keeps its cell, items and turns.
### `BleedingChanged.cs` — `BleedingChanged(UnitId Unit, int Bleeding, bool FromDamage)` — a Downed hero's Bleeding dropped: at its turn start, or from a hit (`FromDamage`, right after its `DamageDealt`). At 0 a `UnitUnconscious` follows.
### `UnitStabilized.cs` — `UnitStabilized(UnitId Helper, UnitId Unit)` — Stabilize: the Downed hero's Bleeding no longer drops at its turn start.
### `UnitUnconscious.cs` — `UnitUnconscious(UnitId Unit)` — a Downed hero bled out and is Unconscious: out of the turn order, still lying on its cell, items kept, never a target (also every Downed hero when a combat ends without a victory).
### `UnitGotUp.cs` — `UnitGotUp(UnitId Unit, GridPos Cell, int Hp)` — a Downed or Unconscious hero stands again on `Cell`: healed in the fight (after its `UnitHealed`), with 1 HP when a combat is won (a Downed one; after `CombatEnded`, before `FieldRest`), or with 1 HP from a Rousing Draught (an Unconscious one, after `ItemUsed`).
### `ObjectCreated.cs` — `ObjectCreated(UnitId Unit, string Name, IReadOnlyList<GridPos> Cells, int Hp)` — an object (a stone wall or pillar) appeared on `Cells` (its position first).
### `ObjectMelted.cs` — `ObjectMelted(UnitId Unit)` — an object that doesn't last after combat goes away when the combat ends (Rulebook §18); `UnitDefeated` follows and frees its cells.

### `GroundChanged.cs` — `GroundChanged(GroundState State, IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed, GroundChangeCause Cause)` (+ `enum GroundChangeCause`: `Spell`, `ObjectGone`, `ObjectPlaced`, `Evaporate`, `Condense`, `Ignite`, `Thaw`, `Freeze`, `Expire`, `Rain` — Downpour wet the cell or put its fire out, `Dried` —
Quicklime dried water without steam, `Oiled` — Oil Slick, `Transmuted` — Transmute, Transpose, Fixation, Fission) — a ground state appeared or left, row by row (Rulebook §4.9).

### `AreaEffectChanged.cs` — `AreaEffectChanged(AreaEffect Effect, IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed)` — steam, Toxic Cloud or darkness filled or cleared (round end, Wind, end of combat).
### `TurnEnded.cs` — `TurnEnded(UnitId Unit)`
### `BattleEnded.cs` — `BattleEnded(Faction Winner)`
### `ItemEquipped.cs` — `ItemEquipped(UnitId Unit, string ItemId, EquipmentSlot Slot)` — the item is now in `Slot` (Rulebook §8).
### `ItemUnequipped.cs` — `ItemUnequipped(UnitId Unit, string ItemId, EquipmentSlot Slot)` — the item left `Slot` for the bag (unequipped or displaced).
### `ItemConsumed.cs` — `ItemConsumed(UnitId Unit, string ItemId, EquipmentSlot Slot, int Remaining)` — one was spent from `Slot` (thrown javelin, shot arrow); `Remaining` 0 = the slot is empty.
### `ItemUsed.cs` — `ItemUsed(UnitId Unit, string ItemId, int Remaining)` — one consumable was used from the bag; `Remaining` 0 = gone. Its effects follow (`ResourceChanged(Item)`, `UnitHealed`).
### `UnitHealed.cs` — `UnitHealed(UnitId Unit, int Amount, int HpAfter)` — HP regained; `Amount` is after the cap at max HP.
### `ResourceChanged.cs` — `ResourceChanged(UnitId Unit, PoolKind Pool, int Before, int After, ResourceChangeCause Cause)` — a magic pool changed (only emitted when the value changes); `int Delta`.
### `ConditionApplied.cs` — `ConditionApplied(UnitId Unit, string ConditionId, string Name, int Turns, UnitId Clock, int Stacks = 1)` — gained or refreshed; `Clock` = whose turns count it (Rulebook §7); `Stacks` for Corruption; `Turns` 0 = this turn only or until combat ends.

### `HpSpent.cs` — `HpSpent(UnitId Unit, int Amount, int HpAfter)` — HP paid to cast with HP (Rulebook §9.3); not damage.
### `ConditionRemoved.cs` — `ConditionRemoved(UnitId Unit, string ConditionId, string Name)` — ran out at the end of the unit's own turn.
### `ShotRicocheted.cs` — `ShotRicocheted(UnitId From, UnitId To)` — Ricochet's shot bounced from the first enemy hit to another (Rulebook §10); the bounce's own `AttackRolled` and `DamageDealt` follow.
### `UnitTeleported.cs` — `UnitTeleported(UnitId Unit, GridPos From, GridPos To)` — Arc Step moved the caster beside its target (Rulebook §14): no path, no Opportunity Attacks; the landing cell's ground follows.
### `OrbStruck.cs` — `OrbStruck(UnitId Caster, GridPos Orb, UnitId Target)` — at a round's end a Ball Lightning orb strikes an enemy (Rulebook §14); its `AttackRolled`, `DamageDealt` and grounding follow.
### `LightningJumped.cs` — `LightningJumped(UnitId From, UnitId To)` — Arc Discharge jumped to a Charged or Wet enemy (Rulebook §14). Before the jump's own `AttackRolled`, `DamageDealt` and (on a Hit) `ConditionRemoved`.
### `OpportunityAttackMade.cs` — `OpportunityAttackMade(UnitId Attacker, UnitId Target, AbilityId Ability)` — the attacker spends its reaction on the target leaving its reach; `AbilityUsed` and the attack follow (Rulebook §6.2).
### `ReactionUsed.cs` — `ReactionUsed(UnitId Reactor, AbilityId Ability, ReactionTrigger Trigger, UnitId Source, UnitId Target)` — a reaction spell is taken (its cost and effect follow; opportunity attacks use `OpportunityAttackMade`).
### `AttackDeflected.cs` — `AttackDeflected(UnitId Reactor, UnitId Attacker, UnitId Target, int DefenseBonus)` — Deflect raised the target's Defense; the `AttackRolled` that follows is a miss.
### `AttackMiraged.cs` — `AttackMiraged(UnitId Reactor, UnitId Attacker, UnitId Target)` — Mirage (Rulebook §15): the target lowered the attack one tier; the `AttackRolled` that follows shows it.
### `MovementAnchored.cs` — `MovementAnchored(UnitId Reactor, UnitId Source, UnitId Target)` — Anchor (Rulebook §11): the target wasn't moved by the source's shove, pull or slide (no `UnitPushed`, no collision).
### `ReactionLost.cs` — `ReactionLost(UnitId Unit)` — Resonant Pulse (Rulebook §15): the unit lost its available reaction until its next turn.
### `DamageAbsorbed.cs` — `DamageAbsorbed(UnitId Unit, int Incoming, int Prevented)` — Braced (Rulebook §7); the reduced `DamageDealt` and the kinetic gain follow.
### `TokensRestored.cs` — `TokensRestored(UnitId Unit, int Tokens, int TokensAfter)` — Haste (Rulebook §10): `Tokens` spent action tokens came back, for Strides and weapon attacks only; `TokensAfter` left now.
### `MovePointsGained.cs` — `MovePointsGained(UnitId Unit, int Points, int MovePointsAfter)` — Surge: every later Stride action this turn gets `Points` more; `MovePointsAfter` is the bonus now.
### `UnitPushed.cs` — `UnitPushed(UnitId Unit, IReadOnlyList<GridPos> Path, bool StoppedEarly, UnitId? BlockedBy)` — forced move; `Path` starts at the origin (may be only it); `BlockedBy` = the unit it ran into, null for wall/chasm/corner/edge; `int CellsMoved`.

All are `sealed record … : IBattleEvent`.

### `ExplorationStarted.cs` — `ExplorationStarted()` — the party explores (PROJECT_SPEC §4.7): at the start and after each won combat.
### `UnitsWalked.cs` — `UnitsWalked(IReadOnlyList<UnitPath> Paths)` (+ `UnitPath(UnitId Unit, IReadOnlyList<GridPos> Cells)`) — the steps of one world tick outside combat (the party and the patrols, at once); each path is the start cell and the cell reached.
### `UnitTurned.cs` — `UnitTurned(UnitId Unit, Facing Facing)` — a patrol turned its vision cone (Rulebook §18).
### `CombatStarted.cs` — `CombatStarted(UnitId Spotter, UnitId Seen, IReadOnlyList<UnitId> Combatants)` — combatants in placement order; initiative and `BattleStarted` follow.
### `CombatJoined.cs` — `CombatJoined(IReadOnlyList<UnitId> Units, IReadOnlyList<UnitId> TurnOrder)` — bystanders joined at a round start (or when the last combatant fell), after their initiative rolls; `TurnOrder` is the whole order now.
### `CombatEnded.cs` — `CombatEnded()` — the combat is won but enemies remain; clean-up events and `ExplorationStarted` follow.
### `FieldRest.cs` — `FieldRest()` — after a won combat (Rulebook §18): each living hero's `UnitHealed` (Field Rest), then `ResourceChanged(Mana, Attunement)` (Rulebook §9.3) follow.
### `ItemsDropped.cs` — `ItemsDropped(UnitId Unit, GridPos Cell, IReadOnlyList<Drop> Drops)` — a defeated unit dropped everything it carried (Rulebook §8.6); follows its `UnitDefeated`.
### `DropCollected.cs` — `DropCollected(UnitId Unit, Drop Drop, int Total)` — a hero took a drop into its bag after the fight; `Total` = its count of that item now.
### `ItemBought.cs` — `ItemBought(UnitId Buyer, UnitId Vendor, ItemDefinition Item, int Price, int GoldLeft, int Total, int StockLeft, int Quantity = 1)` — a hero bought one offer — `Quantity` items, a bundle for ammunition (Rulebook §8.7); `Total` = its count of that item now.
### `SneakChanged.cs` — `SneakChanged(UnitId Unit, bool Sneaking)` — a hero entered or left stealth by choice (`SneakCommand`, Rulebook §18); joining a combat ends stealth without it.
### `CheatUsed.cs` — `CheatUsed(UnitId Unit, CheatKind Kind, string Detail)` — a debug cheat (`CheatCommand`, PROJECT_SPEC §4.12) was used; `Detail` says what it did ("level 1 → 3"). The ordinary events of its changes follow.
### `PartyArrived.cs` — `PartyArrived(IReadOnlyList<UnitId> Units)` — the campaign's party came in from another map and its living heroes stand on the entry (Rulebook §18, `BattleEngine.Arrive`); a detection check follows.
### `ItemGiven.cs` — `ItemGiven(UnitId From, UnitId To, ItemStack Stack, int Total)` — a hero handed a bag stack to another (Rulebook §8.1); `Total` = the recipient's count now.
### `ExperienceGained.cs` — `ExperienceGained(UnitId Defeated, int Amount)` — a defeated enemy gave every hero `Amount` XP (Rulebook §3.4); after its `UnitDefeated` and drops; none for a reward of 0.
### `LevelReached.cs` — `LevelReached(UnitId Unit, int Level, int HpAfter, int MaxHp, int MaxMana)` — a hero reached `Level` (Rulebook §3.4), one per level gained, after `ExperienceGained`; its HP, max HP and max Mana at that level (each level: +3 max HP and HP, +1 max Mana and Mana).
### `GoldGiven.cs` — `GoldGiven(UnitId From, UnitId To, int Amount, int FromGold, int ToGold)` — a hero handed gold to another.

## Notes
Records holding lists compare those lists by reference; compare contents explicitly in tests.

Every roll is a `DiceRolled` right before its result: start is `DiceRolled(Initiative)`… → `BattleStarted`; an attack is
`DiceRolled(Attack)` → `AttackRolled`; damage `DiceRolled(Damage)` → `DamageDealt`; a consumable `ItemUsed` →
`DiceRolled(Healing | ManaRestore)` → `UnitHealed` / `ResourceChanged(Item)`; an overload's damage `DiceRolled(OverloadDamage)` →
`DamageDealt`; a push collision `DiceRolled(CollisionDamage)` → `DamageDealt`. The orders below leave them out.

Event orders added by magic (Rulebook §9): a move is `UnitMoved` → `ResourceChanged(Kinetic, Gain)`; a weapon hit is
`AttackRolled` → `ResourceChanged(Kinetic +2, Gain)` → `DamageDealt`; End Turn is `ConditionRemoved`… → `TurnEnded`, and
when the round wraps the ground ages → `RoundStarted`; a heating effect on a Scorched unit (an overload, Rulebook §9.6) is
`ConditionRemoved(scorched)` → `ConditionApplied(overheated)` → `DiceRolled` → `DamageDealt` (Fire; chilling: Chilled,
Frostbite, Ice); a spell is `AbilityUsed` → `ResourceChanged(Cost)` → `AttackRolled` (enemy only; a miss ends here) →
effects (`UnitPushed`, `DamageDealt`, `ConditionApplied`, `ResourceChanged(Heat, Gain)`) → `UnitDefeated`… → caster
`UnitPushed`.

Reactions (Rulebook §6): Deflect is `DiceRolled(Attack)` → `ReactionUsed` → `ResourceChanged(Cost)` → `AttackDeflected` → `AttackRolled` (miss);
Accelerated is `ConditionRemoved` before the shot's `DiceRolled(Attack)`. Braced is `DiceRolled(Damage)` →
`DiceRolled(Absorb)` → `DamageAbsorbed` → `DamageDealt` → `ResourceChanged(Kinetic, Gain)`, and `ConditionRemoved` when
its bearer's turn starts. Ricochet is the first shot's events → `ShotRicocheted` → the bounce's `AttackRolled`,
`DamageDealt`. Juggernaut is the caster's `UnitPushed` → for each enemy passed `AttackRolled` → `DamageDealt` →
`UnitPushed` (aside). Surge is `MovePointsGained` after its cost.
