using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>Unit and ability content for tests, including the roster (spec §3.10, spec §3.2).</summary>
public static class TestContent
{
    /// <summary>Melee 1, 1d6+2 (test ability; content dice carry no bonus).</summary>
    public static readonly AbilityDefinition Strike = Melee("strike", "1d6+2");

    /// <summary>Ranged 2–6, 1d6.</summary>
    public static readonly AbilityDefinition Bow = Ranged("bow", 2, 6, "1d6");

    /// <summary>Ranged 2–6, 1d6.</summary>
    public static readonly AbilityDefinition Javelin = Ranged("javelin", 2, 6, "1d6");

    /// <summary>Longsword: Slash (melee 1, 1d8).</summary>
    public static readonly WeaponDefinition Longsword = Weapon("longsword", Melee("slash", "1d8"));

    /// <summary>Lance (two-handed): Pierce (melee 1, 1d8) or Throw (ranged 2–6, 1d6; the lance is lost).</summary>
    public static readonly WeaponDefinition Lance = Weapon("lance",
        Melee("pierce", "1d8", DamageType.Piercing),
        Ranged("throw", 2, 6, "1d6", DamageType.Piercing) with { ConsumesWeapon = true, VisualId = "lance" })
        with { TwoHanded = true };

    /// <summary>Shortbow (two-handed): Shoot (ranged 2–8, 1d6, spends an arrow).</summary>
    public static readonly WeaponDefinition Shortbow = Weapon("shortbow",
        Ranged("shoot", 2, 8, "1d6", DamageType.Piercing) with { Ammunition = AmmoType.Arrow }) with { TwoHanded = true };

    /// <summary>Dagger: Stab (melee 1, 1d4).</summary>
    public static readonly WeaponDefinition Dagger = Weapon("dagger", Melee("stab", "1d4", DamageType.Piercing));

    /// <summary>Arrow: plain ammunition.</summary>
    public static readonly AmmunitionDefinition Arrow = new("arrow", "Arrow", AmmoType.Arrow, []);

    /// <summary>Fire Arrow: on a hit, target thermal +3 (spec §3.12).</summary>
    public static readonly AmmunitionDefinition FireArrow =
        new("fire_arrow", "Fire Arrow", AmmoType.Arrow, [new ThermalEffect(3)]);

    /// <summary>Scraps: plain shot for Fling (MAGIC_SPEC §7.4).</summary>
    public static readonly AmmunitionDefinition Scraps = new("scraps", "Scraps", AmmoType.Shot, []);

    /// <summary>Iron Ball: shot that adds 1d4 to the damage roll (MAGIC_SPEC §7.4).</summary>
    public static readonly AmmunitionDefinition IronBall =
        new("iron_ball", "Iron Ball", AmmoType.Shot, []) { BonusDamage = DiceExpression.Parse("1d4") };

    /// <summary>Scimitar: Slash (melee 1, 1d6).</summary>
    public static readonly WeaponDefinition Scimitar = Weapon("scimitar", Melee("slash", "1d6"));

    /// <summary>Fighter: MIG 3 FIN 3 INT 0 RES 2, base 18 HP / AC 15; Longsword in hand, Lance carried.</summary>
    public static readonly UnitDefinition Fighter =
        MakeUnit("fighter", 18, 15, new Attributes(3, 3, 0, 2), UnitDefinition.Carry(Longsword, Lance));

    /// <summary>
    /// Archer: MIG 2 FIN 4 INT 1 RES 1, base 13 HP / AC 11; Shortbow in hand, 20 Arrows loaded; Dagger and 10 Fire Arrows
    /// in the bag.
    /// </summary>
    public static readonly UnitDefinition Archer = MakeUnit("archer", 13, 11, new Attributes(2, 4, 1, 1),
        [new(Shortbow), new(Dagger), new(Arrow, 20), new(FireArrow, 10)]);

    /// <summary>Goblin: MIG 2 FIN 4 INT 0 RES 2, base 6 HP / AC 11; Scimitar in hand, Lance carried.</summary>
    public static readonly UnitDefinition Goblin =
        MakeUnit("goblin", 6, 11, new Attributes(2, 4, 0, 2), UnitDefinition.Carry(Scimitar, Lance));

