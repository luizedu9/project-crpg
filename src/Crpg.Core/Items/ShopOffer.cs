namespace Crpg.Core.Items;

/// <summary>
/// One item a vendor sells (Rulebook §8.7): <paramref name="Price"/> in gold for one purchase of
/// <paramref name="Quantity"/> (a bundle: ammunition comes by the 10 or 5), and how many purchases it has at the start
/// (<paramref name="Stock"/>; at least 1).
/// </summary>
public sealed record ShopOffer(ItemDefinition Item, int Price, int Stock, int Quantity = 1)
{
    /// <summary>The item's id.</summary>
    public string Id => Item.Id;
}
