namespace Crpg.Core.Units;

/// <summary>Attribute numbers (ATTRIBUTES_SPEC §1, §4); part of <c>RulesConfig.Attributes</c>.</summary>
public sealed record AttributeRules
{
    /// <summary>The spec's numbers.</summary>
    public static AttributeRules Default { get; } = new();

    /// <summary>Highest value of one attribute.</summary>
    public int Max { get; init; } = 4;

    /// <summary>Points a unit spreads across its attributes (checked on content).</summary>
    public int Points { get; init; } = 8;

    /// <summary>Attribute points per +1 AC (Might against melee, Finesse against ranged).</summary>
    public int PointsPerArmor { get; init; } = 2;

    /// <summary>Max HP per point of Resilience.</summary>
    public int HpPerResilience { get; init; } = 3;

    /// <summary>Max mana per point of Intellect.</summary>
    public int ManaPerIntellect { get; init; } = 2;

    /// <summary>Thermal range widened on both sides per point of Resilience.</summary>
    public int ThermalPerResilience { get; init; } = 1;

    /// <summary>Max kinetic per point of Might.</summary>
    public int KineticPerMight { get; init; } = 1;

    /// <summary>Intellect points per +1 turn on conditions the unit causes.</summary>
    public int PointsPerConditionTurn { get; init; } = 2;
}
