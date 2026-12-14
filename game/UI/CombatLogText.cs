using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>One combat-log line per battle event. Uses the state only to look up names (definitions are immutable).</summary>
public static class CombatLogText
{
    /// <summary>The log line for <paramref name="battleEvent"/>, or null when it is not worth a line.</summary>
    public static string? Describe(IBattleEvent battleEvent, IReadOnlyBattleState state) => battleEvent switch
    {
        BattleStarted e => $"Turn order: {string.Join(", ", e.TurnOrder.Select(id => Name(state, id)))}",
        DiceRolled { Purpose: RollPurpose.Initiative } e => Initiative(state, e),
        DiceRolled { Repeat: true } => null, // an area's one roll again: logged once (Rulebook §4.7)
        DiceRolled { Purpose: RollPurpose.Damage or RollPurpose.CollisionDamage or RollPurpose.OverloadDamage } e =>
            $"  {DiceRollText.Title(e)}: {Dice(e)}",
        RoundStarted e => $"— Round {e.Round} —",
        TurnStarted e => $"{Name(state, e.Unit)}'s turn",
        UnitMoved e => $"{Name(state, e.Unit)} strides ({e.CostSpent} movement)",
        OpportunityAttackMade e => $"{Name(state, e.Attacker)} makes an opportunity attack on {Name(state, e.Target)}",
        ReactionUsed e => Reacted(state, e),
        AttackDeflected e => $"  {Name(state, e.Reactor)} deflects the projectile (+{e.DefenseBonus} Defense, recalculated)",
        AttackMiraged e => $"  {Name(state, e.Reactor)} blurs into a mirage: {Name(state, e.Attacker)}'s attack drops one tier",
        ReactionLost e => $"  {Name(state, e.Unit)} loses its Reaction until its next turn",
        MovementAnchored e => $"  {Name(state, e.Reactor)} anchors {Name(state, e.Target)}: it doesn't move",
        TurnDelayed e => $"  {Name(state, e.Unit)}'s turn moves to the end of the order",
        OrbitLockChanged { Locked: true } e => $"  {Name(state, e.First)} and {Name(state, e.Second)} are locked in orbit",
        OrbitLockChanged e => $"  The orbit lock between {Name(state, e.First)} and {Name(state, e.Second)} ends",
        DamageAbsorbed e => $"  {Name(state, e.Unit)} absorbs {e.Prevented} of {e.Incoming}",
        MovePointsGained e => $"  {Name(state, e.Unit)} gains {e.Points} movement points ({e.MovePointsAfter} left)",
        TokensRestored e => $"  {Name(state, e.Unit)} regains {e.Tokens} action tokens for Strides and weapon attacks ({e.TokensAfter} left)",
        AbilityUsed e => Used(state, e),
        AttackRolled e => e.Total == e.NaturalRoll
            ? $"  d20 {e.NaturalRoll} vs {Defense(state, e)}: {Outcome(e)}"
            : $"  d20 {e.NaturalRoll} {Signed(e.Total - e.NaturalRoll)} = {e.Total} vs {Defense(state, e)}: {Outcome(e)}",
        DamageDealt e => $"  {Name(state, e.Target)} takes {e.Amount}{DamageTypeText(e.Type)}{Adjusted(e)} ({e.HpAfter} HP left)",
        ResourceChanged e => Resource(state, e),
        UnitPushed e => Pushed(state, e),
        LightningJumped e => $"  Lightning jumps from {Name(state, e.From)} to {Name(state, e.To)}",
        UnitTeleported e => $"  {Name(state, e.Unit)} teleports to ({e.To.X}, {e.To.Y})",
        OrbStruck e => $"  {Name(state, e.Caster)}'s Ball Lightning strikes {string.Join(", ", e.Targets.Select(id => Name(state, id)))}",
        ShotRicocheted e => $"  The shot ricochets from {Name(state, e.From)} to {Name(state, e.To)}",
        ConditionApplied e when e.Stacks > 1 || Crpg.Game.Presentation.Units.ConditionBadges.Stacking(e.ConditionId) => $"  {Name(state, e.Unit)}: {e.Name} ×{e.Stacks}",
        ConditionApplied { Turns: 0 } e => $"  {Name(state, e.Unit)} is {e.Name} ({ConditionText(state, e.Unit, e.ConditionId)})",
        ConditionApplied e => $"  {Name(state, e.Unit)} is {e.Name} for {e.Turns} {(e.Turns == 1 ? "turn" : "turns")}"
            + $"{(e.Clock != e.Unit ? $" of {Name(state, e.Clock)}" : "")} ({ConditionText(state, e.Unit, e.ConditionId)})",
        HpSpent e => $"  {Name(state, e.Unit)} casts with {e.Amount} HP ({e.HpAfter} HP left)",
        ConditionRemoved e => $"{Name(state, e.Unit)} is no longer {e.Name}",
        UnitDefeated e => state.GetUnit(e.Unit).IsObject
            ? $"  {Name(state, e.Unit)} is gone"
            : $"{Name(state, e.Unit)} is defeated!",
        UnitDowned e => $"{Name(state, e.Unit)} is down! (Bleeding {e.Bleeding})",
        ExperienceGained e => $"  The party gains {e.Amount} XP",
        LevelReached e => $"{Name(state, e.Unit)} reaches level {e.Level}! Max HP {e.MaxHp}, max Mana {e.MaxMana}.",
        BleedingChanged { FromDamage: true } e => $"  {Name(state, e.Unit)} bleeds from the hit (Bleeding {e.Bleeding})",
        BleedingChanged e => $"{Name(state, e.Unit)} bleeds (Bleeding {e.Bleeding})",
        UnitStabilized e => $"  {Name(state, e.Unit)} is stabilized by {Name(state, e.Helper)}",
        UnitUnconscious e => $"{Name(state, e.Unit)} bleeds out and falls unconscious",
        UnitGotUp e => $"  {Name(state, e.Unit)} gets back up ({e.Hp} HP)",
        ObjectCreated e => $"  {e.Name} rises ({e.Cells.Count} {(e.Cells.Count == 1 ? "cell" : "cells")}, {e.Hp} HP)",
        ObjectMelted e => $"  {Name(state, e.Unit)} melts",
        GroundChanged e => GroundLine(e),
        AreaEffectChanged { Added.Count: > 0 } e => $"  {e.Effect} fills {Cells(e.Added.Count)}",
        AreaEffectChanged e => $"The {e.Effect.ToString().ToLowerInvariant()} clears ({Cells(e.Removed.Count)})",
        ItemEquipped e => e.Slot == EquipmentSlot.Ammunition
            ? $"{Name(state, e.Unit)} loads {ItemName(state, e.Unit, e.ItemId)}"
            : $"{Name(state, e.Unit)} equips {ItemName(state, e.Unit, e.ItemId)}",
        ItemUnequipped e => $"{Name(state, e.Unit)} puts away {ItemName(state, e.Unit, e.ItemId)}",
        ItemConsumed e => e.Slot == EquipmentSlot.Ammunition
            ? $"  {ItemName(state, e.Unit, e.ItemId)} ({e.Remaining} left)"
            : $"  {Name(state, e.Unit)}'s {ItemName(state, e.Unit, e.ItemId)} is gone",
        UnitHealed e => $"  {Name(state, e.Unit)} heals {e.Amount} ({e.HpAfter} HP)",
        ItemUsed e => $"{Name(state, e.Unit)} uses {ItemName(state, e.Unit, e.ItemId)} ({e.Remaining} left)",
        DiceRolled { Purpose: RollPurpose.PoisonDamage } e => $"{Name(state, e.Roller)} suffers the poison: {Dice(e)}",
        DiceRolled { Purpose: RollPurpose.ShockDamage } e => $"{Name(state, e.Roller)} is shocked: {Dice(e)}",
        TurnEnded => null,
        DiceRolled => null, // other rolls: shown by the dice tray; the outcome lines already carry the numbers
        BattleEnded e => e.Winner == Faction.Player ? "Victory!" : "Defeat…",
        ExplorationStarted => "— Exploring —",
        UnitsWalked => null,
        InitiativeRolling => null,
        UnitTurned => null,
        CombatStarted e => $"{Name(state, e.Spotter)} spots {Name(state, e.Seen)}! "
            + $"{string.Join(", ", e.Combatants.Where(id => state.GetUnit(id).Faction != Faction.Player).Select(id => Name(state, id)))} attack",
        CombatJoined e => $"{string.Join(", ", e.Units.Select(id => Name(state, id)))} {(e.Units.Count == 1 ? "joins" : "join")} the fight!",
        CombatEnded => "The fight is over",
        ItemsDropped e => $"  {Name(state, e.Unit)} drops {Stacks(e.Drops.Count)}",
        DropCollected e => $"{Name(state, e.Unit)} takes {e.Drop.Stack.Item.Name}"
            + (e.Drop.Stack.Quantity > 1 ? $" ×{e.Drop.Stack.Quantity}" : "") + $" ({e.Total} now)",
        FieldRest => "Field Rest and Attunement",
        ItemBought e => $"{Name(state, e.Buyer)} buys {e.Item.Name}{(e.Quantity > 1 ? $" ×{e.Quantity}" : "")} for {e.Price} gold ({e.GoldLeft} gold left)",
        PartyArrived => "— The party arrives —",
        SneakChanged e => e.Sneaking ? $"{Name(state, e.Unit)} sneaks" : $"{Name(state, e.Unit)} stops sneaking",
        CheatUsed e => $"[cheat] {Name(state, e.Unit)}: {e.Detail}",
        ItemGiven e => $"{Name(state, e.From)} gives {Name(state, e.To)} {e.Stack.Item.Name}"
            + (e.Stack.Quantity > 1 ? $" ×{e.Stack.Quantity}" : ""),
        GoldGiven e => $"{Name(state, e.From)} gives {Name(state, e.To)} {e.Amount} gold",
        _ => battleEvent.ToString(),
    };

