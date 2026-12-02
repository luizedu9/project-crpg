using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// A living hero buys one <paramref name="ItemId"/> from the vendor <paramref name="Vendor"/> (Rulebook §8.7): it pays the
/// price from its own gold and the item goes to its bag. Only while exploring, from anywhere; the vendor's stock drops by
/// one.
/// </summary>
public sealed record BuyItemCommand(UnitId Unit, UnitId Vendor, string ItemId) : ICommand;
