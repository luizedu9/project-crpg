namespace Crpg.Core.Units;

/// <summary>Attribute numbers (Rulebook §3, PROJECT_SPEC §5); part of <c>RulesConfig.Attributes</c>.</summary>
public sealed record AttributeRules
{
    /// <summary>The spec's numbers.</summary>
    public static AttributeRules Default { get; } = new();

    /// <summary>Highest value of one attribute.</summary>
    public int Max { get; init; } = 4;

    /// <summary>Points a unit spreads across its attributes (checked on content).</summary>
    public int Points { get; init; } = 8;


    /// <summary>Max HP per point of Resilience.</summary>
    public int HpPerResilience { get; init; } = 3;

    /// <summary>Max mana per point of Intellect.</summary>
    public int ManaPerIntellect { get; init; } = 2;

    /// <summary>Max Heat per point of Resilience (Rulebook §9.5: <c>7 + Resilience</c>).</summary>
    public int HeatPerResilience { get; init; } = 1;

    /// <summary>Max kinetic per point of Might.</summary>
    public int KineticPerMight { get; init; } = 1;

    /// <summary>Stride points per point of Finesse (Rulebook §3.2: Stride = base + Finesse).</summary>
    public int StridePerFinesse { get; init; } = 1;
}
