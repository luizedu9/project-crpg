namespace Crpg.Core.Units;

/// <summary>Experience and levels (Rulebook §3.4); <c>RulesConfig.Levels</c>.</summary>
public sealed record LevelRules
{
    /// <summary>The Rulebook's numbers.</summary>
    public static LevelRules Default { get; } = new();

    /// <summary>
    /// The total XP needed to reach each level, level 1 first (always 0); its length is the highest level (12).
    /// </summary>
    public IReadOnlyList<int> Thresholds { get; init; } =
        [0, 300, 900, 2700, 6500, 14000, 23000, 34000, 48000, 64000, 85000, 100000];

    /// <summary>The highest level.</summary>
    public int MaxLevel => Thresholds.Count;

    /// <summary>The level a character with <paramref name="xp"/> total XP has (1 … <see cref="MaxLevel"/>).</summary>
    public int LevelFor(int xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= Thresholds[level])
        {
            level++;
        }

        return level;
    }

    /// <summary>The total XP needed to reach the level after <paramref name="level"/>; null at the highest level.</summary>
    public int? XpForNextLevel(int level) => level < MaxLevel ? Thresholds[level] : null;
}
