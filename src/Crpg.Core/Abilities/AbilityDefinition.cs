using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Magic;

namespace Crpg.Core.Abilities;

/// <summary>Immutable ability content (PROJECT_SPEC §4.2, Rulebook §3). Carries dice only: bonuses come from attributes.</summary>
/// <param name="Id">Identity, unique within a unit.</param>
/// <param name="Name">UI name.</param>
/// <param name="Description">UI text.</param>
/// <param name="Source">Weapon, innate or spell.</param>
/// <param name="Delivery">Melee or ranged: the defense used against it and the melee / ranged rules that apply.</param>
/// <param name="MinRange">Minimum octagonal distance to the target.</param>
/// <param name="MaxRange">Maximum octagonal distance to the target.</param>
/// <param name="RequiresLineOfSight">Whether the target must be visible (Rulebook §4.5).</param>
/// <param name="TargetRule">What may be targeted.</param>
/// <param name="Damage">Damage dice on hit (the user's Might is added); for spells, the previewed dice.</param>
/// <param name="DamageType">Damage type.</param>
/// <param name="Cost">Action tokens or the reaction (Rulebook §5.2).</param>
/// <param name="VisualId">Presentation key; no gameplay effect.</param>
/// <param name="ConsumesWeapon">Using it removes the granting weapon from the inventory (e.g. a thrown javelin), hit or miss.</param>
/// <param name="Spell">Spell data (school, energy cost, effects) when <paramref name="Source"/> is <see cref="AbilitySource.Spell"/>.</param>
/// <param name="Ammunition">Ammunition each use spends from the Ammunition slot (Shoot: arrows); null = none (Rulebook §8).</param>
public sealed record AbilityDefinition(
    AbilityId Id,
    string Name,
    string Description,
    AbilitySource Source,
    Delivery Delivery,
    int MinRange,
    int MaxRange,
    bool RequiresLineOfSight,
    TargetRule TargetRule,
    DiceExpression Damage,
    DamageType DamageType,
    AbilityCost Cost,
    string VisualId,
    bool ConsumesWeapon = false,
    SpellDefinition? Spell = null,
    AmmoType? Ammunition = null)
{
    /// <summary>
    /// A spell with every die <paramref name="steps"/> sizes bigger (Rulebook §3.4): its previewed
    /// <see cref="Damage"/>, every effect's dice and the dice written in its <see cref="Description"/>. Weapon, innate and
    /// aid abilities are returned unchanged.
    /// </summary>
    public AbilityDefinition WithDiceSteps(int steps, int sidesPerStep = 2)
    {
        if (steps <= 0 || Spell is null)
        {
            return this;
        }

        var spell = Spell.WithDiceSteps(steps, sidesPerStep);
        var damage = Damage.Stepped(steps, sidesPerStep);
        var description = DiceText.Stepped(Description, steps, sidesPerStep);
        return ReferenceEquals(spell, Spell) && damage == Damage && description == Description
            ? this
            : this with { Description = description, Damage = damage, Spell = spell };
    }

    /// <summary>True for weapon and innate attacks (they roll to hit and deal <see cref="Damage"/>).</summary>
    public bool IsAttack => Source is AbilitySource.Weapon or AbilitySource.Innate;

    /// <summary>True for spells.</summary>
    public bool IsSpell => Source == AbilitySource.Spell;

    /// <summary>True for aid abilities (Stabilize, Administer; Rulebook §3.3).</summary>
    public bool IsAid => Source == AbilitySource.Aid;

    /// <summary>What an aid ability does; <see cref="AidKind.None"/> for every other ability.</summary>
    public AidKind Aid { get; init; }

    /// <summary>
    /// A physical projectile (Rulebook §6): a ranged attack that spends ammunition (Shoot, Fling) or throws its weapon
    /// (the Javelin's Hurl). Accelerated and Deflect act on these; spell missiles like Fire Bolt are not physical.
    /// </summary>
    public bool IsPhysicalProjectile => Delivery == Delivery.Ranged && (Ammunition is not null || ConsumesWeapon);

    /// <summary>
    /// A projectile (Rulebook §6.1): any ranged attack or ranged spell aimed at a unit or a cell, not an area — physical or
    /// not (Fire Bolt, Spark). A Warp Field bends these (Rulebook §11).
    /// </summary>
    public bool IsProjectile => Delivery == Delivery.Ranged && Spell?.Area is null;

    /// <summary>
    /// Action tokens it costs (Rulebook §5.2): a weapon, unarmed or natural attack 2, a spell its school table's 1–3, an
    /// aid its own. Content sets it as <c>CostTokens</c> on the ability, spell or consumable; reactions ignore it.
    /// </summary>
    public int Tokens { get; init; } = 1;

    /// <summary>The attribute added to its d20 (Rulebook §2.2): Finesse, Intellect, or none (no roll).</summary>
    public AttackAttribute Attack { get; init; } = AttackAttribute.Finesse;

    /// <summary>
    /// Whether it deals damage (of <see cref="DamageType"/>): every weapon and innate attack, and spells with a damage,
    /// weapon blow (Momentum Strike, Dash Strike), push, pull or slide effect (collisions), Gravity Well, Drop or Orbit Lock.
    /// Overheated and Frostbite downgrade only these (Rulebook §7).
    /// </summary>
    public bool DealsDamage => IsAttack || Spell?.Effects.Any(e =>
        e is DamageEffect or MomentumStrikeEffect or DashEffect or PushEffect or PullEffect or SlideEffect or GravityWellEffect
            or DropEffect or OrbitLockEffect) == true;

    /// <summary>
    /// A weapon that runs on charge (the Electric Wand, Rulebook §8): each use spends one Charged from the user or a unit
    /// within this many cells — the user's own first, then the nearest (<c>Magic.ChargedWeapon</c>); null = none.
    /// </summary>
    public int? ChargeReach { get; init; }

    /// <summary>True for abilities offered as reactions (never used with a command).</summary>
    public bool IsReaction => Cost == AbilityCost.Reaction;
}
