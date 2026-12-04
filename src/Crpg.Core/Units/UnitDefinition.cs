using Crpg.Core.Abilities;
using Crpg.Core.Items;

namespace Crpg.Core.Units;

/// <summary>
/// Immutable unit content (Rulebook §3.2, §8): attributes, base stats,
/// starting items and equipment, innate abilities and known spells.
/// </summary>
/// <param name="Id">Content id (e.g. <c>ash_kin_marauder</c>); several units may share a definition.</param>
/// <param name="Name">UI name.</param>
/// <param name="MaxHp">Base hit points; the unit's max HP adds Resilience.</param>
/// <param name="Defense">Base Defense; conditions and reactions modify it when an attack is resolved.</param>
/// <param name="Stride">Base movement points per Stride token; the unit's Stride adds Finesse.</param>
/// <param name="Attributes">Might, Finesse, Intellect, Resilience (each 0..max).</param>
/// <param name="Items">Starting items with quantities (ids unique), equipped ones included.</param>
/// <param name="InnateAbilities">Abilities not tied to a weapon (e.g. a Crag Hound's bite); always usable.</param>
/// <param name="Equipment">
/// Starting equipment (slot → item id from <paramref name="Items"/>); null = the first weapon in the right hand and the
/// first ammunition in the Ammunition slot.
/// </param>
/// <param name="MaxMana">Base mana (Rulebook §9.3); the unit's max mana adds Intellect. Starts full.</param>
/// <param name="Spells">Known spells (<see cref="AbilitySource.Spell"/>), usable regardless of the weapon in hand.</param>
public sealed record UnitDefinition(
    string Id,
    string Name,
    int MaxHp,
    int Defense,
    int Stride,
    Attributes Attributes,
    IReadOnlyList<ItemStack> Items,
    IReadOnlyList<AbilityDefinition> InnateAbilities,
    IReadOnlyDictionary<EquipmentSlot, string>? Equipment = null,
    int MaxMana = 0,
    IReadOnlyList<AbilityDefinition>? Spells = null)
{
    /// <summary>
    /// Set for objects (a Cryo Barrier, Rulebook §12.4): no turns, no side, attacks on it always hit, it may span
    /// several cells and it melts when warm. Null for creatures.
    /// </summary>
    public BattleObject? BattleObject { get; init; }

    /// <summary>
    /// Resistance (positive) or Vulnerability (negative) per damage type (Rulebook §2.3): taken off incoming damage of that
    /// type after the outcome, never below 0. Empty = none.
    /// </summary>
    public IReadOnlyDictionary<DamageType, int> Resistances { get; init; } = new Dictionary<DamageType, int>();

    /// <summary>
    /// Rubble Immunity (Rulebook §4.9, an unlockable passive): rubble costs this unit no extra movement. Nobody starts
    /// with it yet (advancement isn't covered, Rulebook §20).
    /// </summary>
    public bool RubbleImmunity { get; init; }

    /// <summary>
    /// Never acts (the Training Construct, Rulebook §19): no unarmed Strike, so no Opportunity Attacks; it only takes hits.
    /// </summary>
    public bool NeverActs { get; init; }

    /// <summary>Flat bonus added to every damage roll that adds Might (an Elite's +1, Rulebook §19); 0 by default.</summary>
    public int FlatDamageBonus { get; init; }

    /// <summary>Gold carried at the start (Rulebook §8.7; every hero starts with 50); 0 by default.</summary>
    public int Gold { get; init; }

    /// <summary>
    /// XP every hero gains when this enemy is defeated (Rulebook §3.4); 0 = none (heroes, neutrals, objects).
    /// </summary>
    public int XpReward { get; init; }

    /// <summary>
    /// What this unit sells when it is a vendor (Rulebook §8.7): a neutral character with offers. Empty = not a vendor.
    /// </summary>
    public IReadOnlyList<ShopOffer> Shop { get; init; } = [];

    /// <summary>What a vendor says when the party talks to it (UI text, no rule); empty = a default line.</summary>
    public string Greeting { get; init; } = "";

    /// <summary>True for objects (<see cref="BattleObject"/> set).</summary>
    public bool IsObject => BattleObject is not null;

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
