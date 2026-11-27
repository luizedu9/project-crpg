using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Arc Discharge (Rulebook §14) jumped from <paramref name="From"/> to <paramref name="To"/>, a Charged or Wet enemy; its
/// own roll follows.
/// </summary>
public sealed record LightningJumped(UnitId From, UnitId To) : IBattleEvent;
