using Crpg.Core.Abilities;
using Crpg.Core.Items;

namespace Crpg.Core.Units;

/// <summary>
/// Immutable unit content (spec §3.2, MAGIC_SPEC §3, spec §3.12): attributes, base stats,
/// starting items and equipment, innate abilities, known spells and mass.
/// </summary>
/// <param name="Id">Content id (e.g. <c>goblin</c>); several units may share a definition.</param>
/// <param name="Name">UI name.</param>
/// <param name="MaxHp">Base hit points; the unit's max HP adds Resilience.</param>
/// <param name="ArmorClass">Base armor class; Might (melee) or Finesse (ranged) is added when an attack is resolved.</param>
/// <param name="Speed">Movement points per turn.</param>
/// <param name="Attributes">Might, Finesse, Intellect, Resilience (each 0..max).</param>
/// <param name="Items">Starting items with quantities (ids unique), equipped ones included.</param>
/// <param name="InnateAbilities">Abilities not tied to a weapon (e.g. a wolf's bite); always usable.</param>
/// <param name="Equipment">
/// Starting equipment (slot → item id from <paramref name="Items"/>); null = the first weapon in the right hand and the
/// first ammunition in the Ammunition slot.
/// </param>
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
    IReadOnlyList<ItemStack> Items,
    IReadOnlyList<AbilityDefinition> InnateAbilities,
    IReadOnlyDictionary<EquipmentSlot, string>? Equipment = null,
    int Mass = 1,
    int MaxMana = 0,
    IReadOnlyList<AbilityDefinition>? Spells = null)
{
    /// <summary>
    /// Set for ambient objects (an Ice Wall, MAGIC_SPEC §7.5): no turns, no side, attacks on it always hit, it may span
    /// several cells and it melts when warm. Null for creatures.
    /// </summary>
    public AmbientObject? Ambient { get; init; }

    /// <summary>True for ambient objects (<see cref="Ambient"/> set).</summary>
    public bool IsObject => Ambient is not null;

    /// <summary>Known spells (empty when none).</summary>
    public IReadOnlyList<AbilityDefinition> KnownSpells => Spells ?? [];

    /// <summary>Every weapon among the starting items, in order.</summary>
    public IReadOnlyList<WeaponDefinition> Weapons => Items.Select(s => s.Item).OfType<WeaponDefinition>().ToList();

    /// <summary>Every ability the unit could ever use: all carried weapons' abilities, innate ones, then spells.</summary>
    public IReadOnlyList<AbilityDefinition> AllAbilities =>
        Weapons.SelectMany(w => w.Abilities).Concat(InnateAbilities).Concat(KnownSpells).ToList();

    /// <summary>The starting equipment: <see cref="Equipment"/>, or the default described there.</summary>
    public IReadOnlyDictionary<EquipmentSlot, string> StartingEquipment
    {
        get
        {
            if (Equipment is not null)
            {
                return Equipment;
            }

            var equipment = new Dictionary<EquipmentSlot, string>();
            if (Weapons.FirstOrDefault() is { } weapon)
            {
                equipment[EquipmentSlot.RightHand] = weapon.Id;
            }

            if (Items.Select(s => s.Item).OfType<AmmunitionDefinition>().FirstOrDefault() is { } ammo)
            {
                equipment[EquipmentSlot.Ammunition] = ammo.Id;
            }

            return equipment;
        }
    }

    /// <summary>The weapon in the right hand at battle start, or null (unarmed).</summary>
    public WeaponDefinition? StartingWeapon =>
        StartingEquipment.TryGetValue(EquipmentSlot.RightHand, out var id)
            ? Weapons.FirstOrDefault(w => w.Id == id)
            : null;

    /// <summary>Convenience: each item once, quantity 1 (e.g. a list of weapons).</summary>
    public static IReadOnlyList<ItemStack> Carry(params ItemDefinition[] items) =>
        items.Select(i => new ItemStack(i)).ToList();
}
