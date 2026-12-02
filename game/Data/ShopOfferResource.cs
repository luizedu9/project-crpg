using Godot;

namespace Crpg.Game.Data;

/// <summary>One item a vendor sells (Rulebook §8.7): the item, its price in gold and how many the vendor starts with.</summary>
[GlobalClass]
public partial class ShopOfferResource : Resource
{
    /// <summary>The item sold.</summary>
    [Export] public ItemResource? Item { get; set; }

    /// <summary>Price of one, in gold.</summary>
    [Export] public int Price { get; set; } = 10;

    /// <summary>How many the vendor has at the start (at least 1).</summary>
    [Export] public int Stock { get; set; } = 1;
}
