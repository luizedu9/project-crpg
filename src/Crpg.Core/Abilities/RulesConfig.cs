using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Exploration;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Abilities;

/// <summary>Rule numbers in one place (PROJECT_SPEC §10 "no magic numbers"). <see cref="Default"/> is the spec's rules.</summary>
public sealed record RulesConfig
{
    /// <summary>The spec's rules (Rulebook §2.2, §5).</summary>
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

    /// <summary>How far below Defense a total still grazes (Rulebook §2.2: Defense − 4 to Defense − 1).</summary>
    public int GrazeBand { get; init; } = 4;

    /// <summary>Lowest minimum range a ranged ability may have: ranged attacks never hit adjacent units (PROJECT_SPEC §4.2).</summary>
    public int RangedMinRange { get; init; } = 2;

    /// <summary>Action tokens each unit starts its turn with (Rulebook §5.2).</summary>
    public int TokensPerTurn { get; init; } = 3;

    /// <summary>Tokens the turn's first weapon, unarmed or natural attack costs (Rulebook §5.2).</summary>
    public int BasicAttackTokens { get; init; } = 1;

    /// <summary>Tokens each further weapon, unarmed or natural attack in the same turn costs (Rulebook §5.2).</summary>
    public int ExtraAttackTokens { get; init; } = 2;

    /// <summary>Every character's Defense before armor, natural armor and shield (Rulebook §3.2, §8.8).</summary>
    public int BaseDefense { get; init; } = 10;

    /// <summary>Tokens to equip, unequip or swap an item in combat (Rulebook §8.1; a swap is one equip).</summary>
    public int EquipTokenCost { get; init; } = 1;

    /// <summary>Magic resources and decay (Rulebook §9).</summary>
    public MagicRules Magic { get; init; } = MagicRules.Default;

    /// <summary>Attribute numbers (Rulebook §3).</summary>
    public AttributeRules Attributes { get; init; } = AttributeRules.Default;

    /// <summary>Conditions the rules can apply (Overheated, Frostbite, …).</summary>
    public ConditionCatalog Conditions { get; init; } = ConditionCatalog.Default;

    /// <summary>Ground states and area effects (Rulebook §4.9).</summary>
    public Terrain.TerrainRules Terrain { get; init; } = Crpg.Core.Terrain.TerrainRules.Default;

    /// <summary>Vision, joining and following outside combat (Rulebook §18).</summary>
    public ExplorationRules Exploration { get; init; } = ExplorationRules.Default;

    /// <summary>The Elite template's numbers (Rulebook §19).</summary>
    public EliteRules Elite { get; init; } = EliteRules.Default;

    /// <summary>Experience and levels (Rulebook §3.4).</summary>
    public LevelRules Levels { get; init; } = LevelRules.Default;

    /// <summary>
    /// The unarmed Strike a character can make with no weapon equipped (Rulebook §8.1, §8.2): melee, `1d4` Physical,
    /// Finesse. A non-object unit with an empty right hand has it after its innate abilities (<c>Unit.Abilities</c>).
    /// </summary>
    public AbilityDefinition UnarmedStrike { get; init; } = new(
        new AbilityId("unarmed"), "Strike", "Unarmed strike: melee, 1d4 + Might Physical.", AbilitySource.Innate,
        Delivery.Melee, 1, 1, true, TargetRule.Enemy, new DiceExpression(1, 4), DamageType.Physical,
        AbilityCost.Tokens, "strike");

    /// <summary>A hero at 0 HP is Downed with this much Bleeding (Rulebook §3.3); at 0 Bleeding it is Unconscious.</summary>
    public int DownedBleeding { get; init; } = 3;

    /// <summary>HP a Downed hero gets up with after a won combat, and an Unconscious one from a Rousing Draught (Rulebook §3.3).</summary>
    public int GetUpHp { get; init; } = 1;

    /// <summary>
    /// Stabilize (Rulebook §3.3): `◆`, an adjacent Downed ally stops Bleeding and stays Downed. Every hero has it
    /// (<c>Unit.Abilities</c>).
    /// </summary>
    public AbilityDefinition Stabilize { get; init; } = new(
        new AbilityId("stabilize"), "Stabilize", "Stop an adjacent Downed ally's Bleeding; it stays down at 0 HP.",
        AbilitySource.Aid, Delivery.Melee, 1, 1, false, TargetRule.DownedAlly, new DiceExpression(1, 1),
        DamageType.Physical, AbilityCost.Tokens, "stabilize")
    {
        Tokens = 1,
        Attack = AttackAttribute.None,
        Aid = AidKind.Stabilize,
    };

    /// <summary>
    /// Administer (Rulebook §3.3): `◆ ◆`, the user's biggest Vitality Salve on an adjacent Downed ally, which gets up with
    /// what it heals. Every hero has it (<c>Unit.Abilities</c>).
    /// </summary>
    public AbilityDefinition Administer { get; init; } = new(
        new AbilityId("administer"), "Administer",
        "Use your biggest Vitality Salve on an adjacent Downed ally: it gets up with what the salve heals.",
        AbilitySource.Aid, Delivery.Melee, 1, 1, false, TargetRule.DownedAlly, new DiceExpression(1, 1),
        DamageType.Physical, AbilityCost.Tokens, "administer")
    {
        Tokens = 2,
        Attack = AttackAttribute.None,
        Aid = AidKind.Administer,
    };
}
