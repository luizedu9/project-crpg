using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>Use one consumable <paramref name="ItemId"/> from the bag on the user (spec §3.12); pays the item's cost.</summary>
public sealed record UseItemCommand(UnitId Unit, string ItemId) : ICommand;