    /// <summary>Goblin Archer: MIG 2 FIN 4 INT 0 RES 2, base 2 HP / AC 11; Shortbow with 20 Arrows, Dagger in the bag.</summary>
    public static readonly UnitDefinition GoblinArcher =
        MakeUnit("goblin-archer", 2, 11, new Attributes(2, 4, 0, 2), [new(Shortbow), new(Dagger), new(Arrow, 20)]);

    /// <summary>Push (MAGIC_SPEC §7.1): melee touch 1, OtherUnit, 4 kinetic and 1 mana, 4 cells, collision 2d6 + Might.</summary>
    public static readonly AbilityDefinition Push = Spell(
        "push", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.OtherUnit, "2d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 4, 1), 0, new PushEffect(4, DiceExpression.Parse("2d6")));

    /// <summary>
    /// Fire Bolt (§7.2): ranged 2–6, Enemy, 2 mana, 1d6 + Might damage, target thermal +2; caster thermal −2 afterwards.
    /// </summary>
    public static readonly AbilityDefinition FireBolt = Spell(
        "fire_bolt", SpellSchool.Thermal, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ManaCost(2), -2, new DamageEffect(DiceExpression.Parse("1d6")), new ThermalEffect(2));

    /// <summary>
    /// Ice Grasp (§7.3): melee touch 1, Enemy, 2 mana, 2d6 + Might damage, target thermal −2; caster thermal +2 afterwards.
    /// </summary>
    public static readonly AbilityDefinition IceGrasp = Spell(
        "ice_grasp", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.Enemy, "2d6",
        new ManaCost(2), 2, new DamageEffect(DiceExpression.Parse("2d6")), new ThermalEffect(-2));

    /// <summary>
    /// Fling (§7.4): ranged 2–6, Enemy, 2 kinetic and 1 mana, spends one shot; 1d6 + Might damage (+ the shot's bonus).
    /// </summary>
    public static readonly AbilityDefinition Fling = Spell(
        "fling", SpellSchool.Kinetic, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), 0, new DamageEffect(DiceExpression.Parse("1d6")))
        with { Ammunition = AmmoType.Shot };

    /// <summary>
    /// Ice Wall (§7.5): melee touch, Cell, 4 mana, requires thermal ≤ −4, caster thermal +4 afterwards; raises a 20 HP
    /// wall at thermal −4 that warms 1 per round and melts at 0.
    /// </summary>
    public static readonly AbilityDefinition IceWall = Spell(
        "ice_wall", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.Cell, "1d1",
        new ThermalAndManaCost(-4, 4), 0, new WallEffect("ice_wall", "Ice Wall", 20, -4, 0, 1));

