namespace Crpg.Core.Abilities;

/// <summary>Rule numbers in one place (spec §10 "no magic numbers"). <see cref="Default"/> is the spec's rules.</summary>
public sealed record RulesConfig
{
    /// <summary>The spec's rules (§3.7, §3.9).</summary>
    public static RulesConfig Default { get; } = new();

    /// <summary>Die rolled to hit (d20).</summary>
    public int AttackDieSides { get; init; } = 20;

    /// <summary>Die rolled for initiative (d20).</summary>
    public int InitiativeDieSides { get; init; } = 20;

    /// <summary>Natural roll that always misses.</summary>
    public int AutomaticMissRoll { get; init; } = 1;

    /// <summary>Natural roll that always hits and is critical.</summary>
    public int CriticalRoll { get; init; } = 20;

    /// <summary>Damage dice are rolled this many times on a critical (bonus added once).</summary>
    public int CriticalDiceMultiplier { get; init; } = 2;

    /// <summary>Damage dealt by a hit is never below this.</summary>
    public int MinimumDamageOnHit { get; init; } = 1;

    /// <summary>Lower clamp of the previewed hit chance.</summary>
    public double MinHitChance { get; init; } = 0.05;

    /// <summary>Upper clamp of the previewed hit chance.</summary>
    public double MaxHitChance { get; init; } = 0.95;

    /// <summary>Actions refreshed at the start of each turn.</summary>
    public int ActionsPerTurn { get; init; } = 1;

    /// <summary>Actions spent to equip a weapon (§3.12; free by default).</summary>
    public int EquipActionCost { get; init; }

    /// <summary>Movement points spent to equip a weapon (§3.12; free by default).</summary>
    public int EquipMoveCost { get; init; }
}
