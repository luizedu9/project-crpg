using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// Picks the brain for a unit from its starting weapon's first ability (or its first innate ability when it starts
/// unarmed): ranged attack → ranged brain, otherwise melee. A unit with neither but with offensive spells (Arcwright,
/// Ash-Kin Pyromancer) gets the caster brain. A unit with no ability at all (a Training Construct) gets the idle brain. Fixed per unit, so swapping weapons mid-battle doesn't
/// change who the unit is. Melee, ranged and caster brains are wrapped in <see cref="ConsumableBrain"/>: they use
/// salves and shards first when nothing would be wasted; a hero's brain is then wrapped in <see cref="AidBrain"/>: it helps
/// Downed allies first (Rulebook §3.3).
/// </summary>
public static class BrainSelector
{
    private static readonly IAiBrain Melee = new ConsumableBrain(new MeleeBrain());
    private static readonly IAiBrain Ranged = new ConsumableBrain(new RangedBrain());
    private static readonly IAiBrain Caster = new ConsumableBrain(new CasterBrain());
    private static readonly IAiBrain Idle = new IdleBrain();
    private static readonly Dictionary<IAiBrain, IAiBrain> AidFirst = new()
    {
        [Melee] = new AidBrain(Melee),
        [Ranged] = new AidBrain(Ranged),
        [Caster] = new AidBrain(Caster),
    };

    /// <summary>The brain that should control <paramref name="unit"/>. Brains are stateless and shared.</summary>
    public static IAiBrain For(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        var definition = unit.Definition;
        if (definition.AllAbilities.Count == 0)
        {
            return Idle;
        }

        var primary = definition.StartingWeapon?.Abilities.FirstOrDefault() ?? definition.InnateAbilities.FirstOrDefault();
        var brain = primary is null && CasterBrain.OffensiveSpells(unit).Any() ? Caster
            : primary?.Delivery == Delivery.Ranged ? Ranged
            : Melee;
        return unit.IsHero ? AidFirst[brain] : brain;
    }
}
