using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>Unit and ability content for tests, including the roster (Rulebook §19, §3).</summary>
public static class TestContent
{
    /// <summary>Melee 1, 1d6+2 (test ability; content dice carry no bonus).</summary>
    public static readonly AbilityDefinition Strike = Melee("strike", "1d6+2");

    /// <summary>Ranged 2–6, 1d6.</summary>
    public static readonly AbilityDefinition Bow = Ranged("bow", 2, 6, "1d6");

    /// <summary>Ranged 2–6, 1d6.</summary>
    public static readonly AbilityDefinition Spear = Ranged("spear", 2, 6, "1d6");

    /// <summary>Longsword: Slash (melee 1, 1d8).</summary>
    public static readonly WeaponDefinition Longsword = Weapon("longsword", Melee("slash", "1d8"));

    /// <summary>Javelin (two-handed): Thrust (melee 1, 1d8) or Hurl (ranged 2–6, 1d6; the javelin is lost).</summary>
    public static readonly WeaponDefinition Javelin = Weapon("javelin",
        Melee("thrust", "1d8", DamageType.Physical),
        Ranged("hurl", 2, 6, "1d6", DamageType.Physical) with { ConsumesWeapon = true, VisualId = "javelin" })
        with { TwoHanded = true };

    /// <summary>Recurve Bow (two-handed): Shoot (ranged 2–8, 1d6, spends an arrow).</summary>
    public static readonly WeaponDefinition RecurveBow = Weapon("recurve_bow",
        Ranged("shoot", 2, 8, "1d6", DamageType.Physical) with { Ammunition = AmmoType.Arrow }) with { TwoHanded = true };

    /// <summary>Dagger: Stab (melee 1, 1d4).</summary>
    public static readonly WeaponDefinition Dagger = Weapon("dagger", Melee("stab", "1d4", DamageType.Physical));

    /// <summary>Arrow: plain ammunition.</summary>
    public static readonly AmmunitionDefinition Arrow = new("arrow", "Arrow", AmmoType.Arrow, []);

    /// <summary>Thermite Arrow: on a Hit, a heating effect on the target (Rulebook §8).</summary>
    public static readonly AmmunitionDefinition ThermiteArrow =
        new("thermite_arrow", "Thermite Arrow", AmmoType.Arrow, [new HeatingEffect()]);

    /// <summary>Scraps: plain shot for Fling (Rulebook §10).</summary>
    public static readonly AmmunitionDefinition Scraps = new("scraps", "Scraps", AmmoType.Shot, []);

    /// <summary>Lead Slug: shot that adds 1d4 to the damage roll (Rulebook §10).</summary>
    public static readonly AmmunitionDefinition LeadSlug =
        new("lead_slug", "Lead Slug", AmmoType.Shot, []) { BonusDamage = DiceExpression.Parse("1d4") };

    /// <summary>Scimitar: Slash (melee 1, 1d6).</summary>
    public static readonly WeaponDefinition Scimitar = Weapon("scimitar", Melee("slash", "1d6"));

    /// <summary>Vanguard: MIG 3 FIN 3 INT 0 RES 2, base 18 HP / Defense 15; Longsword in hand, Javelin carried.</summary>
    public static readonly UnitDefinition Vanguard =
        MakeUnit("vanguard", 18, 15, new Attributes(3, 3, 0, 2), UnitDefinition.Carry(Longsword, Javelin));

    /// <summary>
    /// Emberwarden: MIG 2 FIN 4 INT 1 RES 1, base 13 HP / Defense 11; Recurve Bow in hand, 20 Arrows loaded; Dagger and 10 Thermite Arrows
    /// in the bag.
    /// </summary>
    public static readonly UnitDefinition Emberwarden = MakeUnit("emberwarden", 13, 11, new Attributes(2, 4, 1, 1),
        [new(RecurveBow), new(Dagger), new(Arrow, 20), new(ThermiteArrow, 10)]);

    /// <summary>Ash-Kin Marauder: MIG 2 FIN 4 INT 0 RES 2, base 6 HP / Defense 11; Scimitar in hand, Javelin carried.</summary>
    public static readonly UnitDefinition AshKinMarauder =
        MakeUnit("ash_kin_marauder", 6, 11, new Attributes(2, 4, 0, 2), UnitDefinition.Carry(Scimitar, Javelin));

    /// <summary>Ash-Kin Skirmisher: MIG 2 FIN 4 INT 0 RES 2, base 2 HP / Defense 11; Recurve Bow with 20 Arrows, Dagger in the bag.</summary>
    public static readonly UnitDefinition AshKinSkirmisher =
        MakeUnit("ash_kin_marauder-emberwarden", 2, 11, new Attributes(2, 4, 0, 2), [new(RecurveBow), new(Dagger), new(Arrow, 20)]);

