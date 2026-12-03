using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// Use one consumable <paramref name="ItemId"/> from the bag (Rulebook §8); pays the item's cost. Applies to the user,
/// except a Rousing Draught, which needs an Unconscious party member as <paramref name="Target"/> (Rulebook §3.3).
/// </summary>
public sealed record UseItemCommand(UnitId Unit, string ItemId, UnitId? Target = null) : ICommand;
