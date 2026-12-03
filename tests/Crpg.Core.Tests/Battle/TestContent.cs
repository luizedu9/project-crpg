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

    /// <summary>Thermite Arrow: on a hit, target thermal +3 (Rulebook §8).</summary>
    public static readonly AmmunitionDefinition ThermiteArrow =
        new("thermite_arrow", "Thermite Arrow", AmmoType.Arrow, [new ThermalEffect(3)]);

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
        new ResourceAndManaCost(EnergyKind.Kinetic, 4, 1), 0, new PushEffect(4, DiceExpression.Parse("2d6"), 2)));

    /// <summary>
    /// Thermal Bolt (Rulebook §12.1): ranged 2–6, Enemy, 2 mana, 1d6 + Might Fire, target thermal +3 (Graze +1); caster
    /// thermal −3 afterwards.
    /// </summary>
    public static readonly AbilityDefinition ThermalBolt = WithIntellect(WithTokens(2, Spell(
        "thermal_bolt", SpellSchool.Thermal, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ManaCost(2), -3, new DamageEffect(DiceExpression.Parse("1d6")), new ThermalEffect(3)))) with
    {
        DamageType = DamageType.Fire,
    };

    /// <summary>
    /// Ice Grasp (Rulebook §12.1): melee touch 1, Enemy, 2 mana, 1d8 + Might Ice, target thermal −3 (Graze −1); caster
    /// thermal +3 afterwards.
    /// </summary>
    public static readonly AbilityDefinition IceGrasp = WithIntellect(WithTokens(2, Spell(
        "ice_grasp", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d8",
        new ManaCost(2), 3, new DamageEffect(DiceExpression.Parse("1d8")), new ThermalEffect(-3)))) with
    {
        DamageType = DamageType.Ice,
    };

    /// <summary>
    /// Fling (Rulebook §10): ranged 2–6, Enemy, 2 kinetic and 1 mana, spends one shot; 1d6 + Might damage (+ the shot's bonus).
    /// </summary>
    public static readonly AbilityDefinition Fling = WithTokens(2, Spell(
        "fling", SpellSchool.Kinetic, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), 0, new DamageEffect(DiceExpression.Parse("1d6")))
        with { Ammunition = AmmoType.Shot });

    /// <summary>
    /// Cryo Barrier (Rulebook §12.4): melee touch, Cell, 4 mana, requires thermal ≤ −4, caster thermal +4 afterwards; raises a 20 HP
    /// wall at thermal −4 that warms 1 per round and melts at 0.
    /// </summary>
    public static readonly AbilityDefinition CryoBarrier = WithTokens(3, Spell(
        "cryo_barrier", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.Cell, "1d1",
        new ThermalAndManaCost(-4, 4), 0, new WallEffect("cryo_barrier", "Cryo Barrier", 20, -4, 0, 1)));

    /// <summary>Surge (Rulebook §10): ◆, self, 2 kinetic and 1 mana; +2 movement points this turn.</summary>
    public static readonly AbilityDefinition Surge = Spell(
        "surge", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), 0, new SurgeEffect(2)) with { Cost = AbilityCost.Tokens };

    /// <summary>Momentum Strike (Rulebook §10): melee 1, Enemy, all kinetic (at least 3) and 1 mana; weapon damage + 1d4 per 3 kinetic.</summary>
    public static readonly AbilityDefinition MomentumStrike = WithTokens(2, Spell(
        "momentum_strike", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d1",
        new AllKineticAndManaCost(3, 1), 0, new MomentumStrikeEffect(3, DiceExpression.Parse("1d4"))));

    /// <summary>Arrest (Rulebook §10): melee touch 1, Enemy, 3 kinetic and 1 mana; the target is Arrested.</summary>
    public static readonly AbilityDefinition Arrest = Spell(
        "arrest", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), 0, new ApplyConditionEffect("arrested"));

    /// <summary>Accelerate Shot (Rulebook §10): reaction, the caster or an ally within 6 in sight; +2 to hit and +1d4 damage.</summary>
    public static readonly AbilityDefinition AccelerateShot = Spell(
        "accelerate_shot", SpellSchool.Kinetic, Delivery.Ranged, 0, 6, TargetRule.SelfOrAlly, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), 0, new AccelerateEffect(2, DiceExpression.Parse("1d4")))
        with { Cost = AbilityCost.Reaction };

    /// <summary>Deflect (Rulebook §10): reaction, the caster or an adjacent ally hit by a projectile; +4 Defense against it.</summary>
    public static readonly AbilityDefinition Deflect = Spell(
        "deflect", SpellSchool.Kinetic, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), 0, new DeflectEffect(4)) with { Cost = AbilityCost.Reaction };

    /// <summary>Absorb Impact (Rulebook §10): reaction to melee or collision damage, 1 mana; −1d4 damage, + that much kinetic.</summary>
    public static readonly AbilityDefinition AbsorbImpact = Spell(
        "absorb_impact", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), 0, new AbsorbEffect(DiceExpression.Parse("1d4"))) with { Cost = AbilityCost.Reaction };

    /// <summary>Thermal Transfer (Rulebook §12.1): touch, any other unit, 1 mana; moves up to 3 of the caster's thermal.</summary>
    public static readonly AbilityDefinition ThermalTransfer = WithIntellect(WithTokens(2, Spell(
        "thermal_transfer", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.OtherUnit, "1d1",
        new ManaCost(1), 0, new ThermalTransferEffect(3))));

    /// <summary>
    /// Thermal Tip (Rulebook §12.1): 1 token, self, 1 mana, no roll; the caster gains Thermal Tip (its next physical
    /// projectile this turn: +2 heat on a Hit, +1 on a Graze) and gets −2.
    /// </summary>
    public static readonly AbilityDefinition ThermalTip = Spell(
        "thermal_tip", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), -2, new ApplyConditionEffect("thermal_tip")) with { Attack = AttackAttribute.None };

    /// <summary>Detonate (Rulebook §12.2): ranged 2–6, only an Overheated enemy, 2 mana; 3d6 + Might, ends Overheated.</summary>
    public static readonly AbilityDefinition Detonate = WithIntellect(RequireTargetCondition("overheated", Spell(
        "detonate", SpellSchool.Thermal, Delivery.Ranged, 2, 6, TargetRule.Enemy, "3d6",
        new ManaCost(2), 0, new DamageEffect(DiceExpression.Parse("3d6")), new RemoveConditionEffect("overheated"))));

    /// <summary>Cauterize (Rulebook §12.3): touch, self or ally, 2 heat and 2 mana; heals 1d4 + Might, target +2.</summary>
    public static readonly AbilityDefinition Cauterize = WithTokens(2, Spell(
        "cauterize", SpellSchool.Thermal, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ThermalAndManaCost(2, 2), 0, new HealingEffect(DiceExpression.Parse("1d4")), new ThermalEffect(2)));

    /// <summary>
    /// Cryo Shell (Rulebook §12.3): reaction when an enemy's melee attack would land on the caster, 2 cold and 1 mana;
    /// +2 Defense against it, recalculated.
    /// </summary>
    public static readonly AbilityDefinition CryoShell = Spell(
        "cryo_shell", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ThermalAndManaCost(-2, 1), 0, new CryoShellEffect(2)) with { Cost = AbilityCost.Reaction };

    /// <summary>Shatter (Rulebook §12.2): melee 1, only a Frostbitten enemy, 2 mana; 3d6 + Might, ends Frostbite.</summary>
    public static readonly AbilityDefinition Shatter = WithIntellect(RequireTargetCondition("frostbite", Spell(
        "shatter", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.Enemy, "3d6",
        new ManaCost(2), 0, new DamageEffect(DiceExpression.Parse("3d6")), new RemoveConditionEffect("frostbite"))));

    /// <summary>Cryo Snap (Rulebook §12.1): reaction after an enemy's melee hit, 1 mana; the attacker −3, the caster +3.</summary>
    public static readonly AbilityDefinition CryoSnap = Spell(
        "cryo_snap", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), 3, new CryoSnapEffect(-3)) with { Cost = AbilityCost.Reaction };

    /// <summary>
    /// Flashpoint (Rulebook §12.3): ranged 3–8 at a cell, 4 heat and 4 mana; radius 1: 2d6 + Might Fire and +2 heat to every
    /// unit hit (a roll per unit); ignites the oil there and boils up to 2 chosen wet cells.
    /// </summary>
    public static readonly AbilityDefinition Flashpoint = WithIntellect(WithTokens(3, WithArea(new RadiusArea(1), Spell(
        "flashpoint", SpellSchool.Thermal, Delivery.Ranged, 3, 8, TargetRule.Cell, "2d6",
        new ThermalAndManaCost(4, 4), 0, new DamageEffect(DiceExpression.Parse("2d6")), new ThermalEffect(2),
        new ChosenBoilEffect(2))))) with { DamageType = DamageType.Fire };

    /// <summary>
    /// Endothermic Cone (Rulebook §12.3): melee 1–3 at a cell (the cone's direction), 4 cold and 4 mana; a radius-3 cone: 2d6 + Might
    /// and −2 to every unit hit.
    /// </summary>
    public static readonly AbilityDefinition EndothermicCone = WithIntellect(WithTokens(3, WithArea(new ConeArea(3), Spell(
        "endothermic_cone", SpellSchool.Thermal, Delivery.Melee, 1, 3, TargetRule.Cell, "2d6",
        new ThermalAndManaCost(-4, 4), 0, new DamageEffect(DiceExpression.Parse("2d6")), new ThermalEffect(-2)))));

    /// <summary>Spark (Rulebook §14): ranged 2–6 at an enemy, 1 mana; 1d6 + Might and the target becomes Charged.</summary>
    public static readonly AbilityDefinition Spark = WithIntellect(Spell(
        "spark", SpellSchool.Electric, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ManaCost(1), 0, new DamageEffect(DiceExpression.Parse("1d6")), new ApplyConditionEffect("charged")));

    /// <summary>
    /// Arc Discharge (Rulebook §14): ranged 2–8 at an enemy, 3 mana; 2d6 + Might; on a Hit, up to 3 jumps to a Charged or Wet
    /// enemy within 2 of the last one hit, each rolled for 1d6 + Might; every unit hit is grounded.
    /// </summary>
    public static readonly AbilityDefinition ArcDischarge = WithIntellect(WithTokens(2, Lightning(Spell(
        "arc_discharge", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.Enemy, "2d6",
        new ManaCost(3), 0, new DamageEffect(DiceExpression.Parse("2d6"))), jumpRange: 2)));

    /// <summary>Magnetic Aura (Rulebook §14): 1 token, self, 2 mana; the Magnetic Aura condition.</summary>
    public static readonly AbilityDefinition MagneticAura = Spell(
        "magnetic_aura", SpellSchool.Electric, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(2), 0, new ApplyConditionEffect("magnetic_aura")) with { Attack = AttackAttribute.None };

    /// <summary>Static Bolt (Rulebook §14): 1 token, self or ally within 0–4, 1 mana, no roll; the Static Bolt condition.</summary>
    public static readonly AbilityDefinition StaticBolt = Spell(
        "static_bolt", SpellSchool.Electric, Delivery.Melee, 0, 4, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), 0, new ApplyConditionEffect("static_bolt")) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Lab reaction: before you or an ally within 6 fires a physical projectile, 1 mana; +1d1 damage. A second
    /// before-the-shot reaction beside Accelerate Shot, for reaction-group tests (Rulebook §6.1).
    /// </summary>
    public static readonly AbilityDefinition LabShot = Spell(
        "lab_shot", SpellSchool.Electric, Delivery.Ranged, 0, 6, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), 0, new AccelerateEffect(0, DiceExpression.Parse("1d1"))) with { Cost = AbilityCost.Reaction };

    /// <summary>
    /// Repel (Rulebook §14): reaction, 1 mana + the caster's Charged, before an enemy's melee roll; the attacker slides 2 away
    /// and its attack is lost; a Charged attacker loses it and takes 1d4 + Might Electric.
    /// </summary>
    public static readonly AbilityDefinition Repel = Spell(
        "repel", SpellSchool.Electric, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), 0, new RepelEffect(2, DiceExpression.Parse("1d4"))) with
    {
        Cost = AbilityCost.Reaction,
        Attack = AttackAttribute.None,
        DamageType = DamageType.Electric,
    };

    /// <summary>
    /// Conduit Line (Rulebook §14): ranged 2–8 at two Charged or Wet units, 2 mana; 1d8 + Might to every unit on the line
    /// between them, allies included (a roll each), grounding every unit hit.
    /// </summary>
    public static readonly AbilityDefinition ConduitLine = WithIntellect(WithTokens(2, Pair(Lightning(Spell(
        "conduit_line", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.AnyUnit, "1d8",
        new ManaCost(2), 0, new DamageEffect(DiceExpression.Parse("1d8")))))));

    /// <summary>
    /// Lab spell: 1 token, free, at any cell within 9 (melee, so adjacent cells count): every unit within
    /// <paramref name="radius"/> of it becomes Charged (a roll per unit, allies too: Rulebook §2.4). Sets up Electric tests.
    /// </summary>
    public static AbilityDefinition ChargeField(int radius) => WithArea(new RadiusArea(radius), Spell(
        $"charge_field_{radius}", SpellSchool.Electric, Delivery.Melee, 0, 9, TargetRule.Cell, "1d1",
        new ManaCost(0), 0, new ApplyConditionEffect("charged"))) with { Cost = AbilityCost.Tokens };

    /// <summary>
    /// Lab spell: 1 token, free, at any cell within 9 (melee, so adjacent cells count): every unit within
    /// <paramref name="radius"/> of it becomes Wet (a roll per unit, allies too: Rulebook §2.4). Sets up Flow tests.
    /// </summary>
    public static AbilityDefinition SoakField(int radius) => WithArea(new RadiusArea(radius), Spell(
        $"soak_field_{radius}", SpellSchool.Electric, Delivery.Melee, 0, 9, TargetRule.Cell, "1d1",
        new ManaCost(0), 0, new ApplyConditionEffect("wet"))) with { Cost = AbilityCost.Tokens };

    /// <summary>
    /// Gust (Rulebook §13): melee 1–3 at a cell (the cone's direction), 1 mana, Finesse; cone 3: clears the steam and smoke,
    /// then every unit hit takes 1d4 + Might and slides 1 cell away from the caster (also on a Graze), collision 1d4
    /// without Might; the caster −1.
    /// </summary>
    public static readonly AbilityDefinition Gust = WithArea(new ConeArea(3), Spell(
        "gust", SpellSchool.Flow, Delivery.Melee, 1, 3, TargetRule.Cell, "1d4",
        new ManaCost(1), -1, new ClearSteamEffect(), new DamageEffect(DiceExpression.Parse("1d4")),
        new SlideEffect(1, DiceExpression.Parse("1d4"), AddsMight: false)));

    /// <summary>Slipstream (Rulebook §13): 1 token, self or ally within 4, 1 mana; the Slipstream condition; the caster −1.</summary>
    public static readonly AbilityDefinition Slipstream = Spell(
        "slipstream", SpellSchool.Flow, Delivery.Melee, 0, 4, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), -1, new ApplyConditionEffect("slipstream")) with { Attack = AttackAttribute.None };

    /// <summary>
    /// Condense (Rulebook §13): a dry walkable cell within 1–2, 2 mana; it and up to 2 picked dry cells beside it become wet;
    /// the caster +2.
    /// </summary>
    public static readonly AbilityDefinition Condense = Spell(
        "condense", SpellSchool.Flow, Delivery.Melee, 1, 2, TargetRule.Cell, "1d1", new ManaCost(2), 2, new CondenseEffect());

    /// <summary>
    /// Water Lash (Rulebook §13): ranged 2–6 at an enemy, 1 water + 2 mana; 1d8 + Might and the target becomes Wet; the water
    /// lands on its cell, hit or miss.
    /// </summary>
    public static readonly AbilityDefinition WaterLash = WithTokens(2, Spell(
        "water_lash", SpellSchool.Flow, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d8",
        new WaterAndManaCost(1, 2), 0, new DamageEffect(DiceExpression.Parse("1d8")), new ApplyConditionEffect("wet")));

    /// <summary>
    /// Tidal Wave (Rulebook §13): melee 1–3 at a cell (the cone's direction), 3 water + 3 mana; cone 3: every unit hit becomes
    /// Wet and slides 2 away from the caster (collision 1d6 + Might); the water lands on the cone's far edge.
    /// </summary>
    public static readonly AbilityDefinition TidalWave = WithTokens(3, WithArea(new ConeArea(3), Spell(
        "tidal_wave", SpellSchool.Flow, Delivery.Melee, 1, 3, TargetRule.Cell, "1d6", new WaterAndManaCost(3, 3), 0,
        new ApplyConditionEffect("wet"), new SlideEffect(2, DiceExpression.Parse("1d6"), AddsMight: true))));

    /// <summary>
    /// Draw Water (Rulebook §13): 1 token, a dry cell 1–4, 1 mana + up to 2 water (at least 1); the water lands there (the
    /// second on a picked dry cell beside it).
    /// </summary>
    public static readonly AbilityDefinition DrawWater = Spell(
        "draw_water", SpellSchool.Flow, Delivery.Melee, 1, 4, TargetRule.Cell, "1d1",
        new WaterAndManaCost(2, 1, UpTo: true), 0, new DrawWaterEffect());

    /// <summary>Boil (Rulebook §13): 1 token, a wet cell 1–4, 1 mana; it boils into steam; the caster −2.</summary>
    public static readonly AbilityDefinition Boil = Spell(
        "boil", SpellSchool.Flow, Delivery.Melee, 1, 4, TargetRule.Cell, "1d1", new ManaCost(1), -2, new BoilEffect())
        with { Attack = AttackAttribute.None };

    /// <summary>
    /// Freeze (Rulebook §13): 2 tokens, a cell 1–4, 2 mana, Intellect; radius 1: its wet cells become ice, and each unit on
    /// one is rolled against and Pinned on a Hit; the caster +2.
    /// </summary>
    public static readonly AbilityDefinition Freeze = WithIntellect(WithTokens(2, WithArea(new RadiusArea(1), Spell(
        "freeze", SpellSchool.Flow, Delivery.Melee, 1, 4, TargetRule.Cell, "1d1", new ManaCost(2), 2,
        new FreezeEffect(), new ApplyConditionEffect("pinned")))));

    /// <summary>
    /// Quench (Rulebook §13): reaction, you or an ally within 3 about to be heated by a spell; 1 water + 1 mana; the caster
    /// +1.
    /// </summary>
    public static readonly AbilityDefinition Quench = Spell(
        "quench", SpellSchool.Flow, Delivery.Melee, 0, 3, TargetRule.SelfOrAlly, "1d1",
        new WaterAndManaCost(1, 1), 1, new QuenchEffect()) with { Cost = AbilityCost.Reaction };

    // ---- Matter (Rulebook §16)

    /// <summary>Stone Shard: 2 tokens, ranged 2–6, an enemy, 2 stone + 2 mana; 1d8 + Might Physical.</summary>
    public static readonly AbilityDefinition StoneShard = WithTokens(2, Spell(
        "stone_shard", SpellSchool.Matter, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d8",
        new StoneAndManaCost(2, 2), 0, new DamageEffect(DiceExpression.Parse("1d8"))));

    /// <summary>Piezo Spike: 1 token, melee 1, an enemy, 2 stone + 1 mana; 1d4 + Might Physical and Charged.</summary>
    public static readonly AbilityDefinition PiezoSpike = Spell(
        "piezo_spike", SpellSchool.Matter, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d4",
        new StoneAndManaCost(2, 1), 0, new DamageEffect(DiceExpression.Parse("1d4")), new ApplyConditionEffect("charged"));

    /// <summary>Tremor: 3 tokens, self, radius 1, 4 stone + 3 mana; every other unit 1d6 + Might, and loses its reaction on a Hit.</summary>
    public static readonly AbilityDefinition Tremor = SparingCaster(WithTokens(3, WithArea(new RadiusArea(1), Spell(
        "tremor", SpellSchool.Matter, Delivery.Melee, 0, 0, TargetRule.Self, "1d6",
        new StoneAndManaCost(4, 3), 0, new DamageEffect(DiceExpression.Parse("1d6")), new LoseReactionEffect()))));

    /// <summary><paramref name="spell"/> whose area never affects its caster (Tremor).</summary>
    public static AbilityDefinition SparingCaster(AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { SparesCaster = true } };

    /// <summary>Pin: 1 token, 1–4, any unit, Intellect, 2 stone + 1 mana; Pinned.</summary>
    public static readonly AbilityDefinition Pin = WithIntellect(Spell(
        "pin", SpellSchool.Matter, Delivery.Melee, 1, 4, TargetRule.AnyUnit, "1d1",
        new StoneAndManaCost(2, 1), 0, new ApplyConditionEffect("pinned")));

    /// <summary>Stoneskin: 1 token, 0–1, self or ally, 2 stone + 1 mana; Stoneskin (+2 Defense).</summary>
    public static readonly AbilityDefinition Stoneskin = Spell(
        "stoneskin", SpellSchool.Matter, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new StoneAndManaCost(2, 1), 0, new ApplyConditionEffect("stoneskin")) with { Attack = AttackAttribute.None };

    /// <summary>Ground Slide: 1 token, 0–4, self or ally, 1 stone + 1 mana; carried up to 3 cells in a straight line.</summary>
    public static readonly AbilityDefinition GroundSlide = Spell(
        "ground_slide", SpellSchool.Matter, Delivery.Melee, 0, 4, TargetRule.SelfOrAlly, "1d1",
        new StoneAndManaCost(1, 1), 0, new GroundSlideEffect(3)) with { Attack = AttackAttribute.None };

    /// <summary>Stone Pillar: 2 tokens, 1–3, an empty cell, 3 stone + 2 mana; a permanent 12 HP one-cell object.</summary>
    public static readonly AbilityDefinition StonePillar = WithTokens(2, Spell(
        "stone_pillar", SpellSchool.Matter, Delivery.Melee, 1, 3, TargetRule.Cell, "1d1",
        new StoneAndManaCost(3, 2), 0, StoneObject("stone_pillar", "Stone Pillar", 12) with { OneCell = true }))
        with { Attack = AttackAttribute.None };

    /// <summary>Stone Wall: 3 tokens, an adjacent orthogonal cell, 5 stone + 3 mana; a permanent 30 HP 3-cell object.</summary>
    public static readonly AbilityDefinition StoneWall = WithTokens(3, Spell(
        "stone_wall", SpellSchool.Matter, Delivery.Melee, 1, 1, TargetRule.Cell, "1d1",
        new StoneAndManaCost(5, 3), 0, StoneObject("stone_wall", "Stone Wall", 30)))
        with { Attack = AttackAttribute.None };

    /// <summary>
    /// Fracture: 2 tokens, ranged 2–6, a Stone Pillar, Stone Wall or Cryo Barrier, 2 mana; the object takes 2d6 + Might,
    /// every unit within 1 of it is rolled against for 2d6 + Might.
    /// </summary>
    public static readonly AbilityDefinition Fracture = WithTokens(2, Spell(
        "fracture", SpellSchool.Matter, Delivery.Ranged, 2, 6, TargetRule.AnyUnit, "2d6", new ManaCost(2), 0,
        new FractureEffect(
            DiceExpression.Parse("2d6"), DiceExpression.Parse("2d6"), ["stone_pillar", "stone_wall", "cryo_barrier"])));

    /// <summary>Bulwark: reaction, you or an adjacent ally targeted by a ranged attack, 2 stone + 1 mana; +4 Defense.</summary>
    public static readonly AbilityDefinition Bulwark = Spell(
        "bulwark", SpellSchool.Matter, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new StoneAndManaCost(2, 1), 0, new BulwarkEffect(4)) with { Cost = AbilityCost.Reaction };

    /// <summary>A stone object (Rulebook §4.8): no temperature, never melts, leaves rubble, stays after combat.</summary>
    public static WallEffect StoneObject(string id, string name, int hp) =>
        new(id, name, hp, 0, null, 0) { Leaves = Terrain.GroundState.Rubble, LastsAfterCombat = true };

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

    /// <summary><paramref name="spell"/> taking a second Charged (or Wet) unit target (Conduit Line).</summary>
    public static AbilityDefinition Pair(AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { SecondTarget = true, TargetCondition = "charged" } };

    /// <summary>Lab spell: free (no mana, no tokens), the caster's thermal +<paramref name="amount"/> (sets up requirements).</summary>
    public static AbilityDefinition Warm(int amount) => Spell(
        $"warm_{amount}", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(0), amount) with { Cost = AbilityCost.Tokens, Tokens = 0 };

    /// <summary>Lab spell: free (no mana, no tokens), the caster's thermal −<paramref name="amount"/>.</summary>
    public static AbilityDefinition Chill(int amount) => Spell(
        $"chill_{amount}", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(0), -amount) with { Tokens = 0 };

    /// <summary>Lab spell: ◆, free, ranged 1–6 at an enemy, target thermal +<paramref name="delta"/> (overloads).</summary>
    public static AbilityDefinition Scald(int delta) => Spell(
        $"scald_{delta}", SpellSchool.Thermal, Delivery.Melee, 1, 6, TargetRule.Enemy, "1d1",
        new ManaCost(0), 0, new ThermalEffect(delta)) with { Cost = AbilityCost.Tokens };

    /// <summary>A thermalist: the test <see cref="Arcwright"/> (Might 2, Finesse 0, thermal ±6, 10 mana) knowing <paramref name="spells"/>.</summary>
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

    /// <summary><paramref name="spell"/> with an area of effect.</summary>
    public static AbilityDefinition WithArea(SpellArea area, AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { Area = area } };

    /// <summary><paramref name="spell"/> castable only on a target with <paramref name="condition"/>.</summary>
    public static AbilityDefinition RequireTargetCondition(string condition, AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { TargetCondition = condition } };

    /// <summary>
    /// <paramref name="spell"/> paying <paramref name="thermal"/> (+ heat, − cold) and its mana, with no consequence
    /// (Rulebook §9.5).
    /// </summary>
    public static AbilityDefinition PayThermal(int thermal, AbilityDefinition spell)
    {
        var mana = spell.Spell!.Cost switch
        {
            ManaCost c => c.Mana,
            ThermalAndManaCost c => c.Mana,
            _ => throw new ArgumentException("Only Thermal spells pay thermal.", nameof(spell)),
        };
        return spell with { Spell = spell.Spell with { Cost = new ThermalAndManaCost(thermal, mana), CasterThermal = 0 } };
    }

    /// <summary>
    /// Cryo Barrier for rule tests: mana only (no thermal cost); the wall starts at
    /// <paramref name="startThermal"/>.
    /// </summary>
    public static AbilityDefinition LabCryoBarrier(int startThermal = -4) => CryoBarrier with
    {
        Spell = CryoBarrier.Spell! with
        {
            Cost = new ManaCost(4),
            Effects = [new WallEffect("cryo_barrier", "Cryo Barrier", 20, startThermal, 0, 1)],
        },
    };

    /// <summary>The test <see cref="Arcwright"/> knowing <paramref name="spells"/> (default Thermal Bolt and a lab Cryo Barrier).</summary>
    public static UnitDefinition WallArcwright(params AbilityDefinition[] spells) =>
        Arcwright() with { Spells = spells.Length > 0 ? spells : [ThermalBolt, LabCryoBarrier()] };

    /// <summary>
    /// The test <see cref="Arcwright"/> knowing only Fling, carrying <paramref name="items"/> (the first ammunition is
    /// loaded).
    /// </summary>
    public static UnitDefinition Flinger(params ItemStack[] items) => Arcwright() with { Items = items, Spells = [Fling] };

    /// <summary>
    /// A caster (20 HP, Defense 12, Stride 6, 10 base mana, Might 2, other attributes 0 — so spells roll a plain d20 and
    /// deal dice + 2) knowing Push, Thermal Bolt and Ice Grasp, with no weapon.
    /// </summary>
    public static UnitDefinition Arcwright(int maxMana = 10, Attributes? attributes = null) =>
        new("arcwright", "Arcwright", 20, 12, 6, attributes ?? new Attributes(2, 0, 0, 0), [], [],
            MaxMana: maxMana, Spells: [Push, ThermalBolt, IceGrasp]);

    /// <summary>
    /// The <see cref="Arcwright"/> with lab versions of its spells (same ids and mana costs): no thermal consequence on the
    /// caster and a Push that needs no kinetic, so a test can isolate one rule (consequence and kinetic costs have their
    /// own tests in <c>ResourceTests</c>).
    /// </summary>
    public static UnitDefinition LabArcwright(int maxMana = 10, Attributes? attributes = null) =>
        Arcwright(maxMana, attributes) with
        {
            Spells =
            [
                Push with { Spell = Push.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 0, 1) } },
                ThermalBolt with { Spell = ThermalBolt.Spell! with { CasterThermal = 0 } },
                IceGrasp with { Spell = IceGrasp.Spell! with { CasterThermal = 0 } },
            ],
        };

    /// <summary>
    /// Ash-Kin Pyromancer: MIG 1 FIN 3 INT 3 RES 1, base 4 HP / Defense 10 / 2 mana; no weapon; Thermal Bolt and Ice Grasp.
    /// </summary>
    public static readonly UnitDefinition AshKinPyromancer =
        new("ash_kin_marauder-thermal-arcwright", "Ash-Kin Pyromancer", 4, 10, 6, new Attributes(1, 3, 3, 1), [], [],
            MaxMana: 2, Spells: [ThermalBolt, IceGrasp]);

    /// <summary>
    /// A spell ability; <paramref name="damage"/> is the previewed dice, <paramref name="casterThermal"/> the consequence on
    /// the caster's thermal.
    /// </summary>
    public static AbilityDefinition Spell(
        string id, SpellSchool school, Delivery delivery, int min, int max, TargetRule rule, string damage,
        EnergyCost cost, int casterThermal, params SpellEffect[] effects) =>
        new(new AbilityId(id), id, "", AbilitySource.Spell, delivery, min, max, true, rule,
            DiceExpression.Parse(damage), DamageType.Physical, AbilityCost.Tokens, id,
            Spell: new SpellDefinition(school, cost, effects, casterThermal));

    /// <summary>A unit carrying <paramref name="weapons"/> (first in hand) with no innate abilities and no attributes.</summary>
    public static UnitDefinition Armed(int hp = 10, int defense = 12, params WeaponDefinition[] weapons) =>
        new("armed", "Armed", hp, defense, 6, default, UnitDefinition.Carry(weapons), []);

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
            DiceExpression.Parse(damage), type, AbilityCost.Tokens, id);

    /// <summary>A ranged weapon ability.</summary>
    public static AbilityDefinition Ranged(
        string id, int min, int max, string damage, DamageType type = DamageType.Physical) =>
        new(new AbilityId(id), id, "", AbilitySource.Weapon, Delivery.Ranged, min, max, true, TargetRule.Enemy,
            DiceExpression.Parse(damage), type, AbilityCost.Tokens, "arrow");

    /// <summary>Starting equipment with only <paramref name="weaponId"/> in the right hand.</summary>
    public static IReadOnlyDictionary<EquipmentSlot, string> InHand(string weaponId) =>
        new Dictionary<EquipmentSlot, string> { [EquipmentSlot.RightHand] = weaponId };

    /// <summary>A weapon granting <paramref name="abilities"/>.</summary>
    public static WeaponDefinition Weapon(string id, params AbilityDefinition[] abilities) => new(id, id, abilities);

    private static UnitDefinition MakeUnit(
        string id, int hp, int defense, Attributes attributes, IReadOnlyList<ItemStack> items) =>
        new(id, id, hp, defense, Stride: 6, attributes, items, []);
}
