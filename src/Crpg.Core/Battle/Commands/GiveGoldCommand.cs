using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// A living hero hands <paramref name="Amount"/> of its gold to another living hero (Rulebook §8.1): only while
/// exploring, from anywhere, free.
/// </summary>
public sealed record GiveGoldCommand(UnitId Unit, UnitId Recipient, int Amount) : ICommand;
