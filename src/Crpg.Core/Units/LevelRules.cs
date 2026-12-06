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

    /// <summary>Maximum HP gained at each level after the first (Rulebook §3.4).</summary>
    public int HpPerLevel { get; init; } = 3;

    /// <summary>Maximum Mana gained at each level after the first (Rulebook §3.4).</summary>
    public int ManaPerLevel { get; init; } = 1;

    /// <summary>
    /// The hero level that teaches each spell tier (Rulebook §9.1), Tier I first: I 1, II 2, III 3, IV 5, V 6, A‑I 7,
    /// A‑II 9, A‑III 11 (tiers 1–8).
    /// </summary>
    public IReadOnlyList<int> TierLevels { get; init; } = [1, 2, 3, 5, 6, 7, 9, 11];

    /// <summary>The highest spell tier a hero of <paramref name="level"/> knows (0 below every tier's level).</summary>
    public int HighestTier(int level) => TierLevels.Count(l => l <= level);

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
