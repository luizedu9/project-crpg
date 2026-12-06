using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>Player-facing text of a pending reaction for the <see cref="ReactionPrompt"/> (Rulebook §6.1, PROJECT_SPEC §5).</summary>
public static class ReactionText
{
    /// <summary>
    /// Who may react to a group, after its timing window: <c>Before the roll · Vanguard can react</c>, or
    /// <c>Before effects · Arcwright and Emberwarden can react</c>.
    /// </summary>
    public static string Title(ReactionGroup group, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(state);
        return $"{Window(group.Offers[0].Trigger)} · {Names(group.Reactors, state)} can react";
    }

    /// <summary>
    /// The timing window of a trigger (Rulebook §6.1, §6.2): <c>Opportunity attack</c>; <c>Before the roll</c> (Jolt);
    /// <c>Before effects</c> (the outcome is known; Deflect, Mirage, Quench, Anchor, Equivalence); <c>After effects</c>
    /// (the attack or spell has resolved; Cryo Snap, Reactive Salve).
    /// </summary>
    public static string Window(ReactionTrigger trigger) => trigger switch
    {
        ReactionTrigger.OpportunityAttack => "Opportunity attack",
        ReactionTrigger.MeleeAttack => "Before the roll",
        ReactionTrigger.MeleeHit or ReactionTrigger.AllyHurt => "After effects",
        _ => "Before effects",
    };

    /// <summary>
    /// What the window means for the choice: <c>The d20 hasn't been rolled yet.</c> / <c>The outcome is known; nothing
    /// has applied yet.</c>; empty for an opportunity attack.
    /// </summary>
    public static string WindowHint(ReactionTrigger trigger) => Window(trigger) switch
    {
        "Before the roll" => "The d20 hasn't been rolled yet.",
        "Before effects" => "The outcome is known; no damage, condition or movement has applied yet.",
        "After effects" => "The attack has resolved: its damage and effects have applied.",
        _ => "",
    };

    /// <summary>
    /// What happened, for a group: like <see cref="Trigger(PendingReaction, IReadOnlyBattleState)"/> for its first offer; a
    /// walk leaving several reaches names them all (<c>Ash-Kin Marauder is leaving the reach of Vanguard and Arcwright.</c>).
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

    /// <summary>Who may react, after the window, e.g. <c>Before effects · Vanguard can react</c>.</summary>
    public static string Title(PendingReaction reaction, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(reaction);
        ArgumentNullException.ThrowIfNull(state);
        return $"{Window(reaction.Trigger)} · {state.GetUnit(reaction.Reactor).Definition.Name} can react";
    }

    /// <summary>What happened, e.g. <c>Ash-Kin Marauder is leaving Vanguard's reach.</c> or <c>Ash-Kin Marauder's blow deals 7 to Vanguard.</c></summary>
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
            ReactionTrigger.ProjectileHit =>
                $"{source.Definition.Name}'s shot would land on {target.Definition.Name} " +
                $"({reaction.Amount} vs Defense {target.CurrentDefense()}).",
            ReactionTrigger.MeleeHit =>
                $"{source.Definition.Name}'s melee attack hit {target.Definition.Name} ({reaction.Amount} damage).",
            ReactionTrigger.Heat => $"{source.Definition.Name}'s fire is about to heat {target.Definition.Name}.",
            ReactionTrigger.MeleeAttack => $"{source.Definition.Name} is about to attack {target.Definition.Name} in melee.",
            ReactionTrigger.ForcedMovement => $"{source.Definition.Name} is about to move {target.Definition.Name}.",
            ReactionTrigger.AttackLanded =>
                $"{source.Definition.Name}'s attack would land on {target.Definition.Name} ({reaction.Amount}).",
            ReactionTrigger.AllyHurt =>
                $"{source.Definition.Name} has just hurt {target.Definition.Name} ({reaction.Amount}).",
            ReactionTrigger.Afflicted =>
                $"{source.Definition.Name}'s hit is about to afflict {target.Definition.Name}.",
            _ => throw new ArgumentOutOfRangeException(nameof(reaction), reaction.Trigger, "Unknown trigger."),
        };
    }

    /// <summary>
    /// The button that takes the reaction, e.g. <c>Opportunity attack (Slash, 65 %)</c> or
    /// <c>Deflect: 1 Mana + 2 Kinetic → +4 Defense against it, recalculated (a natural 20 becomes a Hit)</c>.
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
            var bonus = reactor.AttackBonusFor(ability);
            var defense = target.CurrentDefense();
            var chance = AttackResolver.HitChance(bonus, defense, state.Rules);
            var graze = AttackResolver.GrazeChance(bonus, defense, state.Rules);
            return $"Opportunity attack ({ability.Name}, hit {chance:P0} · graze {graze:P0})";
        }

        var effect = spell.Effects.OfType<ReactionEffect>().FirstOrDefault() switch
        {
            DeflectEffect d => $"+{d.DefenseBonus} Defense against it, recalculated (a natural 20 becomes a Hit)",
            CryoSnapEffect c => $"a chilling effect on the attacker; you gain {c.Heat} Heat",
            JoltEffect j => $"the attack is lost; the attacker takes {j.Damage} + Might Electric",
            QuenchEffect => "no heating effect for you and your allies in range; each becomes Wet",
            AnchorEffect => "it doesn't move",
            MirageEffect => "the attack drops one tier (against an area spell, for you and your allies in range too)",
            EquivalenceEffect e => $"for the rest of it, the attacker takes the conditions, heat and cold meant for you and "
                + $"your allies within {e.Reach}, and half of the damage",
            _ => ability.Name,
        };
        return $"{ability.Name}: {TooltipText.ForCost(spell.Cost.Plan(reactor, state))} → {effect}";
    }
}
