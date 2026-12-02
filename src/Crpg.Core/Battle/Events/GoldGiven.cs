using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="From"/> handed <paramref name="Amount"/> gold to <paramref name="To"/> (Rulebook §8.1); they hold
/// <paramref name="FromGold"/> and <paramref name="ToGold"/> now.
/// </summary>
public sealed record GoldGiven(UnitId From, UnitId To, int Amount, int FromGold, int ToGold) : IBattleEvent;
