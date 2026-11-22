using Crpg.Core.Abilities;

namespace Crpg.Core.Units;

/// <summary>
/// Immutable unit content (spec §3.2, §3.12, MAGIC_SPEC §3, ATTRIBUTES_SPEC): attributes, base stats, carried weapons
/// (one starts in hand), innate abilities, known spells and mass.
/// </summary>
/// <param name="Id">Content id (e.g. <c>goblin</c>); several units may share a definition.</param>
/// <param name="Name">UI name.</param>
/// <param name="MaxHp">Base hit points; the unit's max HP adds Resilience.</param>
/// <param name="ArmorClass">Base armor class; Might (melee) or Finesse (ranged) is added when an attack is resolved.</param>
/// <param name="Speed">Movement points per turn.</param>
/// <param name="Attributes">Might, Finesse, Intellect, Resilience (each 0..max).</param>
/// <param name="Weapons">Starting inventory (weapon ids unique).</param>
/// <param name="InnateAbilities">Abilities not tied to a weapon (e.g. a wolf's bite); always usable.</param>
/// <param name="StartingWeaponId">Weapon equipped at battle start; null = the first weapon (or unarmed if none).</param>
/// <param name="Mass">How hard the unit is to move (kinetic spells); positive.</param>
/// <param name="MaxMana">Base mana (MAGIC_SPEC §3.2); the unit's max mana adds Intellect. Starts full.</param>
/// <param name="Spells">Known spells (<see cref="AbilitySource.Spell"/>), usable regardless of the weapon in hand.</param>
public sealed record UnitDefinition(
    string Id,
    string Name,
    int MaxHp,
    int ArmorClass,
    int Speed,
    Attributes Attributes,
    IReadOnlyList<WeaponDefinition> Weapons,
    IReadOnlyList<AbilityDefinition> InnateAbilities,
    string? StartingWeaponId = null,
    int Mass = 1,
    int MaxMana = 0,
    IReadOnlyList<AbilityDefinition>? Spells = null)
{
    /// <summary>Known spells (empty when none).</summary>
    public IReadOnlyList<AbilityDefinition> KnownSpells => Spells ?? [];

    /// <summary>Every ability the unit could ever use: all carried weapons' abilities, innate ones, then spells.</summary>
    public IReadOnlyList<AbilityDefinition> AllAbilities =>
        Weapons.SelectMany(w => w.Abilities).Concat(InnateAbilities).Concat(KnownSpells).ToList();

    /// <summary>The weapon equipped at battle start, or null (unarmed).</summary>
    public WeaponDefinition? StartingWeapon => StartingWeaponId is null
        ? Weapons.FirstOrDefault()
        : Weapons.FirstOrDefault(w => w.Id == StartingWeaponId);
}
