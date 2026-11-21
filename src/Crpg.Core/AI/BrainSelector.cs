using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Picks the brain for a unit from its starting weapon's first ability (or its first innate ability when it starts
/// unarmed): ranged attack → ranged brain, otherwise melee. Fixed per unit, so swapping weapons mid-battle doesn't
/// change who the unit is.
/// </summary>
public static class BrainSelector
{
    private static readonly IAiBrain Melee = new MeleeBrain();
    private static readonly IAiBrain Ranged = new RangedBrain();

    /// <summary>The brain that should control <paramref name="unit"/>. Brains are stateless and shared.</summary>
    public static IAiBrain For(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var definition = unit.Definition;
        var primary = definition.StartingWeapon?.Abilities.FirstOrDefault() ?? definition.InnateAbilities.FirstOrDefault();
        return primary?.Kind == AbilityKind.RangedAttack ? Ranged : Melee;
    }
}
