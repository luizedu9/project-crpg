namespace Crpg.Core.Items;

/// <summary>What using a consumable takes from the unit's turn in combat (Rulebook §8.4): action tokens.</summary>
/// <param name="Tokens">Action tokens spent.</param>
public sealed record ItemUseCost(int Tokens = 0)
{
    /// <summary>Costs nothing.</summary>
    public static ItemUseCost Free { get; } = new();
}
