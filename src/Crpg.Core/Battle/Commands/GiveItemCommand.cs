using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// A living hero hands <paramref name="Quantity"/> of a bag item to another living hero (Rulebook §8.1): only while
/// exploring, from anywhere, free. Equipped items must be put away first.
/// </summary>
public sealed record GiveItemCommand(UnitId Unit, UnitId Recipient, string ItemId, int Quantity = 1) : ICommand;
