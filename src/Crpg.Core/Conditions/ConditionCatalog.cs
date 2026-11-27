using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>
/// The conditions of Rulebook §7, part of <c>RulesConfig.Conditions</c>. Conditions are not tied to what causes them:
/// thermal overload applies <see cref="Overheated"/> / <see cref="Frostbite"/>, the Arrest spell <see cref="Arrested"/>,
/// and so on. A condition whose rules need a mechanic of a later school step carries its text and duration now and its
/// effects when that school is built (Venom Coating, Poisoned…).
/// </summary>
public sealed record ConditionCatalog
{
    /// <summary>The Rulebook's conditions.</summary>
    public static ConditionCatalog Default { get; } = new();

    /// <summary>Stride halved and no reactions, 1 turn.</summary>
    public ConditionDefinition Arrested { get; init; } = new(
        "arrested", "Arrested", "Stride halved; cannot use Reactions.", 1,
        [new StrideModifier(1, 2), new NoReactions()]);

    /// <summary>Stride and forced movement halved, collisions doubled, 2 turns; removes Buoyant.</summary>
    public ConditionDefinition Heavy { get; init; } = new(
        "heavy", "Heavy",
        "Stride halved; forced movement on it halved; collisions it takes part in double their dice.", 2,
        [new StrideModifier(1, 2), new ForcedMovementModifier(1, 2), new DoublesCollisionDice()])
    {
        Cancels = "buoyant",
    };

    /// <summary>Stride +2, forced movement doubled, ignores ground states, 2 turns; removes Heavy.</summary>
    public ConditionDefinition Buoyant { get; init; } = new(
        "buoyant", "Buoyant", "Stride +2; forced movement on it doubled; ignores ground states.", 2,
        [new StrideAdjustment(2), new ForcedMovementModifier(2, 1), new IgnoresGroundStates()])
    {
        Cancels = "heavy",
    };

    /// <summary>
    /// Can't Stride, make or receive melee attacks; ranged attacks against it +2; ignores ground states; until the end of
    /// its own next turn (Rulebook §7, §11).
    /// </summary>
    public ConditionDefinition Levitated { get; init; } = new(
        "levitated", "Levitated",
        "Cannot Stride; cannot make or receive melee attacks; ranged attacks against it get +2; ignores ground states.",
        1, [new NoStride(), new NoMeleeAttacks(), new IncomingAttackModifier(Delivery.Ranged, 2), new IgnoresGroundStates()])
    {
        BearerClock = true,
    };

    /// <summary>Its attacks that deal non-physical damage are downgraded one tier, 2 turns.</summary>
    public ConditionDefinition Overheated { get; init; } = new(
        "overheated", "Overheated", "Its attacks that deal non-physical damage are downgraded one tier.", 2,
        [new AttackDowngrade(Physical: false)]);

    /// <summary>Its attacks that deal physical damage are downgraded one tier, 2 turns.</summary>
    public ConditionDefinition Frostbite { get; init; } = new(
        "frostbite", "Frostbite", "Its attacks that deal physical damage are downgraded one tier.", 2,
        [new AttackDowngrade(Physical: true)]);

    /// <summary>+2 Defense against melee, 1 turn (Rulebook §12).</summary>
    public ConditionDefinition CryoShell { get; init; } = new(
        "cryo_shell", "Cryo Shell", "+2 Defense against melee attacks.", 1,
        [new DefenseModifier(Delivery.Melee, 2)]);

    /// <summary>The next physical projectile this turn heats its target (Rulebook §12); this turn or until used.</summary>
    public ConditionDefinition ThermalTip { get; init; } = new(
        "thermal_tip", "Thermal Tip",
        "Its next physical projectile this turn adds +2 heat on a Hit, +1 on a Graze; then it ends.", 0,
        [new ProjectileHeat(2)]);

    /// <summary>
    /// A soaked unit, 2 turns (Rulebook §4.9): lightning conducts through it (<see cref="ConductsLightning"/>); fire dries
    /// it and cold bites deeper (Magic's <c>Water</c> rules).
    /// </summary>
    public ConditionDefinition Wet { get; init; } = new(
        "wet", "Wet", "Lightning travels through it; Ice damage cools it 1 extra point; fire or heat removes it.", 2,
        [new ConductsLightning()]);

    /// <summary>
    /// No ranged attacks or ranged spells while the unit stands in steam (Rulebook §4.9): given when steam forms on it,
    /// when it steps in and at its turn start there; taken away as soon as it leaves or the steam clears.
    /// </summary>
    public ConditionDefinition Blind { get; init; } = new(
        "blind", "Blind", "Cannot make ranged attacks or cast ranged spells.", 1, [new NoRangedAttacks()]);

    /// <summary>
    /// No ranged attacks or ranged spells, 1 turn (Overglow, Rulebook §15): Blind with a duration, kept apart from the
    /// steam's <see cref="Blind"/> so that leaving steam doesn't end it.
    /// </summary>
    public ConditionDefinition Blinded { get; init; } = new(
        "blinded", "Blind", "Cannot make ranged attacks or cast ranged spells.", 1, [new NoRangedAttacks()]);