    /// <summary>Haste (§7.7): bonus action, self, 2 kinetic and 1 mana; +2 movement points this turn.</summary>
    public static readonly AbilityDefinition Haste = Spell(
        "haste", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), 0, new HasteEffect(2)) with { Cost = AbilityCost.BonusAction };

    /// <summary>Momentum Strike (§7.8): melee 1, Enemy, all kinetic (at least 2) and 1 mana; weapon damage +1 per 2 kinetic.</summary>
    public static readonly AbilityDefinition MomentumStrike = Spell(
        "momentum_strike", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d1",
        new AllKineticAndManaCost(2, 1), 0, new MomentumStrikeEffect(2));

    /// <summary>Arrest (§7.12): melee touch 1, Enemy, 3 kinetic and 1 mana; the target is Arrested.</summary>
    public static readonly AbilityDefinition Arrest = Spell(
        "arrest", SpellSchool.Kinetic, Delivery.Melee, 1, 1, TargetRule.Enemy, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), 0, new ApplyConditionEffect("arrested"));

    /// <summary>Accelerate Shot (§7.9): reaction, the caster or an ally within 6 in sight; +2 to hit and +1d4 damage.</summary>
    public static readonly AbilityDefinition AccelerateShot = Spell(
        "accelerate_shot", SpellSchool.Kinetic, Delivery.Ranged, 0, 6, TargetRule.SelfOrAlly, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), 0, new AccelerateEffect(2, DiceExpression.Parse("1d4")))
        with { Cost = AbilityCost.Reaction };

    /// <summary>Deflect (§7.10): reaction, the caster or an adjacent ally hit by a projectile; +4 AC against it.</summary>
    public static readonly AbilityDefinition Deflect = Spell(
        "deflect", SpellSchool.Kinetic, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), 0, new DeflectEffect(4)) with { Cost = AbilityCost.Reaction };

    /// <summary>Absorb Impact (§7.11): reaction to melee or collision damage, 1 mana; −1d4 damage, + that much kinetic.</summary>
    public static readonly AbilityDefinition AbsorbImpact = Spell(
        "absorb_impact", SpellSchool.Kinetic, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), 0, new AbsorbEffect(DiceExpression.Parse("1d4"))) with { Cost = AbilityCost.Reaction };

    /// <summary>Thermal Transfer (§7.14): touch, any other unit, 1 mana; moves up to 3 of the caster's thermal.</summary>
    public static readonly AbilityDefinition ThermalTransfer = Spell(
        "thermal_transfer", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.OtherUnit, "1d1",
        new ManaCost(1), 0, new ThermalTransferEffect(3));

    /// <summary>Heat Arrows (§7.15): reaction, self or ally within 6; the shot's target +2 heat on a hit, caster −2.</summary>
    public static readonly AbilityDefinition HeatArrows = Spell(
        "heat_arrows", SpellSchool.Thermal, Delivery.Ranged, 0, 6, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), -2, new HeatArrowsEffect(2)) with { Cost = AbilityCost.Reaction };

    /// <summary>Detonate (§7.16): ranged 2–6, only an Overheated enemy, 2 mana; 3d6 + Might, ends Overheated.</summary>
    public static readonly AbilityDefinition Detonate = RequireTargetCondition("overheated", Spell(
        "detonate", SpellSchool.Thermal, Delivery.Ranged, 2, 6, TargetRule.Enemy, "3d6",
        new ManaCost(2), 0, new DamageEffect(DiceExpression.Parse("3d6")), new RemoveConditionEffect("overheated")));

    /// <summary>Cauterize (§7.17): touch, self or ally, 2 heat and 2 mana; heals 1d4 + Might, target +2.</summary>
    public static readonly AbilityDefinition Cauterize = Spell(
        "cauterize", SpellSchool.Thermal, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ThermalAndManaCost(2, 2), 0, new HealingEffect(DiceExpression.Parse("1d4")), new ThermalEffect(2));

    /// <summary>Ice Armor (§7.18): bonus action, self, 2 cold and 1 mana; Ice Armor condition.</summary>
    public static readonly AbilityDefinition IceArmor = Spell(
        "ice_armor", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ThermalAndManaCost(-2, 1), 0, new ApplyConditionEffect("ice_armor")) with { Cost = AbilityCost.BonusAction };

    /// <summary>Shatter (§7.19): melee 1, only a Frostbitten enemy, 2 mana; 3d6 + Might, ends Frostbite.</summary>
    public static readonly AbilityDefinition Shatter = RequireTargetCondition("frostbite", Spell(
        "shatter", SpellSchool.Thermal, Delivery.Melee, 1, 1, TargetRule.Enemy, "3d6",
        new ManaCost(2), 0, new DamageEffect(DiceExpression.Parse("3d6")), new RemoveConditionEffect("frostbite")));

    /// <summary>Cold Snap (§7.20): reaction after an enemy's melee hit, 1 mana; the attacker −3, the caster +3.</summary>
    public static readonly AbilityDefinition ColdSnap = Spell(
        "cold_snap", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(1), 3, new ColdSnapEffect(-3)) with { Cost = AbilityCost.Reaction };

    /// <summary>
    /// Fireball (§7.21): ranged 3–8 at a cell, 4 heat and 4 mana; radius 1: 2d6 + Might and +2 heat to every unit hit
    /// (a roll per enemy).
    /// </summary>
    public static readonly AbilityDefinition Fireball = WithArea(new RadiusArea(1), Spell(
        "fireball", SpellSchool.Thermal, Delivery.Ranged, 3, 8, TargetRule.Cell, "2d6",
        new ThermalAndManaCost(4, 4), 0, new DamageEffect(DiceExpression.Parse("2d6")), new ThermalEffect(2)));

    /// <summary>
    /// Cone of Cold (§7.22): melee 1–3 at a cell (the cone's direction), 4 cold and 4 mana; a radius-3 cone: 2d6 + Might
    /// and −2 to every unit hit.
    /// </summary>
    public static readonly AbilityDefinition ConeOfCold = WithArea(new ConeArea(3), Spell(
        "cone_of_cold", SpellSchool.Thermal, Delivery.Melee, 1, 3, TargetRule.Cell, "2d6",
        new ThermalAndManaCost(-4, 4), 0, new DamageEffect(DiceExpression.Parse("2d6")), new ThermalEffect(-2)));

    /// <summary>Spark (§7.23): ranged 2–6 at an enemy, 1 mana; 1d6 + Might and the target becomes Charged.</summary>
    public static readonly AbilityDefinition Spark = Spell(
        "spark", SpellSchool.Electric, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
        new ManaCost(1), 0, new DamageEffect(DiceExpression.Parse("1d6")), new ApplyConditionEffect("charged"));

    /// <summary>
    /// Chain Lightning (§7.26): ranged 2–8 at an enemy, 3 mana; 2d6 + Might, then jumps to every Charged unit within 2
    /// (enemies take it, the caster's side conducts), grounding each.
    /// </summary>
    public static readonly AbilityDefinition ChainLightning = Lightning(Spell(
        "chain_lightning", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.Enemy, "2d6",
        new ManaCost(3), 0, new DamageEffect(DiceExpression.Parse("2d6"))), jumpRange: 2);

    /// <summary>Magnetic Aura (§7.24): bonus action, self, 2 mana; the Magnetic Aura condition.</summary>
    public static readonly AbilityDefinition MagneticAura = Spell(
        "magnetic_aura", SpellSchool.Electric, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(2), 0, new ApplyConditionEffect("magnetic_aura")) with { Cost = AbilityCost.BonusAction };

    /// <summary>Charged Shot (§7.25): reaction, self or ally within 6, 1 mana; the shot's target becomes Charged on a hit.</summary>
    public static readonly AbilityDefinition ChargedShot = Spell(
        "charged_shot", SpellSchool.Electric, Delivery.Ranged, 0, 6, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), 0, new ChargedShotEffect("charged")) with { Cost = AbilityCost.Reaction };

    /// <summary>
    /// Arc (§7.27): ranged 2–8 at two Charged units, 2 mana; 1d8 + Might to every enemy on the line between them (a roll
    /// each), grounding every unit on it.
    /// </summary>
    public static readonly AbilityDefinition Arc = Pair(Lightning(Spell(
        "arc", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.AnyUnit, "1d8",
        new ManaCost(2), 0, new DamageEffect(DiceExpression.Parse("1d8")))));

    /// <summary>
    /// Lodestone (§7.28): ranged 2–8 at two Charged units, 3 mana; each is pulled up to 3 cells toward the other, and if
    /// they meet both take 2d6 + Might.
    /// </summary>
    public static readonly AbilityDefinition Lodestone = Pair(Spell(
        "lodestone", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.AnyUnit, "2d6",
        new ManaCost(3), 0, new LodestoneEffect(3, DiceExpression.Parse("2d6"))));

    /// <summary>
    /// Lab spell: bonus action, free, at any cell within 9 (melee, so adjacent cells count): every unit within
    /// <paramref name="radius"/> of it becomes Charged (a roll per enemy). Sets up Electric tests.
    /// </summary>
    public static AbilityDefinition ChargeField(int radius) => WithArea(new RadiusArea(radius), Spell(
        $"charge_field_{radius}", SpellSchool.Electric, Delivery.Melee, 0, 9, TargetRule.Cell, "1d1",
        new ManaCost(0), 0, new ApplyConditionEffect("charged"))) with { Cost = AbilityCost.BonusAction };

    /// <summary>
    /// Lab spell: bonus action, free, at any cell within 9 (melee, so adjacent cells count): every unit within
    /// <paramref name="radius"/> of it becomes Wet (a roll per enemy). Sets up Flow tests.
    /// </summary>
    public static AbilityDefinition SoakField(int radius) => WithArea(new RadiusArea(radius), Spell(
        $"soak_field_{radius}", SpellSchool.Electric, Delivery.Melee, 0, 9, TargetRule.Cell, "1d1",
        new ManaCost(0), 0, new ApplyConditionEffect("wet"))) with { Cost = AbilityCost.BonusAction };

    /// <summary>
    /// Gust (MAGIC_SPEC §7.30): melee 1–3 at a cell (the cone's direction), 1 mana; cone 3: clears the steam, then every
    /// unit hit slides 1 cell (mass doesn't matter), collision 1d4 without Might.
    /// </summary>
    public static readonly AbilityDefinition Gust = WithArea(new ConeArea(3), Spell(
        "gust", SpellSchool.Flow, Delivery.Melee, 1, 3, TargetRule.Cell, "1d4",
        new ManaCost(1), 0, new ClearSteamEffect(), new SlideEffect(1, DiceExpression.Parse("1d4"), AddsMight: false)));

    /// <summary>Slipstream (§7.30): bonus action, self or ally within 4, 1 mana; the Slipstream condition.</summary>
    public static readonly AbilityDefinition Slipstream = Spell(
        "slipstream", SpellSchool.Flow, Delivery.Melee, 0, 4, TargetRule.SelfOrAlly, "1d1",
        new ManaCost(1), 0, new ApplyConditionEffect("slipstream")) with { Cost = AbilityCost.BonusAction };

    /// <summary>Condense (§7.30): a dry walkable cell within 1–2, 3 mana; it becomes wet.</summary>
    public static readonly AbilityDefinition Condense = Spell(
        "condense", SpellSchool.Flow, Delivery.Melee, 1, 2, TargetRule.Cell, "1d1", new ManaCost(3), 0, new CondenseEffect());

    /// <summary>
    /// Water Lash (§7.31): ranged 2–6 at an enemy, 1 water + 2 mana; 1d8 + Might and the target becomes Wet; the water
    /// lands on its cell, hit or miss.
    /// </summary>
    public static readonly AbilityDefinition WaterLash = Spell(
        "water_lash", SpellSchool.Flow, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d8",
        new WaterAndManaCost(1, 2), 0, new DamageEffect(DiceExpression.Parse("1d8")), new ApplyConditionEffect("wet"));

    /// <summary>
    /// Wave (§7.31): melee 1–4 at a cell (the line's direction), 2 water + 3 mana; a line of 4: every unit hit becomes Wet
    /// and slides 2 (collision 1d6 + Might); the water lands on the line's last 2 cells.
    /// </summary>
    public static readonly AbilityDefinition Wave = WithArea(new LineArea(4), Spell(
        "wave", SpellSchool.Flow, Delivery.Melee, 1, 4, TargetRule.Cell, "1d6", new WaterAndManaCost(2, 3), 0,
        new ApplyConditionEffect("wet"), new SlideEffect(2, DiceExpression.Parse("1d6"), AddsMight: true)));

    /// <summary>Draw Water (§7.31): bonus action, a dry cell 1–4, 1 mana + up to 2 water (at least 1); the water lands there.</summary>
    public static readonly AbilityDefinition DrawWater = Spell(
        "draw_water", SpellSchool.Flow, Delivery.Melee, 1, 4, TargetRule.Cell, "1d1",
        new WaterAndManaCost(2, 1, UpTo: true), 0, new DrawWaterEffect()) with { Cost = AbilityCost.BonusAction };

    /// <summary>Quench (§7.31): reaction, you or an ally within 3 about to be heated by a spell; 1 water + 1 mana.</summary>
    public static readonly AbilityDefinition Quench = Spell(
        "quench", SpellSchool.Flow, Delivery.Melee, 0, 3, TargetRule.SelfOrAlly, "1d1",
        new WaterAndManaCost(1, 1), 0, new QuenchEffect()) with { Cost = AbilityCost.Reaction };

    /// <summary>An electrician: the test <see cref="Mage"/> (Might 2, Finesse 0, Intellect 0, 10 mana) knowing <paramref name="spells"/>.</summary>
    public static UnitDefinition Electrician(params AbilityDefinition[] spells) => Mage() with { Spells = spells };

    /// <summary><paramref name="spell"/> as lightning through Charged units, jumping <paramref name="jumpRange"/> cells.</summary>
    public static AbilityDefinition Lightning(AbilityDefinition spell, int jumpRange = 0) =>
        spell with { Spell = spell.Spell! with { Conductor = "charged", JumpRange = jumpRange } };

    /// <summary><paramref name="spell"/> taking a second Charged unit target (Arc, Lodestone).</summary>
    public static AbilityDefinition Pair(AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { SecondTarget = true, TargetCondition = "charged" } };

    /// <summary>Lab spell: bonus action, free, the caster's thermal +<paramref name="amount"/> (sets up requirements).</summary>
    public static AbilityDefinition Warm(int amount) => Spell(
        $"warm_{amount}", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(0), amount) with { Cost = AbilityCost.BonusAction };

    /// <summary>Lab spell: the Action, free, the caster's thermal −<paramref name="amount"/> (leaves the bonus action free).</summary>
    public static AbilityDefinition Chill(int amount) => Spell(
        $"chill_{amount}", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(0), -amount);

    /// <summary>Lab spell: bonus action, free, ranged 1–6 at an enemy, target thermal +<paramref name="delta"/> (overloads).</summary>
    public static AbilityDefinition Scald(int delta) => Spell(
        $"scald_{delta}", SpellSchool.Thermal, Delivery.Melee, 1, 6, TargetRule.Enemy, "1d1",
        new ManaCost(0), 0, new ThermalEffect(delta)) with { Cost = AbilityCost.BonusAction };

    /// <summary>A thermalist: the test <see cref="Mage"/> (Might 2, Finesse 0, thermal ±6, 10 mana) knowing <paramref name="spells"/>.</summary>
    public static UnitDefinition Thermalist(params AbilityDefinition[] spells) => Mage() with { Spells = spells };

    /// <summary>
    /// A kineticist: the test <see cref="Mage"/> (Might 2, Finesse 0, 10 mana, AC 12, 20 HP) holding a Longsword and
    /// knowing <paramref name="spells"/>.
    /// </summary>
    public static UnitDefinition Kineticist(params AbilityDefinition[] spells) =>
        Mage() with { Items = UnitDefinition.Carry(Longsword), Spells = spells };

    /// <summary><paramref name="spell"/> with an area of effect.</summary>
    public static AbilityDefinition WithArea(SpellArea area, AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { Area = area } };

    /// <summary><paramref name="spell"/> castable only on a target with <paramref name="condition"/>.</summary>
    public static AbilityDefinition RequireTargetCondition(string condition, AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { TargetCondition = condition } };

    /// <summary>
    /// <paramref name="spell"/> paying <paramref name="thermal"/> (+ heat, − cold) and its mana, with no consequence
    /// (MAGIC_SPEC §4.2).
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
    /// Ice Wall for rule tests: mana only (no thermal cost); the wall starts at
    /// <paramref name="startThermal"/>.
    /// </summary>
    public static AbilityDefinition LabIceWall(int startThermal = -4) => IceWall with
    {
        Spell = IceWall.Spell! with
        {
            Cost = new ManaCost(4),
            Effects = [new WallEffect("ice_wall", "Ice Wall", 20, startThermal, 0, 1)],
        },
    };

    /// <summary>The test <see cref="Mage"/> knowing <paramref name="spells"/> (default Fire Bolt and a lab Ice Wall).</summary>
    public static UnitDefinition WallMage(params AbilityDefinition[] spells) =>
        Mage() with { Spells = spells.Length > 0 ? spells : [FireBolt, LabIceWall()] };

    /// <summary>
    /// The test <see cref="Mage"/> knowing only Fling, carrying <paramref name="items"/> (the first ammunition is
    /// loaded).
    /// </summary>
    public static UnitDefinition Flinger(params ItemStack[] items) => Mage() with { Items = items, Spells = [Fling] };

    /// <summary>
    /// A caster (20 HP, AC 12, Speed 6, 10 base mana, Might 2, other attributes 0 — so spells roll a plain d20 and
    /// deal dice + 2) knowing Push, Fire Bolt and Ice Grasp, with no weapon.
    /// </summary>
    public static UnitDefinition Mage(int mass = 2, int maxMana = 10, Attributes? attributes = null) =>
        new("mage", "Mage", 20, 12, 6, attributes ?? new Attributes(2, 0, 0, 0), [], [],
            Mass: mass, MaxMana: maxMana, Spells: [Push, FireBolt, IceGrasp]);

    /// <summary>
    /// The <see cref="Mage"/> with lab versions of its spells (same ids and mana costs): no thermal consequence on the
    /// caster and a Push that needs no kinetic, so a test can isolate one rule (consequence and kinetic costs have their
    /// own tests in <c>ResourceTests</c>).
    /// </summary>
    public static UnitDefinition LabMage(int mass = 2, int maxMana = 10, Attributes? attributes = null) =>
        Mage(mass, maxMana, attributes) with
        {
            Spells =
            [
                Push with { Spell = Push.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 0, 1) } },
                FireBolt with { Spell = FireBolt.Spell! with { CasterThermal = 0 } },
                IceGrasp with { Spell = IceGrasp.Spell! with { CasterThermal = 0 } },
            ],
        };

    /// <summary>
    /// Goblin Thermal Mage: MIG 1 FIN 3 INT 3 RES 1, base 4 HP / AC 10 / 2 mana; no weapon; Fire Bolt and Ice Grasp.
    /// </summary>
    public static readonly UnitDefinition GoblinThermalMage =
        new("goblin-thermal-mage", "Goblin Thermal Mage", 4, 10, 6, new Attributes(1, 3, 3, 1), [], [],
            Mass: 2, MaxMana: 2, Spells: [FireBolt, IceGrasp]);

    /// <summary>
    /// A spell ability; <paramref name="damage"/> is the previewed dice, <paramref name="casterThermal"/> the consequence on
    /// the caster's thermal.
    /// </summary>
    public static AbilityDefinition Spell(
        string id, SpellSchool school, Delivery delivery, int min, int max, TargetRule rule, string damage,
        EnergyCost cost, int casterThermal, params SpellEffect[] effects) =>
        new(new AbilityId(id), id, "", AbilitySource.Spell, delivery, min, max, true, rule,
            DiceExpression.Parse(damage), DamageType.Untyped, AbilityCost.Action, id,
            Spell: new SpellDefinition(school, cost, effects, casterThermal));

    /// <summary>A unit carrying <paramref name="weapons"/> (first in hand) with no innate abilities and no attributes.</summary>
    public static UnitDefinition Armed(int hp = 10, int ac = 12, params WeaponDefinition[] weapons) =>
        new("armed", "Armed", hp, ac, 6, default, UnitDefinition.Carry(weapons), []);

    /// <summary>
    /// A plain unit with innate <paramref name="abilities"/> (default: Strike and Bow) and Finesse
    /// <paramref name="finesse"/> (attack bonus, initiative and ranged defense); other attributes 0.
    /// </summary>
    public static UnitDefinition Dummy(
        int hp = 10, int ac = 12, int speed = 6, int finesse = 0, params AbilityDefinition[] abilities) =>
        new("dummy", "Dummy", hp, ac, speed, new Attributes(0, finesse, 0, 0), [],
            (abilities.Length > 0 ? abilities : [Strike, Bow]).Select(a => a with { Source = AbilitySource.Innate }).ToList());

    /// <summary>A melee weapon ability.</summary>
    public static AbilityDefinition Melee(string id, string damage, DamageType type = DamageType.Slashing) =>
        new(new AbilityId(id), id, "", AbilitySource.Weapon, Delivery.Melee, 1, 1, true, TargetRule.Enemy,
            DiceExpression.Parse(damage), type, AbilityCost.Action, id);

    /// <summary>A ranged weapon ability.</summary>
    public static AbilityDefinition Ranged(
        string id, int min, int max, string damage, DamageType type = DamageType.Piercing) =>
        new(new AbilityId(id), id, "", AbilitySource.Weapon, Delivery.Ranged, min, max, true, TargetRule.Enemy,
            DiceExpression.Parse(damage), type, AbilityCost.Action, "arrow");

    /// <summary>Starting equipment with only <paramref name="weaponId"/> in the right hand.</summary>
    public static IReadOnlyDictionary<EquipmentSlot, string> InHand(string weaponId) =>
        new Dictionary<EquipmentSlot, string> { [EquipmentSlot.RightHand] = weaponId };

    /// <summary>A weapon granting <paramref name="abilities"/>.</summary>
    public static WeaponDefinition Weapon(string id, params AbilityDefinition[] abilities) => new(id, id, abilities);

    private static UnitDefinition MakeUnit(
        string id, int hp, int ac, Attributes attributes, IReadOnlyList<ItemStack> items) =>
        new(id, id, hp, ac, Speed: 6, attributes, items, []);
}
