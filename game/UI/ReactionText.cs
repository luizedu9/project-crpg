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
    /// The timing window of a trigger (Rulebook §6.1, §6.2): <c>Opportunity attack</c>; <c>Before the roll</c> (Accelerate
    /// Shot, Bulwark, Repel); <c>Before effects</c> (the outcome is known; Deflect, Mirage, Absorb Impact, Cryo Snap,
    /// Quench, Neutralize, Anchor).
    /// </summary>
    public static string Window(ReactionTrigger trigger) => trigger switch
    {
        ReactionTrigger.OpportunityAttack => "Opportunity attack",
        ReactionTrigger.ProjectileAttack or ReactionTrigger.MeleeAttack or ReactionTrigger.RangedAttack => "Before the roll",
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
            ReactionTrigger.ProjectileAttack => $"{source.Definition.Name} is about to shoot {target.Definition.Name}.",
            ReactionTrigger.ProjectileHit =>
                $"{source.Definition.Name}'s shot would land on {target.Definition.Name} " +
                $"({reaction.Amount} vs Defense {target.CurrentDefense()}).",
            ReactionTrigger.MeleeDamage =>
                $"{source.Definition.Name}'s blow is about to deal {reaction.Amount} to {target.Definition.Name}.",
            ReactionTrigger.MeleeHit =>
                $"{source.Definition.Name}'s melee attack would land on {target.Definition.Name} ({reaction.Amount} damage).",
            ReactionTrigger.Heat => $"{source.Definition.Name}'s fire is about to heat {target.Definition.Name}.",
            ReactionTrigger.MeleeAttack => $"{source.Definition.Name} is about to attack {target.Definition.Name} in melee.",
            ReactionTrigger.RangedAttack => $"{source.Definition.Name} is about to attack {target.Definition.Name} at range.",
            ReactionTrigger.ForcedMovement => $"{source.Definition.Name} is about to move {target.Definition.Name}.",
            ReactionTrigger.AttackLanded =>
                $"{source.Definition.Name}'s attack would land on {target.Definition.Name} ({reaction.Amount}).",
            ReactionTrigger.Condition =>
                $"{source.Definition.Name}'s acid or poison is about to afflict {target.Definition.Name}.",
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
            AccelerateEffect a => $"+{a.AttackBonus} to hit, +{a.BonusDamage} damage",
            DeflectEffect d => $"+{d.DefenseBonus} Defense against it, recalculated (a natural 20 becomes a Hit)",
            AbsorbEffect a => $"−{a.Reduction} damage, gain the Kinetic absorbed",
            CryoSnapEffect c => $"attacker thermal {c.AttackerDelta:+0;-0}, yours {spell.CasterThermal:+0;-0}",
            RepelEffect r => $"the attack is lost; the attacker slides {r.Cells} away",
            QuenchEffect => "no heat; the unit becomes Wet",
            BulwarkEffect b => $"+{b.DefenseBonus} Defense against it",
            CryoShellEffect c => $"+{c.DefenseBonus} Defense against it, recalculated",
            AnchorEffect => "it doesn't move",
            MirageEffect => "the attack drops one tier",
            NeutralizeEffect => "no Corroded or Poisoned (the damage still applies)",
            _ => ability.Name,
        };
        return $"{ability.Name}: {TooltipText.ForCost(spell.Cost.Plan(reactor, state))} → {effect}";
    }
}