    private static string Cells(int count) => count == 1 ? "1 cell" : $"{count} cells";

    private static string Stacks(int count) => count == 1 ? "1 item" : $"{count} items";

    private static string? GroundLine(GroundChanged e) => (e.State, e.Cause) switch
    {
        (GroundState.Water, GroundChangeCause.ObjectGone) => $"  The ice leaves water ({Cells(e.Added.Count)})",
        (_, GroundChangeCause.ObjectPlaced) => null,
        (GroundState.Water, GroundChangeCause.Evaporate) => $"  The water boils off ({Cells(e.Removed.Count)})",
        (GroundState.Water, GroundChangeCause.Spell) => $"  The water lands ({Cells(e.Added.Count)})",
        (GroundState.Water, GroundChangeCause.Condense) => $"  Water condenses ({Cells(e.Added.Count)})",
        (GroundState.Water, GroundChangeCause.Thaw) => null,
        (GroundState.Ice, GroundChangeCause.Thaw) => $"  The ice thaws ({Cells(e.Removed.Count)})",
        (GroundState.Water, GroundChangeCause.Freeze) => null,
        (GroundState.Ice, GroundChangeCause.Freeze) => $"  The water freezes ({Cells(e.Added.Count)})",
        (GroundState.Burning, GroundChangeCause.Ignite) => $"  The oil catches fire ({Cells(e.Added.Count)})",
        (GroundState.Burning, GroundChangeCause.Expire) => $"The fire burns out ({Cells(e.Removed.Count)})",
        (GroundState.Oil, GroundChangeCause.Ignite) => null,
        (GroundState.Water, GroundChangeCause.Dried) => $"  The water dries ({Cells(e.Removed.Count)})",
        (GroundState.Oil, GroundChangeCause.Oiled) => $"  Oil spreads ({Cells(e.Added.Count)})",
        (_, GroundChangeCause.Transmuted) => e.Added.Count > 0
            ? $"  Transmuted into {e.State.ToString().ToLowerInvariant()} ({Cells(e.Added.Count)})"
            : $"  The {e.State.ToString().ToLowerInvariant()} is transmuted away ({Cells(e.Removed.Count)})",
        _ => e.Added.Count > 0
            ? $"  {e.State} on {Cells(e.Added.Count)}"
            : $"  {e.State} gone from {Cells(e.Removed.Count)}",
    };

