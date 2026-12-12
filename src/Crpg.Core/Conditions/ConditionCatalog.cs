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

    /// <summary>Every step it walks costs double movement, 2 turns (Dilation, Rulebook §7, §11).</summary>
    public ConditionDefinition Slow { get; init; } = new(
        "slow", "Slow", "Every step it walks costs double movement.", 2, [new DoublesMovementCost()]);

    /// <summary>
    /// Orbit Lock's link (Rulebook §11): no effect of its own; at each round end the bearer slides 1 cell toward its
    /// partner (<c>Magic.Orbit</c> gives and takes it with the link; it never counts down).
    /// </summary>
    public ConditionDefinition OrbitLocked { get; init; } = new(
        "orbit_locked", "Orbit Lock",
        "Drawn toward its partner: 1 cell at each round end. When they meet, both take damage and are Pinned.", 1, [])
    {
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

    /// <summary>Its attacks that deal non-physical damage are downgraded one tier, 2 turns; it can't become Scorched.</summary>
    public ConditionDefinition Overheated { get; init; } = new(
        "overheated", "Overheated",
        "Its attacks that deal non-physical damage are downgraded one tier. It can't become Scorched.", 2,
        [new AttackDowngrade(Physical: false)]);

    /// <summary>Its attacks that deal physical damage are downgraded one tier, 2 turns; it can't become Chilled.</summary>
    public ConditionDefinition Frostbite { get; init; } = new(
        "frostbite", "Frostbite",
        "Its attacks that deal physical damage are downgraded one tier. It can't become Chilled.", 2,
        [new AttackDowngrade(Physical: true)]);

    /// <summary>
    /// No effect by itself, 2 turns (Rulebook §7, §9.6): the next heating effect overloads it; a chilling effect ends it.
    /// </summary>
    public ConditionDefinition Scorched { get; init; } = new(
        "scorched", "Scorched", "No effect by itself. Applying Scorched again overloads it into Overheated; applying Chilled ends it.", 2,
        []);

    /// <summary>
    /// No effect by itself, 2 turns (Rulebook §7, §9.6): the next chilling effect overloads it; a heating effect ends it.
    /// </summary>
    public ConditionDefinition Chilled { get; init; } = new(
        "chilled", "Chilled", "No effect by itself. Applying Chilled again overloads it into Frostbite; applying Scorched ends it.", 2,
        []);

    /// <summary>
    /// The next ranged weapon attack this turn applies Chilled to its target on a Hit (Frost Tip, Rulebook §12); this turn
    /// or until used.
    /// </summary>
    public ConditionDefinition FrostTip { get; init; } = new(
        "frost_tip", "Frost Tip",
        "Its next ranged attack this turn applies Chilled on a Hit.", 0,
        [new ProjectileChill()]) { Beneficial = true };

    /// <summary>Weapon Hits deal +1d4 Fire and a heating effect until the end of the turn (Searing Weapon, Rulebook §12).</summary>
    public ConditionDefinition SearingWeapon { get; init; } = new(
        "searing_weapon", "Searing Weapon", "Its weapon Hits deal +1d4 Fire and apply Scorched.", 0,
        [new WeaponHeat(new Dice.DiceExpression(1, 4))]) { Beneficial = true };

    /// <summary>
    /// A soaked unit, 2 turns (Rulebook §4.9): lightning conducts through it (<see cref="ConductsLightning"/>); fire dries
    /// it and cold bites twice (Rulebook §9.6, Magic's <c>Temperature</c>).
    /// </summary>
    public ConditionDefinition Wet { get; init; } = new(
        "wet", "Wet",
        "Electric Vulnerability 3; lightning travels through it; Chilled is applied to it twice; applying Scorched "
        + "removes it.", 2,
        [new ConductsLightning(), new ResistanceModifier(DamageType.Electric, -3)]);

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

    /// <summary>
    /// The next physical projectile gets +2 to its roll and +1d4 damage (Rulebook §10); until used or the end of the bearer's
    /// next turn.
    /// </summary>
    public ConditionDefinition Accelerated { get; init; } = new(
        "accelerated", "Accelerated", "Its next physical projectile gets +2 to the roll and +1d4 Physical damage.", 1,
        [new ProjectileBoost(2, new Dice.DiceExpression(1, 4))])
    {
        Beneficial = true,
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
        Beneficial = true,
        BearerClock = true,
        EndsAtTurnStart = true,
    };

    /// <summary>
    /// The next weapon attack, melee or projectile, charges its target on a Hit (Static Charge, Rulebook §7, §14); until
    /// used or the end of the caster's next turn.
    /// </summary>
    public ConditionDefinition StaticCharge { get; init; } = new(
        "static_charge", "Static Charge",
        "Its next weapon attack, melee or projectile, makes the target Charged on a Hit; then it ends.", 1,
        [new WeaponCondition("charged")]) { Beneficial = true };

    /// <summary>
    /// No effect of its own, 2 turns: lightning travels through it and grounds it; spells spend it (Rulebook §7, §9.7).
    /// </summary>
    public ConditionDefinition Charged { get; init; } = new(
        "charged", "Charged",
        "No effect by itself. Lightning travels through it and grounds it (apply Scorched); spells spend it.", 2, []);

    /// <summary>
    /// Counts as Charged for lightning, but its caster's lightning never hurts or grounds it; a jump leaving it deals
    /// +1d6; 2 turns (Rulebook §7, §14).
    /// </summary>
    public ConditionDefinition Superconductor { get; init; } = new(
        "superconductor", "Superconductor",
        "Counts as Charged for lightning; its caster's lightning never damages or grounds it and may jump to it or end "
        + "on it. Each jump that leaves it deals +1d6.", 2,
        [new Superconducts(new Dice.DiceExpression(1, 6))]) { Beneficial = true };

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
        2, [new ChargeAura(2, "charged")]) { Beneficial = true };

    /// <summary>−2 to attack rolls, 1 turn (Rulebook §15).</summary>
    public ConditionDefinition Dazzled { get; init; } = new(
        "dazzled", "Dazzled", "-2 to attack rolls.", 1, [new AttackRollModifier(-2)]);

    /// <summary>Only enemies within 1 can target it directly, 2 turns (Rulebook §15).</summary>
    public ConditionDefinition Veiled { get; init; } = new(
        "veiled", "Veiled",
        "Only units within 1 can target it directly; ends when it attacks, casts a Damage spell or targets an enemy.", 2,
        [new Veil(1)]) { Beneficial = true };

    /// <summary>No spells, Reaction spells included, 1 turn (Thunderclap, Rulebook §15).</summary>
    public ConditionDefinition Silenced { get; init; } = new(
        "silenced", "Silenced", "Cannot cast spells, Reaction spells included.", 1, [new NoSpells()]);

    /// <summary>Can't Stride or be shoved, pulled or slid, 1 turn (Orbit Lock; Rulebook §4.4, §11).</summary>
    public ConditionDefinition Pinned { get; init; } = new(
        "pinned", "Pinned", "Cannot Stride; cannot be shoved or pulled.", 1, [new NoStride(), new NoForcedMovement()]);

    /// <summary>+2 Defense, 1 turn (Mineral Crust, Hardening Draught; Rulebook §7, §16).</summary>
    public ConditionDefinition Hardened { get; init; } = new(
        "hardened", "Hardened", "+2 Defense.", 1, [new DefenseModifier(2)]) { Beneficial = true };

    /// <summary>
    /// Goes off at the end of its bearer's next turn (Rulebook §7, Fission §17): 3d6 + the caster's Might Chemical to
    /// it, 1d6 Chemical to each other unit within 1 (<see cref="DelayedBlast"/>). Counts the bearer's turns. A chemical state.
    /// </summary>
    public ConditionDefinition Radiated { get; init; } = new(
        "radiated", "Radiated",
        "At the end of its next turn a burst of radiation: it takes 3d6 + Might Chemical and each other unit within 1 takes 1d6 Chemical; then it ends.",
        1, [new DelayedBlast(new Dice.DiceExpression(3, 6), new Dice.DiceExpression(1, 6), 1, DamageType.Chemical)])
    {
        Chemical = true,
        BearerClock = true,
    };

    /// <summary>The next weapon attack poisons (Rulebook §16); until used or the caster's next turn ends.</summary>
    public ConditionDefinition VenomCoating { get; init; } = new(
        "venom_coating", "Venom Coating", "Its next weapon attack applies Poisoned on a Hit; then it ends.", 1,
        [new WeaponCondition("poisoned")]) { Beneficial = true };

    /// <summary>1d4 Chemical at the start of its turn (no Might), 2 turns (Rulebook §7, §16).</summary>
    public ConditionDefinition Poisoned { get; init; } = new(
        "poisoned", "Poisoned", "At the start of its turn, takes 1d4 Chemical damage.", 2,
        [new StartOfTurnDamage(new Dice.DiceExpression(1, 4), DamageType.Chemical)])
    {
        Chemical = true,
    };

    /// <summary>−2 Defense and Fire Vulnerability 3, 2 turns (Acid Flask; Rulebook §7, §16).</summary>
    public ConditionDefinition Corroded { get; init; } = new(
        "corroded", "Corroded", "-2 Defense and Fire Vulnerability 3 (a Fire Resistance is lowered by 3).", 2,
        [new DefenseModifier(-2), new ResistanceModifier(DamageType.Fire, -3)])
    {
        Chemical = true,
    };

    /// <summary>Physical Vulnerability 3, 2 turns (Etch; Rulebook §7, §16).</summary>
    public ConditionDefinition Brittle { get; init; } = new(
        "brittle", "Brittle", "Physical Vulnerability 3 (a Physical Resistance is lowered by 3).", 2,
        [new ResistanceModifier(DamageType.Physical, -3)]);

    /// <summary>Ice Vulnerability 3, 2 turns (Cryogen Flask; Rulebook §7, §16).</summary>
    public ConditionDefinition Supercooled { get; init; } = new(
        "supercooled", "Supercooled", "Ice Vulnerability 3 (an Ice Resistance is lowered by 3).", 2,
        [new ResistanceModifier(DamageType.Ice, -3)]);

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
        Arrested, Slow, OrbitLocked, Levitated, Scorched, Chilled, Overheated, Frostbite, FrostTip, SearingWeapon, Wet,
        Blind, Blinded, StaticCharge, Charged, Superconductor, Stunned, MagneticAura, Dazzled, Veiled, Silenced, Pinned,
        Hardened, Radiated, VenomCoating, Poisoned, Corroded, Brittle, Supercooled, Corruption, Accelerated, Braced,
    ];

    /// <summary>The condition with <paramref name="id"/>; throws <see cref="ArgumentException"/> when there is none.</summary>
    public ConditionDefinition Get(string id) => All.FirstOrDefault(c => c.Id == id)
        ?? throw new ArgumentException($"Unknown condition '{id}'.", nameof(id));
}
