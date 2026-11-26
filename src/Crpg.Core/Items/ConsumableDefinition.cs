namespace Crpg.Core.Items;

/// <summary>
/// Consumable content (Rulebook §8): carried in the bag (fits no slot), stacks, and is used up from there with
/// <c>UseItemCommand</c> — one per use, paying <see cref="Cost"/> and applying <paramref name="Effects"/> to the user.
/// </summary>
/// <param name="Id">Content id.</param>
/// <param name="Name">UI name.</param>
/// <param name="Effects">Effects on the user, in order; at least one.</param>
public sealed record ConsumableDefinition(string Id, string Name, IReadOnlyList<ConsumableEffect> Effects)
    : ItemDefinition(Id, Name, [])
{
    /// <summary>What a use takes from the turn; free by default.</summary>
    public ItemUseCost Cost { get; init; } = ItemUseCost.Free;

    /// <inheritdoc />
    public override ItemCategory Category => ItemCategory.Consumable;

    /// <inheritdoc />
    public override bool Stackable => true;
}
