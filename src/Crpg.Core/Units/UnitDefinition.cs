using Crpg.Core.Abilities;

namespace Crpg.Core.Units;

/// <summary>Immutable unit content (spec §3.2). Abilities come from weapons plus innate abilities.</summary>
/// <param name="Id">Content id (e.g. <c>goblin</c>); several units may share a definition.</param>
/// <param name="Name">UI name.</param>
/// <param name="MaxHp">Hit points at battle start.</param>
/// <param name="ArmorClass">Target number for attacks.</param>
/// <param name="Speed">Movement points per turn.</param>
/// <param name="InitiativeBonus">Added to the initiative d20.</param>
/// <param name="Weapons">Carried weapons; each grants its abilities.</param>
/// <param name="InnateAbilities">Abilities not tied to a weapon (e.g. a wolf's bite).</param>
public sealed record UnitDefinition(
    string Id,
    string Name,
    int MaxHp,
    int ArmorClass,
    int Speed,
    int InitiativeBonus,
    IReadOnlyList<WeaponDefinition> Weapons,
    IReadOnlyList<AbilityDefinition> InnateAbilities)
{
    /// <summary>Weapon abilities in weapon order, then innate abilities.</summary>
    public IReadOnlyList<AbilityDefinition> Abilities =>
        Weapons.SelectMany(w => w.Abilities).Concat(InnateAbilities).ToList();
}
