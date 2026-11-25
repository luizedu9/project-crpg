using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>Player-facing text of a pending reaction for the <see cref="ReactionPrompt"/> (spec §3.9, MAGIC_SPEC §9).</summary>
public static class ReactionText
{
    /// <summary>Who may react to a group: <c>Fighter can react</c>, or <c>Mage and Archer can react</c>.</summary>
    public static string Title(ReactionGroup group, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(state);
        return $"{Names(group.Reactors, state)} can react";
    }

    /// <summary>
    /// What happened, for a group: like <see cref="Trigger(PendingReaction, IReadOnlyBattleState)"/> for its first offer; a
    /// walk leaving several reaches names them all (<c>Goblin is leaving the reach of Fighter and Mage.</c>).
    /// </summary>
    public static string Trigger(ReactionGroup group, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(state);
        var first = group.Offers[0];
        return first.Trigger == ReactionTrigger.OpportunityAttack && group.Reactors.Count > 1
            ? $"{state.GetUnit(first.Source).Definition.Name} is leaving the reach of {Names(group.Reactors, state)}."
            : Trigger(first, state);
    }

    private static string Names(IReadOnlyList<UnitId> ids, IReadOnlyBattleState state)
    {
        var names = ids.Select(id => state.GetUnit(id).Definition.Name).ToList();
        return names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
    }

    /// <summary>Who may react, e.g. <c>Fighter can react</c>.</summary>
    public static string Title(PendingReaction reaction, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(reaction);
        ArgumentNullException.ThrowIfNull(state);
        return $"{state.GetUnit(reaction.Reactor).Definition.Name} can react";
    }

    /// <summary>What happened, e.g. <c>Goblin is leaving Fighter's reach.</c> or <c>Goblin's blow deals 7 to Fighter.</c></summary>
    public static string Trigger(PendingReaction reaction, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(reaction);
        ArgumentNullException.ThrowIfNull(state);
        var source = state.GetUnit(reaction.Source);
        var target = state.GetUnit(reaction.Target);
        var reactor = state.GetUnit(reaction.Reactor).Definition.Name;
        return reaction.Trigger switch
        {
            ReactionTrigger.OpportunityAttack => $"{source.Definition.Name} is leaving {reactor}'s reach.",
            ReactionTrigger.ProjectileAttack => $"{source.Definition.Name} is about to shoot {target.Definition.Name}.",
            ReactionTrigger.ProjectileHit =>
                $"{source.Definition.Name}'s shot hits {target.Definition.Name} " +
                $"({reaction.Amount} vs AC {target.ArmorClassAgainst(Delivery.Ranged)}).",
            ReactionTrigger.MeleeDamage =>
                $"{source.Definition.Name}'s blow deals {reaction.Amount} to {target.Definition.Name}.",
            ReactionTrigger.MeleeHit =>
                $"{source.Definition.Name} hit {target.Definition.Name} in melee ({reaction.Amount}).",
            ReactionTrigger.Heat => $"{source.Definition.Name}'s fire is about to heat {target.Definition.Name}.",
            _ => throw new ArgumentOutOfRangeException(nameof(reaction), reaction.Trigger, "Unknown trigger."),
        };
    }

    /// <summary>
    /// The button that takes the reaction, e.g. <c>Opportunity attack (Slash, 65 %)</c> or
    /// <c>Deflect: 2 kin + 1 mana → the shot misses</c>.
    /// </summary>
    public static string Use(PendingReaction reaction, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(reaction);
        ArgumentNullException.ThrowIfNull(state);
        var reactor = state.GetUnit(reaction.Reactor);
        var ability = reactor.FindAbility(reaction.Ability)
            ?? throw new ArgumentException($"'{reaction.Reactor}' has no ability '{reaction.Ability}'.", nameof(reaction));
        if (ability.Spell is not { } spell)
        {
            var target = state.GetUnit(reaction.Target);
            var chance = AttackResolver.HitChance(
                reactor.AttackBonus, target.ArmorClassAgainst(ability.Delivery), state.Rules);
            return $"Opportunity attack ({ability.Name}, {chance:P0})";
        }

        var effect = spell.Effects.OfType<ReactionEffect>().FirstOrDefault() switch
        {
            AccelerateEffect a => $"+{a.AttackBonus} to hit, +{a.BonusDamage} damage",
            DeflectEffect => "the shot misses",
            AbsorbEffect a => $"−{a.Reduction} damage, gain that much kinetic",
            HeatArrowsEffect h => $"target {h.TargetHeat:+0;-0} heat on a hit, you {spell.CasterThermal:+0;-0}",
            ColdSnapEffect c => $"attacker {c.AttackerDelta:+0;-0} heat, you {spell.CasterThermal:+0;-0}",
            ChargedShotEffect c => $"target becomes {TooltipText.ConditionName(c.ConditionId)} on a hit",
            QuenchEffect => "no heat; the unit becomes Wet",
            _ => ability.Name,
        };
        return $"{ability.Name}: {TooltipText.ForCost(spell.Cost.Plan(reactor, state))} → {effect}";
    }
}