    private static string Name(IReadOnlyBattleState state, UnitId id) => state.GetUnit(id).Definition.Name;

    /// <summary>One unit's initiative roll: <c>Initiative · Emberwarden: d20 14 + 3 = 17</c> (<c>d20 9 = 9</c> without Finesse).</summary>
    private static string Initiative(IReadOnlyBattleState state, DiceRolled e) =>
        $"Initiative · {Name(state, e.Roller)}: {Dice(e)}";

    /// <summary>
    /// The faces, grouped by die, with the flat part and the total: <c>d20 14 + 3 = 17</c>, <c>2d6 (3, 4) + 2 = 9</c>,
    /// <c>1d6 (1) - 2 = 1 (minimum)</c> when the minimum damage on hit raised it.
    /// </summary>
    private static string Dice(DiceRolled e)
    {
        var dice = string.Join(" + ", e.Dice.GroupBy(d => d.Sides).Select(g => g.Count() == 1 && e.Dice.Count == 1
            ? $"d{g.Key} {g.First().Value}"
            : $"{g.Count()}d{g.Key} ({string.Join(", ", g.Select(d => d.Value))})"));
        var modifier = e.Modifier == 0 ? "" : $" {Signed(e.Modifier)}";
        var minimum = e.Total > e.Dice.Sum(d => d.Value) + e.Modifier ? " (minimum)" : "";
        return $"{dice}{modifier} = {e.Total}{minimum}";
    }

