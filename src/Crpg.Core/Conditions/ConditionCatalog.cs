using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>
/// The conditions the rules can apply (PROJECT_SPEC §3.14), part of <c>RulesConfig.Conditions</c>. Conditions are not
/// tied to what causes them: thermal overload applies <see cref="Overheated"/> / <see cref="Frostbite"/>, the Arrest
/// spell <see cref="Arrested"/>; other systems may apply these or new ones later.
/// </summary>
public sealed record ConditionCatalog
{
    /// <summary>The spec's conditions.</summary>
    public static ConditionCatalog Default { get; } = new();

    /// <summary>Melee damage dealt is halved, for 2 own turns.</summary>
    public ConditionDefinition Overheated { get; init; } = new(
        "overheated", "Overheated", "Melee damage dealt is halved.", 2,
        [new DamageDealtModifier(Delivery.Melee, 1, 2)]);

    /// <summary>Ranged damage dealt is halved, for 2 own turns.</summary>
    public ConditionDefinition Frostbite { get; init; } = new(
        "frostbite", "Frostbite", "Ranged damage dealt is halved.", 2,
        [new DamageDealtModifier(Delivery.Ranged, 1, 2)]);

    /// <summary>Speed halved (rounded down) and no reactions, for 1 own turn (Arrest, MAGIC_SPEC §7.12).</summary>
    public ConditionDefinition Arrested { get; init; } = new(
        "arrested", "Arrested", "Speed is halved and the unit can't react.", 1,
        [new SpeedModifier(1, 2), new NoReactions()]);

    /// <summary>+2 AC against melee, for 1 own turn (Ice Armor, MAGIC_SPEC §7.18).</summary>
    public ConditionDefinition IceArmor { get; init; } = new(
        "ice_armor", "Ice Armor", "+2 AC against melee attacks.", 1,
        [new ArmorModifier(Delivery.Melee, 2)]);

    /// <summary>
    /// No effect of its own, for 2 own turns: a mark Electric spells read — lightning jumps through it and grounds it
    /// (MAGIC_SPEC §7.23).
    /// </summary>
    public ConditionDefinition Charged { get; init; } = new(
        "charged", "Charged", "Lightning can jump through this unit (and ends the charge).", 2, []);

    /// <summary>Units within 1 cell become Charged, for 2 own turns (Magnetic Aura, MAGIC_SPEC §7.24).</summary>
    public ConditionDefinition MagneticAura { get; init; } = new(
        "magnetic_aura", "Magnetic Aura", "Units that start their turn or move within 1 cell become Charged.", 2,
        [new ChargeAura(1, "charged")]);

    /// <summary>
    /// A soaked unit, for 2 own turns (Flow, MAGIC_SPEC §7.29) — from water cells and water spells: lightning conducts
    /// through it (<see cref="ConductsLightning"/>); fire dries it and cold bites deeper (Magic's <c>Water</c> rules).
    /// </summary>
    public ConditionDefinition Wet { get; init; } = new(
        "wet", "Wet", "Soaked: lightning jumps through this unit, fire dries it, cold bites deeper.", 2,
        [new ConductsLightning()]);

    /// <summary>
    /// Movement provokes no opportunity attacks, for 1 own turn (Slipstream, MAGIC_SPEC §7.30): cast on an ally it covers
    /// the ally's next turn; on yourself, the rest of this turn and your next.
    /// </summary>
    public ConditionDefinition Slipstream { get; init; } = new(
        "slipstream", "Slipstream", "Moving provokes no opportunity attacks.", 1, [new NoOpportunityAttacks()]);

    /// <summary>
    /// No ranged attacks or ranged spells while the unit stands in steam (MAGIC_SPEC §7.29): given when steam forms on it,
    /// when it steps in and at its turn start there; taken away as soon as it leaves or the steam clears.
    /// </summary>
    public ConditionDefinition Blind { get; init; } = new(
        "blind", "Blind", "In the steam: can't make ranged attacks or cast ranged spells.", 1, [new NoRangedAttacks()]);

    /// <summary>Every condition in the catalog.</summary>
    public IReadOnlyList<ConditionDefinition> All =>
        [Overheated, Frostbite, Arrested, IceArmor, Charged, MagneticAura, Wet, Slipstream, Blind];

    /// <summary>The condition with <paramref name="id"/>; throws <see cref="ArgumentException"/> when there is none.</summary>
    public ConditionDefinition Get(string id) => All.FirstOrDefault(c => c.Id == id)
        ?? throw new ArgumentException($"Unknown condition '{id}'.", nameof(id));
}
