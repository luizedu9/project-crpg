using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Caster brain (PROJECT_SPEC §4.8) for units that fight with spells:
/// 1. No token left → end turn.
/// 2. The best cast worth more than 0 (<see cref="AiScoring.BestCast"/>: expected value per token over every scorable
///    spell and target, allies' harm counted against it) → cast it.
/// 3. No affordable enemy-targeted single-target spell → walk to water when a water spell lacks only that, else
///    <see cref="MeleeBrain"/>.
/// 4. Otherwise move to the cheapest cell to cast one from (<see cref="AiTactics.MoveToFire"/>), else to water, else Draw
///    Water under an enemy, else end turn.
/// </summary>
public sealed class CasterBrain : IAiBrain
{
    private static readonly MeleeBrain Fallback = new();

    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Self;
        if (self.Resources.Tokens < 1)
        {
            return new EndTurnCommand(self.Id);
        }

        var affordable = AiScoring.AffordableSpells(context.State, self);
        if (AiScoring.BestCast(context, self, affordable) is { } cast)
        {
            return cast.Command;
        }

        var offensive = affordable.Where(s => s.TargetRule == TargetRule.Enemy && s.Spell!.Area is null).ToList();
        if (offensive.Count == 0)
        {
            return FlowTactics.MoveToWater(context, self) ?? Fallback.ChooseNext(context);
        }

        return AiTactics.MoveToFire(context, self, offensive)
            ?? FlowTactics.MoveToWater(context, self)
            ?? FlowTactics.DrawWaterUnderEnemy(context, self)
            ?? new EndTurnCommand(self.Id);
    }

    /// <summary>
    /// Known spells that make a unit a caster (<see cref="BrainSelector"/>): enemy-targeted or area spells with a damage or
    /// thermal effect, area slides, and Thermal Transfer.
    /// </summary>
    internal static IEnumerable<AbilityDefinition> OffensiveSpells(Unit self) =>
        self.Abilities.Where(a => a.Spell is { } spell
            && (((a.TargetRule == TargetRule.Enemy || spell.Area is not null)
                    && spell.Effects.Any(e => e is DamageEffect or ThermalEffect))
                || (spell.Area is not null && spell.Effects.Any(e => e is SlideEffect))
                || spell.Effects.Any(e => e is ThermalTransferEffect)));
}