    /// <summary>
    /// Push (Rulebook §10): melee touch 1, OtherUnit, 4 kinetic and 1 mana, 4 cells, collision 2d6 + Might; on a Graze the
    /// caster slides back 2.
    /// </summary>
    public static readonly AbilityDefinition Push = WithTokens(2, Spell(
        "push", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.OtherUnit, "2d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 4, 1), new PushEffect(4, DiceExpression.Parse("2d6"), 2)));

    /// <summary>
    /// Lab bolt (no Heat cost, so any test caster can cast it): ranged 2–6, Enemy, 2 tokens, 2 mana, Intellect; 1d6 + Might
    /// Fire and a heating effect. Content Fire Bolt is <see cref="FireBolt"/>.
    /// </summary>
    public static readonly AbilityDefinition LabBolt = WithIntellect(WithTokens(2, Spell(
        "lab_bolt", SpellSchool.Thermal, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ManaCost(2), new DamageEffect(DiceExpression.Parse("1d6")), new HeatingEffect()))) with
    {
        DamageType = DamageType.Fire,
    };

    /// <summary>Fire Bolt (Rulebook §12): ranged 2–6, Enemy, 1 Heat and 1 mana; 1d8 + Might Fire and a heating effect.</summary>
    public static readonly AbilityDefinition FireBolt = WithIntellect(WithTokens(2, Spell(
        "fire_bolt", SpellSchool.Thermal, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d8",
        new ResourceAndManaCost(EnergyKind.Heat, 1, 1), new DamageEffect(DiceExpression.Parse("1d8")), new HeatingEffect())))
        with { DamageType = DamageType.Fire };

    /// <summary>
    /// Ice Grasp (Rulebook §12): melee touch 1, Enemy, 1 mana; 1d8 + Might Ice and a chilling effect; the caster gains 3 Heat
    /// (Graze 1).
    /// </summary>
    public static readonly AbilityDefinition IceGrasp = WithIntellect(WithTokens(2, Spell(
        "ice_grasp", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d8",
        new ManaCost(1), new DamageEffect(DiceExpression.Parse("1d8")), new ChillingEffect(), new GainHeatEffect(3)))) with
    {
        DamageType = DamageType.Ice,
    };

    /// <summary>
    /// Fling (Rulebook §10): ranged 2–6, Enemy, 2 kinetic and 1 mana, spends one shot; 1d6 + Might damage (+ the shot's bonus).
    /// </summary>
    public static readonly AbilityDefinition Fling = WithTokens(2, Spell(
        "fling", SpellSchool.Kinetic, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), new DamageEffect(DiceExpression.Parse("1d6")))
        with { Ammunition = AmmoType.Shot });

    /// <summary>Surge (Rulebook §10): ◆, self, 2 kinetic and 1 mana; +2 movement points this turn.</summary>
    public static readonly AbilityDefinition Surge = Spell(
        "surge", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), new SurgeEffect(2)) with { Cost = AbilityCost.Tokens };

    /// <summary>Momentum Strike (Rulebook §10): melee 1, Enemy, kinetic in steps of 3 (at least one) and 1 mana; weapon damage + 1d4 per 3 kinetic.</summary>
    public static readonly AbilityDefinition MomentumStrike = WithTokens(2, Spell(
        "momentum_strike", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d1",
        new KineticStepsAndManaCost(3, 1), new MomentumStrikeEffect(3, DiceExpression.Parse("1d4"))));

