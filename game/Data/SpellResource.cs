using Crpg.Core.Abilities;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Spell content (PROJECT_SPEC §4.5, Rulebook §9) edited as <c>content/spells/*.tres</c>; mapped by <see cref="ContentMapper"/>.</summary>
[GlobalClass]
public partial class SpellResource : Resource
{
    /// <summary>Identity, unique within a unit (e.g. <c>push</c>).</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>UI text.</summary>
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";

    /// <summary>School (action bar group).</summary>
    [Export] public SpellSchool School { get; set; }

    /// <summary>Minimum octagonal distance to the target.</summary>
    [Export] public int MinRange { get; set; } = 1;

    /// <summary>Maximum octagonal distance to the target.</summary>
    [Export] public int MaxRange { get; set; } = 1;

    /// <summary>Whether the target must be visible.</summary>
    [Export] public bool RequiresLineOfSight { get; set; } = true;

    /// <summary>What may be targeted.</summary>
    [Export] public TargetRule TargetRule { get; set; }

    /// <summary>Action tokens, or the reaction (reaction spells are never clicked; Rulebook §5.2).</summary>
    [Export] public AbilityCost Cost { get; set; }

    /// <summary>Action tokens a cast costs (1–3, the school tables); 0 for reactions.</summary>
    [Export] public int CostTokens { get; set; }

    /// <summary>The attribute its d20 adds (the Attack column): Finesse, Intellect, or None (no roll; Rulebook §2.2).</summary>
    [Export] public AttackAttribute AttackAttribute { get; set; }

    /// <summary>The type of the damage it deals, collisions included (Rulebook §2.3).</summary>
    [Export] public DamageType DamageType { get; set; }

    /// <summary>Mana paid on every cast (Rulebook §9.2).</summary>
    [Export] public int CostMana { get; set; }

    /// <summary>Kinetic paid on every cast; Kinetic and Gravity schools only.</summary>
    [Export] public int CostKinetic { get; set; }

    /// <summary>
    /// Spend the caster's kinetic in whole steps of <see cref="CostKinetic"/>, as many as it has (Momentum Strike); the
    /// rest stays. Kinetic school only.
    /// </summary>
    [Export] public bool SpendKineticInSteps { get; set; }

    /// <summary>Heat paid on every cast, Thermal school only (Rulebook §9.5: Fire Bolt 1, Inferno 6); 0 = mana only.</summary>
    [Export] public int CostHeat { get; set; }

    /// <summary>
    /// Draw N (Rulebook §9.7): one Charged from each of N units within 2 — the caster's own, any side's — on every cast,
    /// Electric and Waves schools only (Jolt, Paralyze: 1). 0 = none.
    /// </summary>
    [Export] public int CostDraw { get; set; }

    /// <summary>Catalyst spent on every cast, Chemistry school only (Acid Flask: 1; Rulebook §9.8); 0 = none.</summary>
    [Export] public int CostCatalyst { get; set; }

    /// <summary>Solvent spent on every cast, Chemistry school only (Toxic Cloud: 2; Rulebook §9.8); 0 = none.</summary>
    [Export] public int CostSolvent { get; set; }

    /// <summary>Precipitate spent on every cast, Chemistry school only (Panacea: 2; Rulebook §9.8); 0 = none.</summary>
    [Export] public int CostPrecipitate { get; set; }

    /// <summary>
    /// The Mana it costs instead of <see cref="CostMana"/> while <see cref="CheapWhen"/> holds (Refine: 1 near heat;
    /// Rulebook §16); −1 = no discount.
    /// </summary>
    [Export] public int CheapMana { get; set; } = -1;

    /// <summary>
    /// The action tokens it costs instead of <see cref="Tokens"/> while <see cref="CheapWhen"/> holds (Crystallize: 1 near
    /// ice or Chilled; Rulebook §16); 0 = no discount.
    /// </summary>
    [Export] public int CheapTokens { get; set; }

    /// <summary>When <see cref="CheapMana"/> / <see cref="CheapTokens"/> apply: near heat or near cold (Rulebook §16).</summary>
    [Export] public CostDiscount CheapWhen { get; set; }

    /// <summary>The cost includes the target's <see cref="TargetCondition"/>, spent whatever the roll (Flare, Rulebook §15).</summary>
    [Export] public bool SpendsTargetCondition { get; set; }

    /// <summary>
    /// A sound spell (Rulebook §15: Resonant Pulse, Thunderclap, Hush): walls don't shelter its area and it can be cast
    /// while Blind. Give it <c>RequiresLineOfSight = false</c> too.
    /// </summary>
    [Export] public bool Sound { get; set; }

    /// <summary>A condition the caster gains after every cast (Bend Light, Shroud: <c>charged</c>); empty = none.</summary>
    [Export] public string CasterCondition { get; set; } = "";

    /// <summary>The area never affects the caster (Resonant Pulse: every other unit, Rulebook §15).</summary>
    [Export] public bool SparesCaster { get; set; }

    /// <summary>The area affects only the caster's enemies (Sweep: every enemy within 1, Rulebook §10).</summary>
    [Export] public bool EnemiesOnly { get; set; }

    /// <summary>The area affects only the caster and its allies (Panacea, Rulebook §16).</summary>
    [Export] public bool AlliesOnly { get; set; }

    /// <summary>
    /// The caster chooses the units the spell affects (Levitate in its area, Drop among the Levitated; Rulebook §11).
    /// </summary>
    [Export] public bool ChoosesUnits { get; set; }

    /// <summary>The area affects only units with this condition (e.g. <c>scorched</c>; no content uses it now); empty = all.</summary>
    [Export] public string AreaCondition { get; set; } = "";

    /// <summary>Area of effect (Flashpoint: Radius; Endothermic Cone: Cone); None = a single target. Area spells target a cell.</summary>
    [Export] public SpellAreaShape AreaShape { get; set; }

    /// <summary>The area's radius or cone length (Flashpoint 1, Endothermic Cone 3).</summary>
    [Export] public int AreaSize { get; set; } = 1;

    /// <summary>Condition the target must have (Detonate: <c>overheated</c>, Shatter: <c>frostbite</c>); empty = none.</summary>
    [Export] public string TargetCondition { get; set; } = "";

    /// <summary>
    /// Lightning (Electric, Rulebook §14): the condition it travels through (<c>charged</c>) — every unit it
    /// hits loses it (Wet conducts too); empty = not lightning.
    /// </summary>
    [Export] public string Conductor { get; set; } = "";

    /// <summary>
    /// A Hit grounds a Charged target (Thunderbolt, Paralyze, Rulebook §9.7): it loses Charged and gets a heating effect.
    /// Lightning (<see cref="Conductor"/>) always grounds.
    /// </summary>
    [Export] public bool Grounds { get; set; }

    /// <summary>
    /// Arc Discharge (Rulebook §14): after a Hit, jumps to a Charged or Wet enemy within this many cells of the last unit
    /// hit (2); 0 = none.
    /// </summary>
    [Export] public int JumpRange { get; set; }

    /// <summary>Arc Discharge: most jumps after the first target (3).</summary>
    [Export] public int MaxJumps { get; set; }

    /// <summary>Arc Discharge: each jump's damage dice (<c>1d6</c>; + Might), rolled with its own d20; empty = none.</summary>
    [Export] public string JumpDamage { get; set; } = "";

    /// <summary>The spell takes a second unit target (Conduit Line, Forked Spark; Rulebook §14).</summary>
    [Export] public bool SecondTarget { get; set; }

    /// <summary>The two targets must be within this distance of each other (Forked Spark: 3); 0 = no limit.</summary>
    [Export] public int PairRange { get; set; }

    /// <summary>
    /// Spell tier (Rulebook §9.1): 1–5 basic Tiers I–V, 6–8 advanced A‑I–A‑III; heroes know it from the tier's level.
    /// 0 = no tier (always known).
    /// </summary>
    [Export] public int Tier { get; set; }

    /// <summary>Each cast spends one <see cref="AmmoType"/> from the Ammunition slot, hit or miss (Fling: Shot).</summary>
    [Export] public bool UsesAmmunition { get; set; }

    /// <summary>The ammunition spent when <see cref="UsesAmmunition"/> is set.</summary>
    [Export] public Crpg.Core.Items.AmmoType AmmoType { get; set; }

    /// <summary>Effects in order.</summary>
    [Export] public Godot.Collections.Array<SpellEffectResource> Effects { get; set; } = [];

    /// <summary>Presentation key (animation / VFX lookup); no gameplay effect.</summary>
    [Export] public string VisualId { get; set; } = "";

    /// <summary>Action bar icon; null shows the name.</summary>
    [Export] public Texture2D? Icon { get; set; }
}
