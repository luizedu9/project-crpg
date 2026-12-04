namespace Crpg.Core.Units;

/// <summary>The Elite template's numbers (Rulebook §19); <c>RulesConfig.Elite</c>.</summary>
public sealed record EliteRules
{
    /// <summary>The Rulebook's numbers.</summary>
    public static EliteRules Default { get; } = new();

    /// <summary>Total HP × this / 100, rounded up (250 = × 2.5).</summary>
    public int HpPercent { get; init; } = 250;

    /// <summary>Added to base Defense.</summary>
    public int DefenseBonus { get; init; } = 1;

    /// <summary>Flat bonus to every damage roll (<see cref="UnitDefinition.FlatDamageBonus"/>).</summary>
    public int DamageBonus { get; init; } = 1;

    /// <summary>XP reward × this (an Elite replaces two ordinary enemies, Rulebook §3.4).</summary>
    public int XpMultiplier { get; init; } = 2;

    /// <summary>Put before the creature's name ("Elite Ash-Kin Marauder").</summary>
    public string NamePrefix { get; init; } = "Elite ";

    /// <summary>Added to the creature's content id (<c>ash_kin_marauder_elite</c>).</summary>
    public string IdSuffix { get; init; } = "_elite";
}
