using Crpg.Core.Dice;
using Crpg.Core.Magic;

namespace Crpg.Core.Items;

/// <summary>
/// Ammunition content (Rulebook §8): fits the Ammunition slot and stacks. Abilities that need
/// <paramref name="AmmoType"/> spend one per use; on a hit, <see cref="BonusDamage"/> joins the damage roll and
/// <paramref name="OnHit"/> applies to the target after the damage (Thermite Arrow: a <see cref="HeatingEffect"/> on a Hit).
/// </summary>
/// <param name="Id">Content id.</param>
/// <param name="Name">UI name.</param>
/// <param name="AmmoType">Kind of ammunition.</param>
/// <param name="OnHit">Effects on the target after a hit's damage; only <see cref="HeatingEffect"/> for now.</param>
public sealed record AmmunitionDefinition(string Id, string Name, AmmoType AmmoType, IReadOnlyList<SpellEffect> OnHit)
    : ItemDefinition(Id, Name, [EquipmentSlot.Ammunition])
{
    /// <summary>
    /// Extra dice added to the damage roll of a hit (Lead Slug <c>1d4</c>): rolled with the ability's dice, twice as
    /// many on a critical, before the user's conditions. Null = none.
    /// </summary>
    public DiceExpression? BonusDamage { get; init; }

    /// <inheritdoc />
    public override ItemCategory Category => ItemCategory.Ammunition;

    /// <inheritdoc />
    public override bool Stackable => true;
}
