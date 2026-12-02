using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="From"/> handed <paramref name="Stack"/> to <paramref name="To"/> (Rulebook §8.1); the recipient holds
/// <paramref name="Total"/> of that item now.
/// </summary>
public sealed record ItemGiven(UnitId From, UnitId To, ItemStack Stack, int Total) : IBattleEvent;