    /// <summary>Movement provokes no opportunity attacks, 1 turn (Rulebook §13).</summary>
    public ConditionDefinition Slipstream { get; init; } = new(
        "slipstream", "Slipstream", "Its movement does not provoke Opportunity Attacks.", 1,
        [new NoOpportunityAttacks()]);

    /// <summary>The next physical projectile charges its target (Rulebook §14); until used or the caster's next turn ends.</summary>
    public ConditionDefinition StaticBolt { get; init; } = new(
        "static_bolt", "Static Bolt", "Its next physical projectile makes the target Charged on a Hit; then it ends.", 1,
        [new ProjectileCharge("charged")]);

    /// <summary>
    /// No effect of its own, 2 turns: a mark lightning travels through and Light spells spend (Rulebook §14, §15).
    /// </summary>
    public ConditionDefinition Charged { get; init; } = new(
        "charged", "Charged", "No effect by itself. Lightning travels through it; Light spells may spend it.", 2, []);

    /// <summary>The bearer and units within 2 cells become Charged, 2 turns (Rulebook §14).</summary>
    public ConditionDefinition MagneticAura { get; init; } = new(
        "magnetic_aura", "Magnetic Aura",
        "The bearer becomes Charged on creation and at its turn start; every other unit within 2 when the aura starts, "
        + "at its turn start in range, or when the aura reaches it.",
        2, [new ChargeAura(2, "charged")]);

    /// <summary>−2 to attack rolls, 1 turn (Rulebook §15).</summary>
    public ConditionDefinition Dazzled { get; init; } = new(
        "dazzled", "Dazzled", "-2 to attack rolls.", 1, [new AttackRollModifier(-2)]);

    /// <summary>Only enemies within 1 can target it directly, 2 turns (Rulebook §15).</summary>
    public ConditionDefinition Veiled { get; init; } = new(
        "veiled", "Veiled",
        "Only units within 1 can target it directly; ends when it attacks, casts a Damage spell or targets an enemy.", 2,
        [new Veil(1)]);

    /// <summary>A light around the bearer, 2 turns (Rulebook §15).</summary>
    public ConditionDefinition LuminousAura { get; init; } = new(
        "luminous_aura", "Luminous Aura",
        "Units within 2 cannot be Veiled; darkness within 2 is lit; an enemy within 2 attacking it becomes Dazzled.", 2,
        [new LightAura(2, "dazzled")]);

    /// <summary>Can't Stride or be shoved, pulled or slid, 1 turn (Rulebook §4.4, §16).</summary>
    public ConditionDefinition Pinned { get; init; } = new(
        "pinned", "Pinned", "Cannot Stride; cannot be shoved or pulled.", 1, [new NoStride(), new NoForcedMovement()]);

    /// <summary>+2 Defense, 1 turn (Rulebook §16).</summary>
    public ConditionDefinition Stoneskin { get; init; } = new(
        "stoneskin", "Stoneskin", "+2 Defense.", 1, [new DefenseModifier(null, 2)]);

    /// <summary>The next weapon attack poisons (Rulebook §17); until used or the caster's next turn ends.</summary>
    public ConditionDefinition VenomCoating { get; init; } = new(
        "venom_coating", "Venom Coating", "Its next weapon attack applies Poisoned on a Hit; then it ends.", 1,
        [new WeaponPoison("poisoned")]);

    /// <summary>1d4 Chemical at the start of its turn (no Might), 2 turns (Rulebook §7, §17).</summary>
    public ConditionDefinition Poisoned { get; init; } = new(
        "poisoned", "Poisoned", "At the start of its turn, takes 1d4 Chemical damage.", 2,
        [new StartOfTurnDamage(new Dice.DiceExpression(1, 4), DamageType.Chemical)]);

    /// <summary>−2 Defense, 2 turns (Rulebook §17).</summary>
    public ConditionDefinition Corroded { get; init; } = new(
        "corroded", "Corroded", "-2 Defense.", 2, [new DefenseModifier(null, -2)]);

    /// <summary>Stacks until the combat ends; sets the HP cost of casting with HP (Rulebook §9.3).</summary>
    public ConditionDefinition Corruption { get; init; } = new(
        "corruption", "Corruption", "No effect by itself. Each stack raises the HP cost of casting with HP.", 0,
        [new HpCastingMultiplier()])
    {
        Stacks = true,
        UntilCombatEnds = true,
    };

    /// <summary>Every condition in the catalog.</summary>
    public IReadOnlyList<ConditionDefinition> All =>
    [
        Arrested, Heavy, Buoyant, Levitated, Overheated, Frostbite, CryoShell, ThermalTip, Wet, Blind, Blinded, Slipstream,
        StaticBolt, Charged, MagneticAura, Dazzled, Veiled, LuminousAura, Pinned, Stoneskin, VenomCoating, Poisoned,
        Corroded, Corruption,
    ];

    /// <summary>The condition with <paramref name="id"/>; throws <see cref="ArgumentException"/> when there is none.</summary>
    public ConditionDefinition Get(string id) => All.FirstOrDefault(c => c.Id == id)
        ?? throw new ArgumentException($"Unknown condition '{id}'.", nameof(id));
}