    /// <summary><c>Vanguard reacts: Deflect (Marauder's shot at Emberwarden)</c>, <c>Colossus reacts: Anchor</c>.</summary>
    private static string Reacted(IReadOnlyBattleState state, ReactionUsed e)
    {
        var spell = state.GetUnit(e.Reactor).Definition.KnownSpells.FirstOrDefault(s => s.Id == e.Ability)?.Name
            ?? e.Ability.Value;
        var about = e.Trigger switch
        {
            ReactionTrigger.ProjectileHit => $" ({Name(state, e.Source)}'s shot at {Name(state, e.Target)})",
            ReactionTrigger.EnteredReach => $" ({Name(state, e.Source)} closes in)",
            ReactionTrigger.ForcedMovement => $" ({Name(state, e.Source)} moving {Name(state, e.Target)})",
            ReactionTrigger.AttackLanded => $" ({Name(state, e.Source)}'s attack)",
            ReactionTrigger.Afflicted => $" ({Name(state, e.Source)}'s hit on {Name(state, e.Target)})",
            _ => "",
        };
        return $"{Name(state, e.Reactor)} reacts: {spell}{about}";
    }

    private static string Used(IReadOnlyBattleState state, AbilityUsed e)
    {
        var user = state.GetUnit(e.User);
        if (user.FindAbility(e.Ability) is not { IsSpell: true } spell)
        {
            return $"{user.Definition.Name} uses {AbilityName(state, e)}";
        }

        // The state is already past the whole command (a pushed target has left e.Target), so no target name here;
        // the following lines name every unit affected.
        return $"{user.Definition.Name} casts {spell.Name}";
    }

