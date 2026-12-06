using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>
/// The conditions of Rulebook §7, part of <c>RulesConfig.Conditions</c>. Conditions are not tied to what causes them:
/// an overload (§9.6) applies <see cref="Overheated"/> / <see cref="Frostbite"/>, the Arrest spell <see cref="Arrested"/>,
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
    /// Buoyant given by Lighten's zone (Rulebook §11): the same effects, held while the unit stands in the zone
    /// (<c>Magic.Gravity.UpdateZones</c> gives and takes it; it never counts down); removes Heavy.
    /// </summary>
    public ConditionDefinition Lightened { get; init; } = new(
        "lightened", "Buoyant", "Stride +2; forced movement on it doubled; ignores ground states. While in Lighten's zone.", 1,
        [new StrideAdjustment(2), new ForcedMovementModifier(2, 1), new IgnoresGroundStates()])
    {
        Cancels = "heavy",
        UntilCombatEnds = true,
    };

    /// <summary>
    /// Can't Stride, make or receive melee attacks; ranged attacks against it +2; ignores ground states; until the end of
    /// its caster's next turn (Rulebook §7, §11).
    /// </summary>
    public ConditionDefinition Levitated { get; init; } = new(
        "levitated", "Levitated",
        "Cannot Stride; cannot make or receive melee attacks; ranged attacks against it get +2; ignores ground states.",
        1, [new NoStride(), new NoMeleeAttacks(), new IncomingAttackModifier(Delivery.Ranged, 2), new IgnoresGroundStates()])
    {
        CasterClock = true,
    };

    /// <summary>Its attacks that deal non-physical damage are downgraded one tier, 2 turns.</summary>
    public ConditionDefinition Overheated { get; init; } = new(
        "overheated", "Overheated", "Its attacks that deal non-physical damage are downgraded one tier.", 2,
        [new AttackDowngrade(Physical: false)]);

    /// <summary>Its attacks that deal physical damage are downgraded one tier, 2 turns.</summary>
    public ConditionDefinition Frostbite { get; init; } = new(
        "frostbite", "Frostbite", "Its attacks that deal physical damage are downgraded one tier.", 2,
        [new AttackDowngrade(Physical: true)]);

    /// <summary>
    /// No effect by itself, 2 turns (Rulebook §7, §9.6): the next heating effect overloads it; a chilling effect ends it.
    /// </summary>
    public ConditionDefinition Scorched { get; init; } = new(
        "scorched", "Scorched", "No effect by itself. The next heating effect overloads it; a chilling effect ends it.", 2,
        []);

    /// <summary>
    /// No effect by itself, 2 turns (Rulebook §7, §9.6): the next chilling effect overloads it; a heating effect ends it.
    /// </summary>
    public ConditionDefinition Chilled { get; init; } = new(
        "chilled", "Chilled", "No effect by itself. The next chilling effect overloads it; a heating effect ends it.", 2,
        []);

    /// <summary>
    /// The next physical projectile this turn chills its target and gives the bearer Heat (Frost Tip, Rulebook §12); this
    /// turn or until used.
    /// </summary>
    public ConditionDefinition FrostTip { get; init; } = new(
        "frost_tip", "Frost Tip",
        "Its next physical projectile this turn: on a Hit, a chilling effect and +2 Heat; on a Graze, +1 Heat.", 0,
        [new ProjectileChill(2, 1)]);

    /// <summary>Weapon Hits deal +1d4 Fire and a heating effect until the end of the turn (Searing Weapon, Rulebook §12).</summary>
    public ConditionDefinition SearingWeapon { get; init; } = new(
        "searing_weapon", "Searing Weapon", "Its weapon Hits deal +1d4 Fire and apply a heating effect.", 0,
        [new WeaponHeat(new Dice.DiceExpression(1, 4))]);

    /// <summary>
    /// A soaked unit, 2 turns (Rulebook §4.9): lightning conducts through it (<see cref="ConductsLightning"/>); fire dries
    /// it and cold bites twice (Rulebook §9.6, Magic's <c>Temperature</c>).
    /// </summary>
    public ConditionDefinition Wet { get; init; } = new(
        "wet", "Wet", "Lightning travels through it; a chilling effect on it applies twice; a heating effect removes it.", 2,
        [new ConductsLightning()]);

    /// <summary>
    /// No ranged attacks or ranged spells while the unit stands in steam (Rulebook §4.9): given when steam forms on it,
    /// when it steps in and at its turn start there; taken away as soon as it leaves or the steam clears.
    /// </summary>
    public ConditionDefinition Blind { get; init; } = new(
        "blind", "Blind", "Cannot make ranged attacks or cast ranged spells.", 1, [new NoRangedAttacks()]);

    /// <summary>
    /// No ranged attacks or ranged spells, 1 turn (Blinding Flash, Rulebook §15): Blind with a duration, kept apart from the
    /// steam's <see cref="Blind"/> so that leaving steam doesn't end it.
    /// </summary>
    public ConditionDefinition Blinded { get; init; } = new(
        "blinded", "Blind", "Cannot make ranged attacks or cast ranged spells.", 1, [new NoRangedAttacks()]);

    /// <summary>Movement provokes no opportunity attacks, 1 turn (Rulebook §13).</summary>
    public ConditionDefinition Slipstream { get; init; } = new(
        "slipstream", "Slipstream", "Its movement does not provoke Opportunity Attacks.", 1,
        [new NoOpportunityAttacks()]);

    /// <summary>
    /// The next physical projectile gets +2 to its roll and +1d4 damage (Rulebook §10); until used or the end of the bearer's
    /// next turn.
    /// </summary>
    public ConditionDefinition Accelerated { get; init; } = new(
        "accelerated", "Accelerated", "Its next physical projectile gets +2 to the roll and +1d4 Physical damage.", 1,
        [new ProjectileBoost(2, new Dice.DiceExpression(1, 4))])
    {
        BearerClock = true,
    };

    /// <summary>
    /// Each melee or collision damage it takes is reduced by 1d4, which becomes Kinetic (Rulebook §10); until the start of
    /// its next turn.
    /// </summary>
    public ConditionDefinition Braced { get; init; } = new(
        "braced", "Braced",
        "Each melee or collision damage it takes is reduced by 1d4; it gains Kinetic equal to the damage absorbed.", 1,
        [new AbsorbsImpact(new Dice.DiceExpression(1, 4))])
    {
        BearerClock = true,
        EndsAtTurnStart = true,
    };

    /// <summary>
    /// Launched next to an enemy (Rulebook §10): its next melee attack deals +1d6; until used or the end of its next turn.
    /// </summary>
    public ConditionDefinition Launched { get; init; } = new(
        "launched", "Launched", "Its next melee attack deals +1d6 damage.", 1,
        [new MeleeBonusDamage(new Dice.DiceExpression(1, 6))])
    {
        BearerClock = true,
    };

    /// <summary>
    /// The next weapon attack, melee or projectile, charges its target on a Hit (Static Charge, Rulebook §7, §14); until
    /// used or the end of the caster's next turn.
    /// </summary>
    public ConditionDefinition StaticCharge { get; init; } = new(
        "static_charge", "Static Charge",
        "Its next weapon attack, melee or projectile, makes the target Charged on a Hit; then it ends.", 1,
        [new WeaponCondition("charged")]);

    /// <summary>
    /// No effect of its own, 2 turns: lightning travels through it and grounds it; spells spend it (Rulebook §7, §9.7).
    /// </summary>
    public ConditionDefinition Charged { get; init; } = new(
        "charged", "Charged",
        "No effect by itself. Lightning travels through it and grounds it (a heating effect); spells spend it.", 2, []);

    /// <summary>
    /// Counts as Charged for lightning, but its caster's lightning never hurts or grounds it; a jump leaving it deals
    /// +1d6; 2 turns (Rulebook §7, §14).
    /// </summary>
    public ConditionDefinition Superconductor { get; init; } = new(
        "superconductor", "Superconductor",
        "Counts as Charged for lightning; its caster's lightning never damages or grounds it and may jump to it or end "
        + "on it. Each jump that leaves it deals +1d6.", 2,
        [new Superconducts(new Dice.DiceExpression(1, 6))]);

    /// <summary>Starts its next turn with one fewer action token (Rulebook §7: Paralyze); until that turn starts.</summary>
    public ConditionDefinition Stunned { get; init; } = new(
        "stunned", "Stunned", "Starts its next turn with one fewer action token.", 1, [new TokenLoss(1)])
    {
        BearerClock = true,
        EndsAtTurnStart = true,
    };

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

    /// <summary>No spells, Reaction spells included, 1 turn (Thunderclap, Rulebook §15).</summary>
    public ConditionDefinition Silenced { get; init; } = new(
        "silenced", "Silenced", "Cannot cast spells, Reaction spells included.", 1, [new NoSpells()]);

    /// <summary>Can't Stride or be shoved, pulled or slid, 1 turn (Crush; Rulebook §4.4, §11).</summary>
    public ConditionDefinition Pinned { get; init; } = new(
        "pinned", "Pinned", "Cannot Stride; cannot be shoved or pulled.", 1, [new NoStride(), new NoForcedMovement()]);

    /// <summary>+2 Defense, 1 turn (Mineral Crust, Hardening Draught; Rulebook §7, §16).</summary>
    public ConditionDefinition Hardened { get; init; } = new(
        "hardened", "Hardened", "+2 Defense.", 1, [new DefenseModifier(2)]);

    /// <summary>
    /// Goes off at the end of its bearer's next turn (Rulebook §7, Half-Life §17): 3d6 + the caster's Might Chemical to
    /// it, 1d6 Chemical to each other unit within 1 (<see cref="DelayedBlast"/>). Counts the bearer's turns. A chemical state.
    /// </summary>
    public ConditionDefinition Unstable { get; init; } = new(
        "unstable", "Unstable",
        "At the end of its next turn it takes 3d6 + Might Chemical and each other unit within 1 takes 1d6 Chemical; then it ends.",
        1, [new DelayedBlast(new Dice.DiceExpression(3, 6), new Dice.DiceExpression(1, 6), 1, DamageType.Chemical)])
    {
        Chemical = true,
        BearerClock = true,
    };

    /// <summary>The next weapon attack poisons (Rulebook §16); until used or the caster's next turn ends.</summary>
    public ConditionDefinition VenomCoating { get; init; } = new(
        "venom_coating", "Venom Coating", "Its next weapon attack applies Poisoned on a Hit; then it ends.", 1,
        [new WeaponCondition("poisoned")]);

    /// <summary>1d4 Chemical at the start of its turn (no Might), 2 turns (Rulebook §7, §16).</summary>
    public ConditionDefinition Poisoned { get; init; } = new(
        "poisoned", "Poisoned", "At the start of its turn, takes 1d4 Chemical damage.", 2,
        [new StartOfTurnDamage(new Dice.DiceExpression(1, 4), DamageType.Chemical)])
    {
        Chemical = true,
    };

    /// <summary>−2 Defense, 2 turns (Dissolve, Acid Flask; Rulebook §7, §16).</summary>
    public ConditionDefinition Corroded { get; init; } = new(
        "corroded", "Corroded", "-2 Defense.", 2, [new DefenseModifier(-2)])
    {
        Chemical = true,
    };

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
        Arrested, Heavy, Buoyant, Lightened, Levitated, Scorched, Chilled, Overheated, Frostbite, FrostTip, SearingWeapon, Wet,
        Blind, Blinded, Slipstream, StaticCharge, Charged, Superconductor, Stunned, MagneticAura, Dazzled, Veiled, Silenced, Pinned,
        Hardened, Unstable, VenomCoating, Poisoned, Corroded, Corruption, Accelerated, Braced, Launched,
    ];

    /// <summary>The condition with <paramref name="id"/>; throws <see cref="ArgumentException"/> when there is none.</summary>
    public ConditionDefinition Get(string id) => All.FirstOrDefault(c => c.Id == id)
        ?? throw new ArgumentException($"Unknown condition '{id}'.", nameof(id));
}
