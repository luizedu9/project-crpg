using Crpg.Core.Conditions;
using Crpg.Core.Exploration;
using Crpg.Core.Magic;
using Crpg.Core.Units;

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

    /// <summary>On a critical the damage dice are rolled this many times as often; the flat bonus is added once.</summary>
    public int CriticalDiceMultiplier { get; init; } = 2;

    /// <summary>Damage dealt by a hit is never below this.</summary>
    public int MinimumDamageOnHit { get; init; } = 1;

    /// <summary>Lower clamp of the previewed hit chance.</summary>
    public double MinHitChance { get; init; } = 0.05;

    /// <summary>Upper clamp of the previewed hit chance.</summary>
    public double MaxHitChance { get; init; } = 0.95;

    /// <summary>Lowest minimum range a ranged ability may have: ranged attacks never hit adjacent units (spec §3.5).</summary>
    public int RangedMinRange { get; init; } = 2;

    /// <summary>Actions refreshed at the start of each turn.</summary>
    public int ActionsPerTurn { get; init; } = 1;

    /// <summary>Bonus actions refreshed at the start of each turn.</summary>
    public int BonusActionsPerTurn { get; init; } = 1;

    /// <summary>Bonus actions spent to equip or unequip an item (§3.12; a swap is one equip).</summary>
    public int EquipBonusActionCost { get; init; } = 1;

    /// <summary>Actions spent to equip a weapon (§3.12; none by default).</summary>
    public int EquipActionCost { get; init; }

    /// <summary>Movement points spent to equip a weapon (§3.12; none by default).</summary>
    public int EquipMoveCost { get; init; }

    /// <summary>Magic resources and decay (MAGIC_SPEC).</summary>
    public MagicRules Magic { get; init; } = MagicRules.Default;

    /// <summary>Attribute numbers (spec §3.2).</summary>
    public AttributeRules Attributes { get; init; } = AttributeRules.Default;

    /// <summary>Conditions the rules can apply (Overheated, Frostbite, …).</summary>
    public ConditionCatalog Conditions { get; init; } = ConditionCatalog.Default;

    /// <summary>Vision, joining and following outside combat (PROJECT_SPEC §3.15).</summary>
    public ExplorationRules Exploration { get; init; } = ExplorationRules.Default;
}
