namespace Crpg.Core.Items;

/// <summary>
/// What using a consumable takes from the unit's turn (spec §3.12). Free by default; content may make an item cost the
/// Action or movement points.
/// </summary>
/// <param name="Actions">Actions spent (0 or 1).</param>
/// <param name="MovePoints">Movement points spent.</param>
public sealed record ItemUseCost(int Actions = 0, int MovePoints = 0)
{
    /// <summary>Costs nothing.</summary>
    public static ItemUseCost Free { get; } = new();
}
