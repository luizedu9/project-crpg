using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// The definition of a raised wall object (Solidify's Stone Walls, Rulebook §17; rebuilt from a saved game too).
/// </summary>
internal static class WallRaiser
{
    /// <summary>
    /// The definition of a raised wall object (also rebuilt from a saved game, PROJECT_SPEC §4.11): no attributes, no
    /// Defense, no items.
    /// </summary>
    internal static UnitDefinition ObjectDefinition(string id, string name, int maxHp, BattleObject battleObject) =>
        new(id, name, maxHp, Defense: 0, Stride: 0, default, [], []) { BattleObject = battleObject };
}
