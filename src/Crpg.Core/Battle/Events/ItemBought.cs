using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Buyer"/> bought <paramref name="Quantity"/> <paramref name="Item"/> (one offer, a bundle for
/// ammunition) from <paramref name="Vendor"/> for <paramref name="Price"/> gold (Rulebook §8.7): it has
/// <paramref name="GoldLeft"/> gold and <paramref name="Total"/> of the item now; the vendor has
/// <paramref name="StockLeft"/> left.
/// </summary>
public sealed record ItemBought(
    UnitId Buyer,
    UnitId Vendor,
    ItemDefinition Item,
    int Price,
    int GoldLeft,
    int Total,
    int StockLeft,
    int Quantity = 1) : IBattleEvent;
