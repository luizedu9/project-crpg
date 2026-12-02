namespace Crpg.Core.Items;

/// <summary>
/// One item a vendor sells (Rulebook §8.7): <paramref name="Price"/> in gold for one, and how many it has at the start
/// (<paramref name="Stock"/>; at least 1).
/// </summary>
public sealed record ShopOffer(ItemDefinition Item, int Price, int Stock)
{
    /// <summary>The item's id.</summary>
    public string Id => Item.Id;
}
