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

    /// <summary>Melee (touch) or ranged (missile): the defense used against it and the melee / ranged rules that apply.</summary>
    [Export] public Delivery Delivery { get; set; }

    /// <summary>What may be targeted.</summary>
    [Export] public TargetRule TargetRule { get; set; }

    /// <summary>Action tokens, or the reaction (reaction spells are never clicked; Rulebook §5.2).</summary>
    [Export] public AbilityCost Cost { get; set; }

    /// <summary>Action tokens a cast costs (1–3, the school tables); ignored for reactions.</summary>
    [Export] public int Tokens { get; set; } = 1;

    /// <summary>The attribute its d20 adds (the Attack column): Finesse, Intellect, or None (no roll; Rulebook §2.2).</summary>
    [Export] public AttackAttribute AttackAttribute { get; set; }

    /// <summary>The type of the damage it deals, collisions included (Rulebook §2.3).</summary>
    [Export] public DamageType DamageType { get; set; }

    /// <summary>Mana paid on every cast (Rulebook §9.2).</summary>
    [Export] public int CostMana { get; set; }

    /// <summary>Kinetic paid on every cast; Kinetic and Gravity schools only (0 for Thermal spells).</summary>
    [Export] public int CostKinetic { get; set; }

    /// <summary>
    /// Spend <b>all</b> the caster's kinetic, with <see cref="CostKinetic"/> as the minimum (Momentum Strike); Kinetic
    /// school only.
    /// </summary>
    [Export] public bool SpendAllKinetic { get; set; }

    /// <summary>Consequence on the caster's thermal after the cast, hit or miss (Thermal Bolt −3, Ice Grasp +3); only for spells with no <see cref="CostThermal"/>.</summary>
    [Export] public int CasterThermal { get; set; }

    /// <summary>
    /// Heat (+) or cold (−) paid on every cast, Thermal school only (Rulebook §9.5): Flashpoint +4 needs thermal ≥ +4 and
    /// takes 4 heat; Cryo Barrier −4 needs ≤ −4 and takes 4 cold. 0 = none. A spell that pays thermal has no
    /// <see cref="CasterThermal"/>.
    /// </summary>
    [Export] public int CostThermal { get; set; }

    /// <summary>
    /// Wet cells near the caster taken on every cast, Flow school only (Rulebook §4.9): Water Lash 1, Tidal Wave 2. 0 = an
    /// air spell (mana only).
    /// </summary>
    [Export] public int CostWater { get; set; }

    /// <summary>Take up to <see cref="CostWater"/>, needing at least 1 (Draw Water).</summary>
    [Export] public bool WaterUpTo { get; set; }

    /// <summary>
    /// Plain ground cells within 1 of the caster taken on every cast, Matter school only (Rulebook §16): they become
    /// rubble. 0 = mana only (Fracture).
    /// </summary>
    [Export] public int CostStone { get; set; }

    /// <summary>
    /// Spend one Charged — the caster's or a unit's within 2 — on every cast, Light school only (Rulebook §15: Searing
    /// Beam, Luminous Aura, Mirage).
    /// </summary>
    [Export] public bool CostCharged { get; set; }

    /// <summary>
    /// Reagents spent from the caster's bag on every cast, Chemistry school only (Rulebook §8.5): one entry per Reagent
    /// (Smoke Pot: Naphtha and Lime). Empty = none.
    /// </summary>
    [Export] public Godot.Collections.Array<ReagentResource> CostReagents { get; set; } = [];

    /// <summary>Rubble cells within 1 of the caster harvested on every cast (Refine: 2, Rulebook §17); 0 = none.</summary>
    [Export] public int CostRubble { get; set; }

    /// <summary>The cost includes the target's <see cref="TargetCondition"/>, spent whatever the roll (Flare, Rulebook §15).</summary>
    [Export] public bool SpendsTargetCondition { get; set; }

    /// <summary>A condition the caster gains after every cast (Bend Light, Shroud: <c>charged</c>); empty = none.</summary>
    [Export] public string CasterCondition { get; set; } = "";

    /// <summary>The area never affects the caster (Tremor: every other unit, Rulebook §16).</summary>
    [Export] public bool SparesCaster { get; set; }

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
    /// Arc Discharge (Rulebook §14): after a Hit, jumps to a Charged or Wet enemy within this many cells of the last unit
    /// hit (2); 0 = none.
    /// </summary>
    [Export] public int JumpRange { get; set; }

    /// <summary>Arc Discharge: most jumps after the first target (3).</summary>
    [Export] public int MaxJumps { get; set; }

    /// <summary>Arc Discharge: each jump's damage dice (<c>1d6</c>; + Might), rolled with its own d20; empty = none.</summary>
    [Export] public string JumpDamage { get; set; } = "";

    /// <summary>The spell takes a second unit target (Conduit Line, Rulebook §14; Shift Mass, §11).</summary>
    [Export] public bool SecondTarget { get; set; }

    /// <summary>The two targets must be within this distance of each other (Shift Mass: 6); 0 = no limit.</summary>
    [Export] public int PairRange { get; set; }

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
