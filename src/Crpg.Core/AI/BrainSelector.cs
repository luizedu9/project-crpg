using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>Picks the brain for a unit from its primary (first) ability: ranged attack → ranged brain, otherwise melee.</summary>
public static class BrainSelector
{
    private static readonly IAiBrain Melee = new MeleeBrain();
    private static readonly IAiBrain Ranged = new RangedBrain();

    /// <summary>The brain that should control <paramref name="unit"/>. Brains are stateless and shared.</summary>
    public static IAiBrain For(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return unit.Abilities.FirstOrDefault()?.Kind == AbilityKind.RangedAttack ? Ranged : Melee;
    }
}