    /// <summary>Arrest (Rulebook §10): melee touch 1, Enemy, 3 kinetic and 1 mana; the target is Arrested.</summary>
    public static readonly AbilityDefinition Arrest = Spell(
        "arrest", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), new ApplyConditionEffect("arrested"));

    /// <summary>Accelerate (Rulebook §10): 1 token, you or an ally within 6, 2 kinetic and 1 mana, no roll; Accelerated.</summary>
    public static readonly AbilityDefinition Accelerate = Spell(
        "accelerate", SpellSchool.Kinetic, Delivery.Ranged, 0, 6, TargetRule.SelfOrAlly, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), new ApplyConditionEffect("accelerated"))
        with { Attack = AttackAttribute.None };

    /// <summary>Brace (Rulebook §10): 1 token, self, 1 mana; Braced until the start of the caster's next turn.</summary>
    public static readonly AbilityDefinition Brace = Spell(
        "brace", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), new ApplyConditionEffect("braced")) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Knockback (Rulebook §10): 2 tokens, melee 1, an enemy, 3 kinetic and 1 mana; a melee weapon blow, then a shove of 2
    /// cells away (collision 1d6 + Might); a Graze deals half and doesn't shove.
    /// </summary>
    public static readonly AbilityDefinition Knockback = WithTokens(2, Spell(
        "knockback", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), new WeaponStrikeEffect(),
        new PushEffect(2, DiceExpression.Parse("1d6"), 0, GrazeShoves: false)));

    /// <summary>Sweep (Rulebook §10): 3 tokens, every enemy within 1, 4 kinetic and 2 mana; a melee weapon blow on each.</summary>
    public static readonly AbilityDefinition Sweep = AroundSelf(enemiesOnly: true, WithTokens(3, Spell(
        "sweep", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 4, 2), new WeaponStrikeEffect())));

    /// <summary>
    /// Ricochet (Rulebook §10): 2 tokens, ranged 2–6 at an enemy, 3 kinetic, 2 mana and a shot; 1d6 + Might + the shot's
    /// bonus; on a Hit it bounces to another enemy within 3 of the first for 1d6 + Might.
    /// </summary>
    public static readonly AbilityDefinition Ricochet = WithTokens(2, Spell(
        "ricochet", SpellSchool.Kinetic, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 2), new DamageEffect(DiceExpression.Parse("1d6")),
        new BounceEffect(3, DiceExpression.Parse("1d6"))) with { Ammunition = AmmoType.Shot });

    /// <summary>
    /// Dash Strike (Rulebook §10): 2 tokens, an enemy 2–5 away in a straight line, 4 kinetic and 2 mana; the caster dashes
    /// up to 4 cells to it, then a melee weapon blow, +1d6 after a dash of 2 or more.
    /// </summary>
    public static readonly AbilityDefinition DashStrike = WithTokens(2, Spell(
        "dash_strike", SpellSchool.Kinetic, Delivery.Melee, 2, 5, TargetRule.Enemy, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 4, 2), new DashEffect(4, DiceExpression.Parse("1d6"), 2))
        with { RequiresLineOfSight = false });

    /// <summary>Shockwave (Rulebook §10): 3 tokens, every other unit within 1, 5 kinetic and 2 mana; shoved 2 (Graze 1), collision 2d6.</summary>
    public static readonly AbilityDefinition Shockwave = AroundSelf(enemiesOnly: false, WithTokens(3, Spell(
        "shockwave", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 5, 2), new PushEffect(2, DiceExpression.Parse("2d6"), 0))));

    /// <summary>
    /// Juggernaut (Rulebook §10): 3 tokens, a free cell 1–6 away in a straight line, 6 kinetic and 3 mana; each enemy passed:
    /// 2d6 + Might and a slide of 1 aside (collision 1d6 + Might).
    /// </summary>
    public static readonly AbilityDefinition Juggernaut = WithTokens(3, Spell(
        "juggernaut", SpellSchool.Kinetic, Delivery.Melee, 1, 6, TargetRule.Cell, "2d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 6, 3), new ChargeEffect(6), new DamageEffect(DiceExpression.Parse("2d6")),
        new SlideEffect(1, DiceExpression.Parse("1d6"), AddsMight: true)) with { RequiresLineOfSight = false });

    /// <summary>
    /// Haste (Rulebook §10): 1 token, self, 6 kinetic and 3 mana; up to 2 spent tokens come back, for Strides and weapon
    /// attacks only.
    /// </summary>
    public static readonly AbilityDefinition Haste = Spell(
        "haste", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 6, 3), new RestoreTokensEffect(2)) with { Attack = AttackAttribute.None };

    /// <summary>A lab <see cref="Haste"/> that costs no kinetic.</summary>
    public static readonly AbilityDefinition LabHaste =
        Haste with { Spell = Haste.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 0, 3) } };

    /// <summary>Deflect (Rulebook §10): reaction, the caster or an adjacent ally hit by a projectile; +4 Defense against it.</summary>
    public static readonly AbilityDefinition Deflect = Spell(
        "deflect", SpellSchool.Kinetic, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), new DeflectEffect(4)) with { Cost = AbilityCost.Reaction };

    /// <summary>
    /// Frost Tip (Rulebook §12): 1 token, self, 1 mana, no roll; the caster's next physical projectile: on a Hit a chilling
    /// effect and 2 Heat, on a Graze 1 Heat.
    /// </summary>
    public static readonly AbilityDefinition FrostTip = Spell(
        "frost_tip", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), new ApplyConditionEffect("frost_tip"), new GainHeatEffect(2)) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Kindle (Rulebook §12): 2 tokens, ranged 2–8 at a cell, 1 Heat and 1 mana, Intellect; a heating effect, no damage (an
    /// enemy there is rolled against; an empty cell is heated without a roll).
    /// </summary>
    public static readonly AbilityDefinition Kindle = WithIntellect(WithTokens(2, Spell(
        "kindle", SpellSchool.Thermal, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d1",
        new ResourceAndManaCost(EnergyKind.Heat, 1, 1), new HeatingEffect()))) with { DamageType = DamageType.Fire };

    /// <summary>
    /// Siphon Heat (Rulebook §12): 1 token, a cell 0–4, 1 mana, no roll; ends a unit's Overheated (3 Heat) or Scorched
    /// (2 Heat), or puts out a burning cell (2 Heat).
    /// </summary>
    public static readonly AbilityDefinition SiphonHeat = Spell(
        "siphon_heat", SpellSchool.Thermal, Delivery.Ranged, 0, 4, TargetRule.Cell, "1d1",
        new ManaCost(1), new SiphonHeatEffect(2, 3)) with { Attack = AttackAttribute.None };

    /// <summary>Detonate (Rulebook §12): ranged 2–6, only an Overheated enemy, 2 Heat and 2 mana; 3d6 + Might Fire, ends Overheated.</summary>
    public static readonly AbilityDefinition Detonate = WithIntellect(RequireTargetCondition("overheated", WithTokens(2, Spell(
        "detonate", SpellSchool.Thermal, Delivery.Ranged, 2, 6, TargetRule.Enemy, "3d6",
        new ResourceAndManaCost(EnergyKind.Heat, 2, 2), new DamageEffect(DiceExpression.Parse("3d6")),
        new RemoveConditionEffect("overheated", OnGraze: true))))) with { DamageType = DamageType.Fire };

    /// <summary>
    /// Shatter (Rulebook §12): melee 1, only a Frostbitten enemy, 2 mana; 3d6 + Might Ice, ends Frostbite, the caster gains
    /// 2 Heat on a Hit.
    /// </summary>
    public static readonly AbilityDefinition Shatter = WithIntellect(RequireTargetCondition("frostbite", WithTokens(2, Spell(
        "shatter", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.Enemy, "3d6",
        new ManaCost(2), new DamageEffect(DiceExpression.Parse("3d6")), new RemoveConditionEffect("frostbite", OnGraze: true),
        new GainHeatEffect(2))))) with { DamageType = DamageType.Ice };

    /// <summary>
    /// Cryo Snap (Rulebook §12): reaction after an enemy's melee attack Hits or Grazes the caster, 1 mana; the attacker
    /// receives a chilling effect, the caster gains 2 Heat.
    /// </summary>
    public static readonly AbilityDefinition CryoSnap = Spell(
        "cryo_snap", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), new CryoSnapEffect(2)) with { Cost = AbilityCost.Reaction, Attack = AttackAttribute.None };

    /// <summary>
    /// Searing Weapon (Rulebook §12): 1 token, self, 2 Heat and 1 mana; until the end of the turn its weapon Hits deal +1d4
    /// Fire and apply a heating effect.
    /// </summary>
    public static readonly AbilityDefinition SearingWeapon = Spell(
        "searing_weapon", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ResourceAndManaCost(EnergyKind.Heat, 2, 1), new ApplyConditionEffect("searing_weapon"))
        with { Attack = AttackAttribute.None };

    /// <summary>
    /// Flashpoint (Rulebook §12): ranged 3–8 at a cell, 5 Heat and 3 mana; radius 2: 3d6 + Might Fire and apply Scorched on
    /// every unit hit (a roll per unit); ignites the oil there and boils up to 2 chosen wet cells.
    /// </summary>
    public static readonly AbilityDefinition Flashpoint = WithIntellect(WithTokens(3, WithArea(new RadiusArea(2), Spell(
        "flashpoint", SpellSchool.Thermal, Delivery.Ranged, 3, 8, TargetRule.Cell, "3d6",
        new ResourceAndManaCost(EnergyKind.Heat, 5, 3), new DamageEffect(DiceExpression.Parse("3d6")), new HeatingEffect(),
        new ChosenBoilEffect(2))))) with { DamageType = DamageType.Fire };

    /// <summary>
    /// Endothermic Cone (Rulebook §12): melee 1–3 at a cell (the cone's direction), 3 mana; a radius-3 cone: 1d6 + Might Ice
    /// and a chilling effect on every unit hit; the caster gains 1 Heat per unit Hit (at most 4).
    /// </summary>
    public static readonly AbilityDefinition EndothermicCone = WithIntellect(WithTokens(3, WithArea(new ConeArea(3), Spell(
        "endothermic_cone", SpellSchool.Thermal, Delivery.Melee, 1, 3, TargetRule.Cell, "1d6",
        new ManaCost(3), new DamageEffect(DiceExpression.Parse("1d6")), new ChillingEffect(), new GainHeatEffect(1, 4, 2)))))
        with { DamageType = DamageType.Ice };

    /// <summary>
    /// Flame Line (Rulebook §12): 2 tokens, a line of 4 cells toward a cell 1–4 away, 3 Heat and 2 mana, no roll; the cells
    /// burn for 2 round ends and units on them burn at once; a unit burns from the line at most twice.
    /// </summary>
    public static readonly AbilityDefinition FlameLine = WithTokens(2, WithArea(new LineArea(4), Spell(
        "flame_line", SpellSchool.Thermal, Delivery.Melee, 1, 4, TargetRule.Cell, "1d1",
        new ResourceAndManaCost(EnergyKind.Heat, 3, 2), new BurnCellsEffect(2, BurnsNow: true, MaxBurns: 2))))
        with { Attack = AttackAttribute.None, DamageType = DamageType.Fire };

    /// <summary>
    /// Inferno (Rulebook §12): 3 tokens, ranged 3–8 at a cell, 6 Heat and 4 mana; radius 1: 3d6 + Might Fire and apply
    /// Scorched on every unit hit, then every cell in the area burns for 2 round ends.
    /// </summary>
    public static readonly AbilityDefinition Inferno = WithIntellect(WithTokens(3, WithArea(new RadiusArea(1), Spell(
        "inferno", SpellSchool.Thermal, Delivery.Ranged, 3, 8, TargetRule.Cell, "3d6",
        new ResourceAndManaCost(EnergyKind.Heat, 6, 4), new DamageEffect(DiceExpression.Parse("3d6")), new HeatingEffect(),
        new BurnCellsEffect(2))))) with { DamageType = DamageType.Fire };

    /// <summary>
    /// Absolute Zero (Rulebook §12): ranged 1–4 at an enemy, 4 mana; 2d8 + Might Ice and a chilling effect; the caster gains
    /// 2 Heat (Graze 1).
    /// </summary>
    public static readonly AbilityDefinition AbsoluteZero = WithIntellect(WithTokens(2, Spell(
        "absolute_zero", SpellSchool.Thermal, Delivery.Ranged, 1, 4, TargetRule.Enemy, "2d8",
        new ManaCost(4), new DamageEffect(DiceExpression.Parse("2d8")), new ChillingEffect(), new GainHeatEffect(2))))
        with { DamageType = DamageType.Ice };

    /// <summary>
    /// Frost Nova (Rulebook §12): 3 tokens, self, 4 mana; every other unit within 2 (allies too): 2d6 + Might Ice and apply
    /// Chilled; the caster gains 2 Heat, plus 1 per unit Hit or Grazed (at most 4).
    /// </summary>
    public static readonly AbilityDefinition FrostNova = WithIntellect(WithTokens(3, Spell(
        "frost_nova", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "2d6",
        new ManaCost(4), new DamageEffect(DiceExpression.Parse("2d6")), new ChillingEffect(), new GainHeatEffect(1, 4, 2))))
        is var nova
        ? nova with { DamageType = DamageType.Ice, Spell = nova.Spell! with { Area = new RadiusArea(2), SparesCaster = true } }
        : nova;

    /// <summary>
    /// Lab spell for an area that reaches only some units (<c>AreaCondition</c>, <c>EnemiesOnly</c>) with damage that adds
    /// no Might: ranged 2–8 at a cell, 4 Heat and 3 mana, no roll; every Scorched enemy within 3 takes 1d6 Fire (no Might)
    /// and apply Scorched, which overloads it.
    /// </summary>
    public static readonly AbilityDefinition ScorchedBurst = OnScorchedEnemies(WithTokens(3, WithArea(new RadiusArea(3), Spell(
        "lab_scorched_burst", SpellSchool.Thermal, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d6",
        new ResourceAndManaCost(EnergyKind.Heat, 4, 3), new DamageEffect(DiceExpression.Parse("1d6")) { AddsMight = false },
        new HeatingEffect())))) with { Attack = AttackAttribute.None, DamageType = DamageType.Fire };

    /// <summary>Spark (Rulebook §14): ranged 2–6 at an enemy, 1 mana; 1d6 + Might and the target becomes Charged.</summary>
    public static readonly AbilityDefinition Spark = WithIntellect(Spell(
        "spark", SpellSchool.Electric, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ManaCost(1), new DamageEffect(DiceExpression.Parse("1d6")), new ApplyConditionEffect("charged")));

    /// <summary>
    /// Arc Discharge (Rulebook §14): ranged 2–8 at an enemy, 3 mana; 2d6 + Might; on a Hit, up to 3 jumps to a Charged or Wet
    /// enemy within 2 of the last one hit, each rolled for 1d6 + Might; every unit hit is grounded.
    /// </summary>
    public static readonly AbilityDefinition ArcDischarge = WithIntellect(WithTokens(2, Lightning(Spell(
        "arc_discharge", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.Enemy, "2d6",
        new ManaCost(3), new DamageEffect(DiceExpression.Parse("2d6"))), jumpRange: 2)));

    /// <summary>
    /// Magnetic Outburst (Rulebook §14): 2 tokens, self, radius 3, 2 mana, no roll; you and every unit in the area become
    /// Charged.
    /// </summary>
    public static readonly AbilityDefinition MagneticOutburst = WithTokens(2, WithArea(new RadiusArea(3), Spell(
        "magnetic_outburst", SpellSchool.Electric, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(2), new ApplyConditionEffect("charged")))) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Static Charge (Rulebook §14): 1 token, any unit within 0–4, 1 mana, INT; the target becomes Charged (an enemy is
    /// rolled against, you or an ally always succeeds).
    /// </summary>
    public static readonly AbilityDefinition StaticCharge = WithIntellect(Spell(
        "static_charge", SpellSchool.Electric, Delivery.Ranged, 0, 4, TargetRule.AnyUnit, "1d1",
        new ManaCost(1), new ApplyConditionEffect("charged")));

    /// <summary>Shock (Rulebook §14): melee at an enemy, 1 mana; 1d8 + Might and the target becomes Charged.</summary>
    public static readonly AbilityDefinition Shock = WithIntellect(WithTokens(2, Spell(
        "shock", SpellSchool.Electric, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d8",
        new ManaCost(1), new DamageEffect(DiceExpression.Parse("1d8")), new ApplyConditionEffect("charged"))));

    /// <summary>
    /// Forked Spark (Rulebook §14): ranged 2–6 at two enemies within 3 of each other, 2 mana; 1d6 + Might to each, rolled
    /// separately, and Charged.
    /// </summary>
    public static readonly AbilityDefinition ForkedSpark = WithIntellect(WithTokens(2, Spell(
        "forked_spark", SpellSchool.Electric, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ManaCost(2), new DamageEffect(DiceExpression.Parse("1d6")), new ApplyConditionEffect("charged")))) is var fork
        ? fork with { Spell = fork.Spell! with { SecondTarget = true, PairRange = 3 } }
        : null!;

    /// <summary>
    /// Electric Boost (Rulebook §14): 1 token, the caster or an ally within 6 that is Charged, 1 mana + its Charged, no roll;
    /// it becomes Boosted (one more action token next turn).
    /// </summary>
    public static readonly AbilityDefinition ElectricBoost = Spell(
        "electric_boost", SpellSchool.Electric, Delivery.Ranged, 0, 6, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), new ApplyConditionEffect("boosted")) is var clock
        ? clock with
        {
            Attack = AttackAttribute.None,
            Spell = clock.Spell! with { TargetCondition = "charged", SpendsTargetCondition = true },
        }
        : null!;

    /// <summary>
    /// The Electric Wand's Zap (Rulebook §8): a 2-token ranged attack 2–6, INT, 1d8 + Might Electric; spends one Charged
    /// (the user's, else the nearest within 3).
    /// </summary>
    public static readonly AbilityDefinition WandZap =
        Ranged("wand_zap", 2, 6, "1d8", DamageType.Electric) with { Attack = AttackAttribute.Intellect, ChargeReach = 3 };

    /// <summary>Thunderbolt (Rulebook §14): ranged 2–8 at a Charged enemy, 2 mana; 3d6 + Might, grounded on a Hit.</summary>
    public static readonly AbilityDefinition Thunderbolt = WithIntellect(RequireTargetCondition("charged", WithTokens(2, Spell(
        "thunderbolt", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.Enemy, "3d6",
        new ManaCost(2), new DamageEffect(DiceExpression.Parse("3d6")))))) is var bolt
        ? bolt with { Spell = bolt.Spell! with { Grounds = true }, DamageType = DamageType.Electric }
        : null!;

    /// <summary>
    /// Electrify (Rulebook §14): ranged 2–6 at a cell, 2 mana, no roll; radius 1 (and connected wet cells) electrified, a
    /// shock of 1d6 Electric and Charged.
    /// </summary>
    public static readonly AbilityDefinition Electrify = WithTokens(2, WithArea(new RadiusArea(1), Spell(
        "electrify", SpellSchool.Electric, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d6",
        new ManaCost(2), new ElectrifyEffect(DiceExpression.Parse("1d6"))))) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Ball Lightning (Rulebook §14): ranged 2–6 at an empty cell, 3 mana; an orb striking every Charged or Wet enemy
    /// within 3 at each of the next 2 round ends for 1d8 + Might, one roll for all, lightning.
    /// </summary>
    public static readonly AbilityDefinition BallLightning = WithIntellect(Lightning(WithTokens(2, Spell(
        "ball_lightning", SpellSchool.Electric, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d8",
        new ManaCost(3), new BallLightningEffect(2, 3, DiceExpression.Parse("1d8"))))));

    /// <summary>
    /// Grid Collapse (Rulebook §14): 3 tokens, self, radius 6, 4 mana; every Charged or Wet enemy takes 2d6 + Might,
    /// one roll for all, lightning.
    /// </summary>
    public static readonly AbilityDefinition GridCollapse = WithIntellect(Lightning(WithTokens(3, WithArea(new RadiusArea(6),
        Spell("grid_collapse", SpellSchool.Electric, Delivery.Ranged, 0, 0, TargetRule.Self, "2d6",
            new ManaCost(4), new DamageEffect(DiceExpression.Parse("2d6"))))))) is var grid
        ? grid with { Spell = grid.Spell! with { EnemiesOnly = true } }
        : null!;

    /// <summary>
    /// Capacitor (Rulebook §14): 1 token, self, 3 mana + every charge within 3 (at least 1), no roll; a Capacitor stack
    /// per charge drawn (at most 3).
    /// </summary>
    public static readonly AbilityDefinition Capacitor = WithTokens(1, Spell(
        "capacitor", SpellSchool.Electric, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ChargeCost(3, 1, Reach: 3) { All = true }, new CapacitorEffect())) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Paralyze (Rulebook §14): 2 tokens, ranged 2–6 at a Charged enemy, 3 mana; on a Hit Stunned and grounded.
    /// </summary>
    public static readonly AbilityDefinition Paralyze = WithIntellect(RequireTargetCondition("charged", WithTokens(2, Spell(
        "paralyze", SpellSchool.Electric, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d1",
        new ManaCost(3), new ApplyConditionEffect("stunned"))))) is var paralyze
        ? paralyze with { Spell = paralyze.Spell! with { Grounds = true } }
        : null!;

    /// <summary>
    /// Jolt (Rulebook §14): reaction, 1 mana, when an enemy walks into the caster's melee reach; it takes 1d6 + Might
    /// Electric on a hit roll (Graze: half damage only), and on a Hit it becomes Charged. Never grounds.
    /// </summary>
    public static readonly AbilityDefinition Jolt = Spell(
        "jolt", SpellSchool.Electric, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), new JoltEffect(DiceExpression.Parse("1d6"))) with
    {
        Cost = AbilityCost.Reaction,
        Attack = AttackAttribute.Intellect,
        DamageType = DamageType.Electric,
    };

    /// <summary>
    /// Lightning Bolt (Rulebook §14): 3 tokens, a ray of 10 at any angle, 3 mana; 2d6 + Might Electric to every unit on the line, allies
    /// included, one roll for all; grounds the Charged units it Hits.
    /// </summary>
    public static readonly AbilityDefinition LightningBolt = WithIntellect(WithTokens(3, WithArea(new RayArea(10), Spell(
        "lightning_bolt", SpellSchool.Electric, Delivery.Ranged, 1, 10, TargetRule.Cell, "2d6",
        new ManaCost(3), new DamageEffect(DiceExpression.Parse("2d6")))))) is var bolt10
        ? bolt10 with { Spell = bolt10.Spell! with { Grounds = true }, DamageType = DamageType.Electric }
        : null!;

    /// <summary>
    /// Lab spell: 1 token, free, at any cell within 9 (melee, so adjacent cells count): every unit within
    /// <paramref name="radius"/> of it becomes Charged (a roll per unit, allies too: Rulebook §2.4). Sets up Electric tests.
    /// </summary>
    public static AbilityDefinition ChargeField(int radius) => WithArea(new RadiusArea(radius), Spell(
        $"charge_field_{radius}", SpellSchool.Electric, Delivery.Melee, 0, 9, TargetRule.Cell, "1d1",
        new ManaCost(0), new ApplyConditionEffect("charged"))) with { Cost = AbilityCost.Tokens };

    /// <summary>
    /// Lab spell: 1 token, free, at any cell within 9 (melee, so adjacent cells count): every unit within
    /// <paramref name="radius"/> of it becomes Wet (a roll per unit, allies too: Rulebook §2.4). Sets up water tests.
    /// </summary>
    public static AbilityDefinition SoakField(int radius) => WithArea(new RadiusArea(radius), Spell(
        $"soak_field_{radius}", SpellSchool.Electric, Delivery.Melee, 0, 9, TargetRule.Cell, "1d1",
        new ManaCost(0), new ApplyConditionEffect("wet"))) with { Cost = AbilityCost.Tokens };

    /// <summary>
    /// Slipstream (Rulebook §13): a cell 1–6 away, radius 1, 2 mana (no Heat, so any test caster casts it); its caster's
    /// side's tailwind for 3 round ends.
    /// </summary>
    public static readonly AbilityDefinition Slipstream = WithArea(new RadiusArea(1), Spell(
        "slipstream", SpellSchool.Atmosphere, Delivery.Ranged, 1, 6, TargetRule.Cell, "1d1",
        new ManaCost(2), new ZoneEffect(Terrain.AreaEffect.Slipstream, 3))) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Condense (Rulebook §13): 1 token, a cell 1–4, radius 1, 2 mana, no roll; every dry cell there becomes wet and the
    /// caster gains 3 Heat.
    /// </summary>
    public static readonly AbilityDefinition Condense = WithArea(new RadiusArea(1), Spell(
        "condense", SpellSchool.Atmosphere, Delivery.Ranged, 1, 4, TargetRule.Cell, "1d1", new ManaCost(2),
        new CondenseEffect(), new GainHeatEffect(3))) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Quench (Rulebook §13): reaction, you or an ally within 3 about to be heated by a spell; 1 mana. Protects the whole
    /// group for the rest of that spell; each protected unit becomes Wet, the reactor gains 1 Heat for it.
    /// </summary>
    public static readonly AbilityDefinition Quench = Spell(
        "quench", SpellSchool.Atmosphere, Delivery.Melee, 0, 3, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), new QuenchEffect()) with { Cost = AbilityCost.Reaction, Attack = AttackAttribute.None };

    /// <summary>
    /// Lab wall for object tests (Rulebook §4.8): Solidify for 4 mana (no components), a cell 1–6 holding water, ice or oil,
    /// plus up to <paramref name="cells"/> − 1 picked touching ones; all of them one stone object of
    /// <paramref name="hp"/> HP that leaves bare ground and stays after combat (Rulebook §17).
    /// </summary>
    public static AbilityDefinition LabWall(int hp = 20, int cells = 3) => Spell(
        "lab_wall", SpellSchool.Matter, Delivery.Ranged, 1, 6, TargetRule.Cell, "1d1",
        new ManaCost(4), new SolidifyEffect("lab_wall", "Lab Wall", hp, cells, cells)) with { Attack = AttackAttribute.None };

    /// <summary>An electrician: the test <see cref="Arcwright"/> (Might 2, Finesse 0, Intellect 0, 10 mana) knowing <paramref name="spells"/>.</summary>
    public static UnitDefinition Electrician(params AbilityDefinition[] spells) => Arcwright() with { Spells = spells };

    /// <summary>
    /// <paramref name="spell"/> as lightning through Charged (or Wet) units; with a <paramref name="jumpRange"/>, up to 3 jumps
    /// of 1d6 within that many cells (Arc Discharge).
    /// </summary>
    public static AbilityDefinition Lightning(AbilityDefinition spell, int jumpRange = 0) =>
        spell with
        {
            Spell = spell.Spell! with
            {
                Conductor = "charged",
                JumpRange = jumpRange,
                MaxJumps = jumpRange > 0 ? 3 : 0,
                JumpDamage = jumpRange > 0 ? DiceExpression.Parse("1d6") : null,
            },
        };

    /// <summary>Lab spell: free (no mana, no tokens), no roll; the caster gains <paramref name="amount"/> Heat.</summary>
    public static AbilityDefinition Stoke(int amount) => Spell(
        $"stoke_{amount}", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(0), new GainHeatEffect(amount)) with { Tokens = 0, Attack = AttackAttribute.None };

    /// <summary>Lab spell: ◆, free, no roll, at an enemy within 1–6: a heating effect (sets up Scorched and overloads).</summary>
    public static readonly AbilityDefinition Scald = Spell(
        "scald", SpellSchool.Thermal, Delivery.Melee, 1, 6, TargetRule.Enemy, "1d1",
        new ManaCost(0), new HeatingEffect()) with { Attack = AttackAttribute.None };

    /// <summary>Lab spell: ◆, free, no roll, at an enemy within 1–6: a chilling effect (sets up Chilled and overloads).</summary>
    public static readonly AbilityDefinition Frost = Spell(
        "frost", SpellSchool.Thermal, Delivery.Melee, 1, 6, TargetRule.Enemy, "1d1",
        new ManaCost(0), new ChillingEffect()) with { Attack = AttackAttribute.None };

    /// <summary>A Thermal caster: the test <see cref="Arcwright"/> (Might 2, Finesse 0, 10 mana, Heat 0–7) knowing <paramref name="spells"/>.</summary>
    public static UnitDefinition Thermalist(params AbilityDefinition[] spells) => Arcwright() with { Spells = spells };

    /// <summary>
    /// A kineticist: the test <see cref="Arcwright"/> (Might 2, Finesse 0, 10 mana, Defense 12, 20 HP) holding a Longsword and
    /// knowing <paramref name="spells"/>.
    /// </summary>
    public static UnitDefinition Kineticist(params AbilityDefinition[] spells) =>
        Arcwright() with { Items = UnitDefinition.Carry(Longsword), Spells = spells };

    /// <summary><paramref name="spell"/> rolling <c>d20 + Intellect</c> (Rulebook §2.2, the Attack column).</summary>
    public static AbilityDefinition WithIntellect(AbilityDefinition spell) => spell with { Attack = AttackAttribute.Intellect };

    /// <summary><paramref name="spell"/> costing <paramref name="tokens"/> action tokens (Rulebook §5.2).</summary>
    public static AbilityDefinition WithTokens(int tokens, AbilityDefinition spell) => spell with { Tokens = tokens };

    /// <summary>
    /// <paramref name="spell"/> reaching every other unit within 1 of the caster (Shockwave), or only every enemy (Sweep).
    /// </summary>
    public static AbilityDefinition AroundSelf(bool enemiesOnly, AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { Area = new RadiusArea(1), SparesCaster = true, EnemiesOnly = enemiesOnly } };

    /// <summary>
    /// A lab version of a Kinetic <paramref name="spell"/> that costs no kinetic (its mana unchanged), so a test can cast it
    /// without walking first; costs have their own tests.
    /// </summary>
    public static AbilityDefinition FreeKinetic(AbilityDefinition spell) =>
        spell.Spell!.Cost is ResourceAndManaCost { Kind: EnergyKind.Kinetic } cost
            ? spell with { Spell = spell.Spell with { Cost = cost with { Amount = 0 } } }
            : spell;

    /// <summary><paramref name="spell"/> reaching only its caster and the caster's allies in its area (Slipstream).</summary>
    public static AbilityDefinition AlliesOnly(AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { AlliesOnly = true } };

    /// <summary><paramref name="spell"/> with an area of effect.</summary>
    public static AbilityDefinition WithArea(SpellArea area, AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { Area = area } };

    /// <summary><paramref name="spell"/> castable only on a target with <paramref name="condition"/>.</summary>
    public static AbilityDefinition RequireTargetCondition(string condition, AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { TargetCondition = condition } };

    /// <summary>
    /// A lab version of a Thermal <paramref name="spell"/> that costs no Heat (its mana unchanged), so a test can cast it
    /// without gaining Heat first; costs have their own tests.
    /// </summary>
    public static AbilityDefinition FreeHeat(AbilityDefinition spell) =>
        spell.Spell!.Cost is ResourceAndManaCost { Kind: EnergyKind.Heat } cost
            ? spell with { Spell = spell.Spell with { Cost = cost with { Amount = 0 } } }
            : spell;

    /// <summary><paramref name="spell"/>'s area reaching only Scorched enemies (<see cref="ScorchedBurst"/>).</summary>
    public static AbilityDefinition OnScorchedEnemies(AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { EnemiesOnly = true, AreaCondition = "scorched" } };

    /// <summary>
    /// The test <see cref="Arcwright"/> knowing only Fling, carrying <paramref name="items"/> (the first ammunition is
    /// loaded).
    /// </summary>
    public static UnitDefinition Flinger(params ItemStack[] items) => Arcwright() with { Items = items, Spells = [Fling] };

    /// <summary>
    /// A caster (20 HP, Defense 12, Stride 6, 10 base mana, Might 2, other attributes 0 — so spells roll a plain d20 and
    /// deal dice + 2) knowing Push, the lab bolt and Ice Grasp, with no weapon.
    /// </summary>
    public static UnitDefinition Arcwright(int maxMana = 10, Attributes? attributes = null) =>
        new("arcwright", "Arcwright", 20, 12, 6, attributes ?? new Attributes(2, 0, 0, 0), [], [],
            MaxMana: maxMana, Spells: [Push, LabBolt, IceGrasp]);

    /// <summary>
    /// The <see cref="Arcwright"/> with a Push that needs no kinetic (same id and mana cost), so a test can isolate one rule
    /// (kinetic costs have their own tests in <c>ResourceTests</c>).
    /// </summary>
    public static UnitDefinition LabArcwright(int maxMana = 10, Attributes? attributes = null) =>
        Arcwright(maxMana, attributes) with
        {
            Spells =
            [
                Push with { Spell = Push.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 0, 1) } },
                LabBolt,
                IceGrasp,
            ],
        };

    /// <summary>
    /// Ash-Kin Pyromancer: MIG 1 FIN 3 INT 3 RES 1, base 4 HP / Defense 10 / 2 mana; no weapon; Ice Grasp, Frost Tip, Fire
    /// Bolt, Kindle, Cryo Snap and Detonate (Rulebook §19).
    /// </summary>
    public static readonly UnitDefinition AshKinPyromancer =
        new("ash_kin_marauder-thermal-arcwright", "Ash-Kin Pyromancer", 4, 10, 6, new Attributes(1, 3, 3, 1), [], [],
            MaxMana: 2, Spells: [IceGrasp, FrostTip, FireBolt, Kindle, CryoSnap, Detonate]);

    /// <summary>A spell ability; <paramref name="damage"/> is the previewed dice.</summary>
    public static AbilityDefinition Spell(
        string id, SpellSchool school, Delivery delivery, int min, int max, TargetRule rule, string damage,
        EnergyCost cost, params SpellEffect[] effects) =>
        new(new AbilityId(id), id, "", AbilitySource.Spell, delivery, min, max, true, rule,
            DiceExpression.Parse(damage), DamageType.Physical, AbilityCost.Tokens, id,
            Spell: new SpellDefinition(school, cost, effects));

    /// <summary>A unit carrying <paramref name="weapons"/> (first in hand) with no innate abilities and no attributes.</summary>
    public static UnitDefinition Armed(int hp = 10, int defense = 12, params WeaponDefinition[] weapons) =>
        new("armed", "Armed", hp, defense, 6, default, UnitDefinition.Carry(weapons), []);

    /// <summary>
    /// <paramref name="unit"/> also knowing Surge, so it has the Kinetic pool and gains Kinetic (Rulebook §9.2).
    /// </summary>
    public static UnitDefinition WithKineticPool(UnitDefinition unit) => unit with { Spells = [.. unit.KnownSpells, Surge] };

    /// <summary>
    /// A plain unit with innate <paramref name="abilities"/> (default: Strike and Bow) and Finesse
    /// <paramref name="finesse"/> (attack bonus, Stride and initiative); other attributes 0.
    /// </summary>
    public static UnitDefinition Dummy(
        int hp = 10, int defense = 12, int stride = 6, int finesse = 0, params AbilityDefinition[] abilities) =>
        new("dummy", "Dummy", hp, defense, stride, new Attributes(0, finesse, 0, 0), [],
            (abilities.Length > 0 ? abilities : [Strike, Bow]).Select(a => a with { Source = AbilitySource.Innate }).ToList());

    /// <summary>A melee weapon ability.</summary>
    public static AbilityDefinition Melee(string id, string damage, DamageType type = DamageType.Physical) =>
        new(new AbilityId(id), id, "", AbilitySource.Weapon, Delivery.Melee, 1, 1, true, TargetRule.Enemy,
            DiceExpression.Parse(damage), type, AbilityCost.Tokens, id) { Tokens = 2 };

    /// <summary>A ranged weapon ability.</summary>
    public static AbilityDefinition Ranged(
        string id, int min, int max, string damage, DamageType type = DamageType.Physical) =>
        new(new AbilityId(id), id, "", AbilitySource.Weapon, Delivery.Ranged, min, max, true, TargetRule.Enemy,
            DiceExpression.Parse(damage), type, AbilityCost.Tokens, "arrow") { Tokens = 2 };

    /// <summary>Starting equipment with only <paramref name="weaponId"/> in the right hand.</summary>
    public static IReadOnlyDictionary<EquipmentSlot, string> InHand(string weaponId) =>
        new Dictionary<EquipmentSlot, string> { [EquipmentSlot.RightHand] = weaponId };

    /// <summary>A weapon granting <paramref name="abilities"/>.</summary>
    public static WeaponDefinition Weapon(string id, params AbilityDefinition[] abilities) => new(id, id, abilities);

    private static UnitDefinition MakeUnit(
        string id, int hp, int defense, Attributes attributes, IReadOnlyList<ItemStack> items) =>
        new(id, id, hp, defense, Stride: 6, attributes, items, []);
}