    /// <summary>
    /// Spell costs, items, Attunement, Heat and component gains get a line (Rulebook §9 logs); kinetic from walking and
    /// the resets and refills after combat do not.
    /// </summary>
    private static string? Resource(IReadOnlyBattleState state, ResourceChanged e)
    {
        if (e.Cause is not (ResourceChangeCause.Cost or ResourceChangeCause.Item or ResourceChangeCause.Attunement)
            && !(e.Cause == ResourceChangeCause.Gain && e.Pool is not (PoolKind.Kinetic or PoolKind.Mana)))
        {
            return null;
        }

        var amount = Math.Abs(e.Delta);
        var change = e.Pool switch
        {
            PoolKind.Heat => e.Delta < 0 ? $"spends {amount} Heat" : $"gains {amount} Heat ({e.After})",
            PoolKind.Kinetic => e.Delta < 0 ? $"spends {amount} Kinetic" : $"+{amount} Kinetic",
            PoolKind.Catalyst or PoolKind.Solvent or PoolKind.Precipitate =>
                e.Delta < 0 ? $"spends {amount} {e.Pool}" : $"gains {amount} {e.Pool} ({e.After})",
            _ => e.Delta < 0 ? $"spends {amount} Mana" : $"+{amount} Mana",
        };
        return $"  {Name(state, e.Unit)} {change}";
    }

    /// <summary>The condition's description from the rules (events carry only id and name).</summary>
    private static string ConditionText(IReadOnlyBattleState state, UnitId unit, string conditionId) =>
        state.GetUnit(unit).Conditions.FirstOrDefault(c => c.Definition.Id == conditionId)?.Definition.Description
        ?? conditionId;

    private static string Pushed(IReadOnlyBattleState state, UnitPushed e)
    {
        var cells = e.CellsMoved == 1 ? "1 cell" : $"{e.CellsMoved} cells";
        var stop = !e.StoppedEarly ? ""
            : e.BlockedBy is { } other ? $", collides with {Name(state, other)}"
            : ", collides with an obstacle";
        return $"  {Name(state, e.Unit)} is moved {cells}{stop}"; // shove, pull or slide (Rulebook §4.4)
    }

    private static string DamageTypeText(DamageType type) => $" {type.ToString().ToLowerInvariant()}";

    /// <summary>
    /// What a Resistance or Vulnerability did (Rulebook §2.3), e.g. <c> (7 rolled, +3 Chemical Vulnerability)</c> or
    /// <c> (8 rolled, −3 Physical Resistance)</c>; empty when neither applied.
    /// </summary>
    private static string Adjusted(DamageDealt e) => e.Adjusted switch
    {
        > 0 => $" ({e.Amount - e.Adjusted} rolled, +{e.Adjusted} {e.Type} Vulnerability)",
        < 0 => $" ({e.Amount - e.Adjusted} rolled, −{-e.Adjusted} {e.Type} Resistance)",
        _ => "",
    };

    private static string AbilityName(IReadOnlyBattleState state, AbilityUsed e) =>
        state.GetUnit(e.User).FindAbility(e.Ability)?.Name ?? e.Ability.Value;

    private static string ItemName(IReadOnlyBattleState state, UnitId unit, string itemId) =>
        state.GetUnit(unit).Definition.Items.FirstOrDefault(s => s.Id == itemId)?.Item.Name ?? itemId;

    private static string Signed(int value) => value < 0 ? $"- {-value}" : $"+ {value}";

    /// <summary><c>Defense 14 (12 + 2)</c> when modifiers changed it, or <c>Defense 12</c>.</summary>
    private static string Defense(IReadOnlyBattleState state, AttackRolled e)
    {
        var baseDefense = state.GetUnit(e.Target).Defense;
        var change = e.TargetDefense - baseDefense;
        return change == 0 ? $"Defense {e.TargetDefense}"
            : $"Defense {e.TargetDefense} ({baseDefense} {(change > 0 ? "+" : "-")} {Math.Abs(change)})";
    }

    private static string Outcome(AttackRolled e) => e.Outcome switch
    {
        RollOutcome.Critical => "Critical!",
        RollOutcome.Hit => "Hit",
        RollOutcome.Graze => "Graze (half damage, no condition)",
        _ => "Miss",
    };
}
