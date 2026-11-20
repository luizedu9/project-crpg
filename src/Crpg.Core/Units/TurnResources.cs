namespace Crpg.Core.Units;

/// <summary>Per-turn resources (spec §3.9): movement pool, actions, and diagonal parity for the 1-2-1-2 rule.</summary>
public readonly record struct TurnResources(int MovePoints, int Actions, int DiagonalParity)
{
    /// <summary>No resources (outside the unit's turn).</summary>
    public static TurnResources None => default;

    /// <summary>Fresh resources at turn start: full movement, <paramref name="actions"/> actions, parity 0.</summary>
    public static TurnResources ForTurnStart(int speed, int actions) => new(speed, actions, DiagonalParity: 0);
}
