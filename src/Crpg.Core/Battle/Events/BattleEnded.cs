using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>Only <paramref name="Winner"/> has living units left; no further commands are accepted.</summary>
public sealed record BattleEnded(Faction Winner) : IBattleEvent;
