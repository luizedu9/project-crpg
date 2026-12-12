using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The Chemistry school (Rulebook §16), its components (§9.8) and conditions (Venom Coating, Poisoned, Corroded, Hardened;
/// §7). 'A' is the test mage (Might 2, Intellect 0, 10 mana, Defense 12, 20 HP) knowing the spells given, so with full
/// Catalyst, Solvent and Precipitate (3 each); other letters are 30 HP dummies (Defense 12, Strike 1d6+2).
/// <see cref="Mark"/> is a lab spell (no roll, no token, no mana) giving a unit conditions. In maps <c>,</c> is water,
/// <c>&amp;</c> oil, <c>*</c> fire, <c>=</c> ice. Initiative rolls come first, one per unit in argument order (A rolls 20).
/// </summary>
public sealed class ChemistryTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly AbilityDefinition AcidFlask = Chemical(TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.Spell(
            "acid_flask", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
            new ComponentCost(1, 0, 0, 1),
            new DamageEffect(DiceExpression.Parse("1d6")) { ObjectMultiplier = 2 },
            new ApplyConditionEffect("corroded")))));

    private static readonly AbilityDefinition Dissolve = Chemical(TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.Spell(
            "dissolve", SpellSchool.Chemistry, Delivery.Melee, 1, 1, TargetRule.Enemy, "2d6", new ManaCost(2),
            new DamageEffect(DiceExpression.Parse("2d6"))
            {
                BoostCondition = "corroded", BoostedDamage = DiceExpression.Parse("3d6"),
            },
            new RemoveConditionEffect("corroded")))));

    private static readonly AbilityDefinition Etch = Chemical(TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.Spell(
            "etch", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Enemy, "2d6", new ComponentCost(1, 0, 0, 2),
            new DamageEffect(DiceExpression.Parse("2d6")), new ApplyConditionEffect("brittle")))));

    private static readonly AbilityDefinition CryogenFlask = Chemical(TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
            "cryogen_flask", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d6", new ComponentCost(0, 1, 0, 2),
            new DamageEffect(DiceExpression.Parse("1d6")) { AddsMight = false }, new ApplyConditionEffect("supercooled"))))));

    private static readonly AbilityDefinition VenomCoating = TestContent.Spell(
        "venom_coating", SpellSchool.Chemistry, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ComponentCost(0, 1, 0, 1), new ApplyConditionEffect("venom_coating")) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition MineralCrust = TestContent.Spell(
        "mineral_crust", SpellSchool.Chemistry, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ComponentCost(0, 0, 1, 1), new ApplyConditionEffect("hardened")) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Quicklime = Chemical(TestContent.WithIntellect(TestContent.WithTokens(3,
        TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
            "quicklime", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d6", new ComponentCost(1, 0, 0, 2),
            new DamageEffect(DiceExpression.Parse("1d6")), new QuicklimeEffect(DiceExpression.Parse("1d6")))))));

    private static readonly AbilityDefinition OilSlick = TestContent.WithTokens(2, TestContent.WithArea(new SquareArea(),
        TestContent.Spell(
            "oil_slick", SpellSchool.Chemistry, Delivery.Ranged, 1, 5, TargetRule.Cell, "1d1", new ComponentCost(1, 0, 0, 1),
            new OilEffect()))) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition ToxicCloud = TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "toxic_cloud", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d1",
            new ComponentCost(0, 2, 0, 2), new ToxicCloudEffect())) with { Attack = AttackAttribute.None, Tokens = 1 };

    private static readonly AbilityDefinition Tincture = TestContent.WithTokens(2, TestContent.Spell(
        "tincture", SpellSchool.Chemistry, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d4", new ComponentCost(0, 0, 1, 2),
        new HealingEffect(DiceExpression.Parse("1d4")), new RemoveConditionEffect("poisoned")))
        with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Purge = TestContent.Spell(
        "purge", SpellSchool.Chemistry, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1", new ComponentCost(0, 1, 0, 1),
        new[] { "poisoned", "corroded", "radiated", "wet", "charged", "scorched", "chilled" }
            .Select(c => (SpellEffect)new RemoveConditionEffect(c)).ToArray()) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Synthesize = TestContent.WithTokens(3, TestContent.Spell(
        "synthesize", SpellSchool.Chemistry, Delivery.Melee, 0, 0, TargetRule.Self, "1d1", new ManaCost(3),
        new SynthesizeEffect())) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition ReactiveSalve = TestContent.Spell(
        "reactive_salve", SpellSchool.Chemistry, Delivery.Melee, 0, 3, TargetRule.Self, "1d4",
        new ComponentCost(0, 0, 1, 1), new ReactiveSalveEffect(DiceExpression.Parse("1d4")))
        with { Cost = AbilityCost.Reaction, Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Alkahest = Chemical(TestContent.WithIntellect(TestContent.WithTokens(3,
        TestContent.Spell(
            "alkahest", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Enemy, "2d6", new ComponentCost(2, 0, 0, 3),
            new DamageEffect(DiceExpression.Parse("2d6")) { IgnoresResistance = true }, new RemoveBeneficialEffect()))));

    private static readonly AbilityDefinition Panacea = TestContent.WithTokens(3, TestContent.WithArea(new RadiusArea(2),
        TestContent.Spell(
            "panacea", SpellSchool.Chemistry, Delivery.Melee, 0, 0, TargetRule.Self, "1d6", new ComponentCost(0, 0, 2, 3),
            new HealingEffect(DiceExpression.Parse("1d6")), new RemoveConditionEffect("poisoned"),
            new RemoveConditionEffect("corroded")))) is var panacea
        ? panacea with { Attack = AttackAttribute.None, Spell = panacea.Spell! with { AlliesOnly = true } }
        : null!;



    /// <summary>Lab spell: free, no roll, no sight, any unit within 9 gains <paramref name="conditions"/>.</summary>
    private static AbilityDefinition Mark(params string[] conditions) => TestContent.Spell(
        "mark_" + string.Join("_", conditions), SpellSchool.Electric, Delivery.Ranged, 0, 9, TargetRule.AnyUnit, "1d1",
        new ManaCost(0), conditions.Select(c => (SpellEffect)new ApplyConditionEffect(c)).ToArray())
        with { Attack = AttackAttribute.None, RequiresLineOfSight = false, Tokens = 0 };

    /// <summary>Lab spell: free, no roll, no sight: 1d1 + Might (3) to any unit within 9.</summary>
    private static readonly AbilityDefinition Hurt = TestContent.Spell(
        "hurt", SpellSchool.Electric, Delivery.Ranged, 0, 9, TargetRule.AnyUnit, "1d1", new ManaCost(0),
        new DamageEffect(DiceExpression.Parse("1d1"))) with
        {
            Attack = AttackAttribute.None, RequiresLineOfSight = false, Tokens = 0,
        };

    private static AbilityDefinition Chemical(AbilityDefinition spell) => spell with { DamageType = DamageType.Chemical };

    private static UnitDefinition Chemist(params AbilityDefinition[] spells) => TestContent.Arcwright() with { Spells = spells };

    private static (char, UnitDefinition, Faction) Caster(params AbilityDefinition[] spells) => ('A', Chemist(spells), P);

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static (char, UnitDefinition, Faction) Friend(char marker) => (marker, TestContent.Dummy(hp: 30), P);

    private static int Left(TestBattle battle, char marker, PoolKind component) => battle.UnitOf(marker).Pool(component).Value;

    private static bool Has(TestBattle battle, int x, int y, GroundState state) =>
        battle.State.Ground.Has(new GridPos(x, y), state);

    private static ValidationReason Reason(TestBattle battle, char marker, AbilityDefinition spell, GridPos cell) =>
        battle.Engine.Validate(new UseAbilityCommand(Id(marker), spell.Id, cell)).Reason;

    // ---- Components (Rulebook §9.2, §9.8)

    [Fact]
    public void AChemist_HasThreeOfEachComponent_AndAUnitWithoutAChemistrySpellHasNone()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1), Caster(AcidFlask), Foe('c'));

        foreach (var component in Unit.Components)
        {
            Assert.True(battle.UnitOf('A').HasPool(component));
            Assert.Equal(3, Left(battle, 'A', component));
            Assert.Equal(3, battle.UnitOf('A').Pool(component).Max);
            Assert.False(battle.UnitOf('c').HasPool(component));
        }

        Assert.Equal(ValidationReason.NotEnoughComponents, new ComponentCost(1, 0, 0, 0).Plan(battle.UnitOf('c')).Reason);
        Assert.Equal(ValidationReason.NotEnoughComponents, new ComponentCost(0, 4, 0, 0).Plan(battle.UnitOf('A')).Reason);
    }

    [Fact]
    public void AlembicBracers_RaiseTheComponentChosenWhenEquipped()
    {
        var bracers = new GearDefinition("alembic_bracers", "Alembic Bracers", [EquipmentSlot.Hands])
        {
            Bonuses = new GearBonuses { ComponentMax = 1 },
        };
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1),
            ('A', Chemist(AcidFlask) with { Items = [new ItemStack(bracers)] }, P), Foe('c'));

        var result = battle.Engine.Execute(
            new EquipItemCommand(Id('A'), "alembic_bracers", Component: PoolKind.Catalyst));

        Assert.True(result.IsAccepted);
        Assert.Equal(4, battle.UnitOf('A').Catalyst.Max);
        Assert.Equal(3, battle.UnitOf('A').Precipitate.Max);
        Assert.Equal(PoolKind.Catalyst, battle.UnitOf('A').BoostedComponent);
        Assert.False(battle.Engine.Validate(
            new EquipItemCommand(Id('A'), "alembic_bracers", Component: PoolKind.Heat)).IsValid);
    }

    [Fact]
    public void AfterACombat_TheComponentsFillUpAgain()
    {
        var parsed = TestMap.Parse(["A..g.................f"]);
        var chemist = Chemist(AcidFlask) with { InnateAbilities = [TestContent.Strike with { Source = AbilitySource.Innate }] };
        var placements = new List<UnitPlacement>
        {
            new(Id('A'), chemist, P, parsed.At('A'), Facing.East),
            new(Id('g'), TestContent.Dummy(hp: 9), E, parsed.At('g'), Facing.West),
            new(Id('f'), TestContent.Dummy(), E, parsed.At('f'), Facing.West),
        };
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, placements, null, null, BattleMode.Exploration),
            new FixedDiceRoller(20, 1, 15, 3, 19, 4), AlwaysReact);
        engine.Start();
        engine.Execute(new MoveCommand(Id('A'), new GridPos(1, 0))); // spotted: the combat starts
        engine.Execute(new UseAbilityCommand(Id('A'), AcidFlask.Id, new GridPos(3, 0))); // 5: g has 4 left
        Assert.Equal(2, engine.State.GetUnit(Id('A')).Catalyst.Value);
        engine.Execute(new EndTurnCommand(Id('A')));
        engine.Execute(new EndTurnCommand(Id('g')));
        engine.Execute(new MoveCommand(Id('A'), new GridPos(2, 0)));

        var result = engine.Execute(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(3, 0)));

        Assert.Contains(result.Events, e => e is CombatEnded);
        Assert.Equal(3, engine.State.GetUnit(Id('A')).Catalyst.Value);
        Assert.Contains(result.Events, e => e is ResourceChanged { Pool: PoolKind.Catalyst, Cause: ResourceChangeCause.Refill });
    }

    // ---- Acid Flask and Dissolve

    [Theory]
    [InlineData(15, 5 + 3)]       // Hit: 3 + 2 Might, + 3 Vulnerability
    [InlineData(10, 3 + 3)]       // Graze: (3 + 2) / 2 → 3, then + 3
    public void AcidFlask_OnAChemicalVulnerableFoe_DealsThreeMore(int d20, int dealt)
    {
        var golem = TestContent.Dummy(hp: 30) with
        {
            Resistances = new Dictionary<DamageType, int> { [DamageType.Physical] = 3, [DamageType.Chemical] = -3 },
        };
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, d20, 3), Caster(AcidFlask), ('c', golem, E));

        var result = battle.Use('A', AcidFlask, 'c');

        Assert.Contains(result.Events, e => e is DamageDealt { Type: DamageType.Chemical, Adjusted: 3 } d && d.Amount == dealt);
        Assert.Equal(30 - dealt, battle.UnitOf('c').Hp);
    }

    [Theory]
    [InlineData(0, -3)] // no Fire Resistance: Fire Vulnerability 3
    [InlineData(5, 2)]  // Fire Resistance 5 → 2
    public void Corroded_LowersFireResistanceByThree_WhileItLasts(int fireResistance, int corroded)
    {
        var golem = TestContent.Dummy(hp: 30) with
        {
            Resistances = new Dictionary<DamageType, int> { [DamageType.Fire] = fireResistance },
        };
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 3), Caster(AcidFlask), ('c', golem, E));

        battle.Use('A', AcidFlask, 'c');

        Assert.Equal(corroded, battle.UnitOf('c').Resistance(DamageType.Fire));
        Assert.Equal(0, battle.UnitOf('c').Resistance(DamageType.Chemical)); // only Fire changes
    }

    [Fact]
    public void AcidFlask_SpendsACatalystAndMana_Deals1d6PlusMightChemical_AndCorrodes()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 3), Caster(AcidFlask), Foe('c'));

        var result = battle.Use('A', AcidFlask, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(25, battle.UnitOf('c').Hp);
        Assert.Contains(result.Events, e => e is DamageDealt { Amount: 5, Type: DamageType.Chemical });
        Assert.True(battle.UnitOf('c').HasCondition("corroded"));
        Assert.Equal(10, battle.UnitOf('c').CurrentDefense()); // Corroded: −2 Defense
        Assert.Equal(2, Left(battle, 'A', PoolKind.Catalyst));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
        Assert.Contains(result.Events, e => e is ResourceChanged
        {
            Pool: PoolKind.Catalyst, Before: 3, After: 2, Cause: ResourceChangeCause.Cost,
        });
    }

    [Fact]
    public void AcidFlask_WithNoCatalystLeft_CantBeCast()
    {
        var cheap = AcidFlask with { Tokens = 1 };
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 1, 1, 1), Caster(cheap), Foe('c'));
        battle.Use('A', cheap, 'c');
        battle.Use('A', cheap, 'c');
        battle.Use('A', cheap, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.Equal(0, Left(battle, 'A', PoolKind.Catalyst));
        Assert.Equal(ValidationReason.NotEnoughComponents, Reason(battle, 'A', cheap, battle.UnitOf('c').Position));
    }

    [Fact]
    public void AcidFlask_Graze_HalvesTheDamage_AndGivesNoCorroded_ButSpendsTheCatalyst()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 9, 3), Caster(AcidFlask), Foe('c'));

        battle.Use('A', AcidFlask, 'c');

        Assert.Equal(27, battle.UnitOf('c').Hp); // 5 halved, rounded up
        Assert.False(battle.UnitOf('c').HasCondition("corroded"));
        Assert.Equal(2, Left(battle, 'A', PoolKind.Catalyst));
    }

    [Fact]
    public void AcidFlask_OnAnObject_HitsWithoutARoll_ForDoubleDamage()
    {
        var pillar = TestContent.LabWall(12, cells: 1);
        var battle = Started(["A..&.", ".....", "....c"], new FixedDiceRoller(20, 1, 3),
            Caster(pillar, AcidFlask with { Tokens = 1 }), Foe('c'));
        battle.Use('A', pillar, new GridPos(3, 0));

        var result = battle.Use('A', AcidFlask with { Tokens = 1 }, new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(2, battle.State.UnitAt(new GridPos(3, 0))!.Hp); // 12 − 2 × (3 + 2)
        Assert.False(battle.State.UnitAt(new GridPos(3, 0))!.HasCondition("corroded")); // objects hold no conditions
    }

    [Fact]
    public void Dissolve_Deals2d6PlusMight_ForTwoMana()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 1, 2), Caster(Dissolve), Foe('c'));

        var result = battle.Use('A', Dissolve, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(25, battle.UnitOf('c').Hp); // 1 + 2 + Might 2
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.Equal(3, Left(battle, 'A', PoolKind.Catalyst));
    }

    [Fact]
    public void Dissolve_OnACorrodedEnemy_DealsOneMoreD6_AndEndsCorroded()
    {
        var corrode = Mark("corroded");
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 1, 2, 3), Caster(corrode, Dissolve), Foe('c'));
        battle.Use('A', corrode, 'c');

        var result = battle.Use('A', Dissolve, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(22, battle.UnitOf('c').Hp); // 1 + 2 + 3 + Might 2
        Assert.False(battle.UnitOf('c').HasCondition("corroded"));
    }

    // ---- Etch and Cryogen Flask (Rulebook §7, §16)

    [Fact]
    public void Etch_Deals2d6PlusMightChemical_AndMakesTheTargetBrittle_PhysicalVulnerabilityThree()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 1, 2), Caster(Etch), Foe('c'));

        var result = battle.Use('A', Etch, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(25, battle.UnitOf('c').Hp); // 1 + 2 + Might 2
        Assert.True(battle.UnitOf('c').HasCondition("brittle"));
        Assert.Equal(-3, battle.UnitOf('c').Resistance(DamageType.Physical));
        Assert.Equal(2, Left(battle, 'A', PoolKind.Catalyst));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void CryogenFlask_HitsTheArea_AndMakesEachUnitHitSupercooled_IceVulnerabilityThree()
    {
        var battle = Started(["A....", "...cd"], new FixedDiceRoller(20, 1, 1, 15, 2), Caster(CryogenFlask), Foe('c'), Foe('d'));

        var result = battle.Use('A', CryogenFlask, new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        foreach (var foe in new[] { 'c', 'd' })
        {
            Assert.Equal(28, battle.UnitOf(foe).Hp); // 2, no Might, one roll for the area
            Assert.True(battle.UnitOf(foe).HasCondition("supercooled"));
            Assert.Equal(-3, battle.UnitOf(foe).Resistance(DamageType.Ice));
            Assert.Equal(0, battle.UnitOf(foe).Resistance(DamageType.Physical));
        }

        Assert.Equal(2, Left(battle, 'A', PoolKind.Solvent));
    }

    // ---- Venom Coating, Poisoned and Mineral Crust (Rulebook §7)

    [Fact]
    public void VenomCoating_TheNextBasicAttackPoisonsOnAHit_AndPoisonedDeals1d4ChemicalAtTurnStart()
    {
        var battle = Started(["Abc"], new FixedDiceRoller(20, 10, 5, 15, 3, 2), Caster(VenomCoating), Friend('b'), Foe('c'));
        battle.Use('A', VenomCoating, 'b');
        Assert.True(battle.UnitOf('b').HasCondition("venom_coating"));
        Assert.Equal(2, Left(battle, 'A', PoolKind.Solvent));
        battle.EndTurn('A');

        battle.Use('b', TestContent.Strike, 'c'); // d20 15 hits: 3 + 2

        Assert.False(battle.UnitOf('b').HasCondition("venom_coating"));
        Assert.True(battle.UnitOf('c').HasCondition("poisoned"));
        var turn = battle.EndTurn('b'); // c's turn starts: Poisoned 1d4 = 2, no Might
        Assert.Contains(turn.Events, e => e is DamageDealt { Amount: 2, Type: DamageType.Chemical });
        Assert.Equal(23, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void VenomCoating_IsUsedUpOnAMiss_WithoutPoisoning()
    {
        var battle = Started(["Abc"], new FixedDiceRoller(20, 10, 5, 1), Caster(VenomCoating), Friend('b'), Foe('c'));
        battle.Use('A', VenomCoating, 'b');
        battle.EndTurn('A');

        battle.Use('b', TestContent.Strike, 'c');

        Assert.False(battle.UnitOf('b').HasCondition("venom_coating"));
        Assert.False(battle.UnitOf('c').HasCondition("poisoned"));
    }

    [Fact]
    public void MineralCrust_HardensAnAlly_PlusTwoDefense_ForAPrecipitate()
    {
        var battle = Started(["Ab", "..", "z."], new FixedDiceRoller(20, 1, 1), Caster(MineralCrust), Friend('b'), Foe('z'));
        var before = battle.UnitOf('b').CurrentDefense();

        var result = battle.Use('A', MineralCrust, 'b');

        Assert.True(result.IsAccepted);
        Assert.True(battle.UnitOf('b').HasCondition("hardened"));
        Assert.Equal(before + 2, battle.UnitOf('b').CurrentDefense());
        Assert.Equal(2, Left(battle, 'A', PoolKind.Precipitate));
    }

    // ---- Quicklime (radius 1)

    [Fact]
    public void Quicklime_HitsEveryUnitInItsArea_AWetOneAlsoTakesFireAndHeat_TheWaterDriesAndTheOilIgnites()
    {
        // c steps onto the water at (3,0) (Wet); the area around it holds water at (2,1) and oil at (4,1)
        var battle = Started(["A..,c.", "..,.&."], new FixedDiceRoller(20, 1, 15, 3, 4), Caster(Quicklime), Foe('c'));
        battle.EndTurn('A');
        battle.Move('c', new GridPos(3, 0));
        Assert.True(battle.UnitOf('c').HasCondition("wet"));
        battle.EndTurn('c');

        var result = battle.Use('A', Quicklime, new GridPos(3, 0));

        Assert.True(result.IsAccepted);
        Assert.Equal(21, battle.UnitOf('c').Hp); // 3 + 2 Chemical, 4 Fire
        Assert.Contains(result.Events, e => e is DamageDealt { Amount: 4, Type: DamageType.Fire });
        Assert.False(battle.UnitOf('c').HasCondition("wet"));
        Assert.True(battle.UnitOf('c').HasCondition("scorched")); // a heating effect: Wet ends, Scorched
        Assert.False(battle.State.IsWet(new GridPos(3, 0)));
        Assert.False(battle.State.IsWet(new GridPos(2, 1)));
        Assert.True(Has(battle, 4, 1, GroundState.Burning));
        Assert.Empty(battle.State.AreaEffects.CellsWith(AreaEffect.Steam));
        Assert.Equal(2, Left(battle, 'A', PoolKind.Catalyst));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Quicklime_AgainstADryTarget_IsOnlyItsChemicalDamage_AndItCanBeAimedAtAnyCell()
    {
        var battle = Started(["A..c", "....", "z..."], new FixedDiceRoller(20, 1, 1, 15, 3), Caster(Quicklime), Foe('c'), Foe('z'));
        Assert.Equal(ValidationReason.None, Reason(battle, 'A', Quicklime, new GridPos(3, 2)));

        battle.Use('A', Quicklime, new GridPos(3, 0));

        Assert.Equal(25, battle.UnitOf('c').Hp);
        Assert.False(battle.UnitOf('c').HasCondition("scorched"));
    }

    // ---- Oil Slick and Toxic Cloud

    [Fact]
    public void OilSlick_OilsTheSquare_AndOilOnAFireCatchesAtOnce_SpreadingThroughConnectedOil()
    {
        // the square toward A from (3,2): (2,1) (3,1) (2,2) (3,2); (2,1) burns; (4,1) is oil beside it
        var battle = Started(["A....", "..*.&", "z...."], new FixedDiceRoller(20, 1), Caster(OilSlick), Foe('z'));

        var result = battle.Use('A', OilSlick, new GridPos(3, 2));

        Assert.True(result.IsAccepted);
        Assert.Contains(result.Events, e => e is GroundChanged { State: GroundState.Oil, Cause: GroundChangeCause.Oiled });
        foreach (var (x, y) in new[] { (2, 1), (3, 1), (2, 2), (3, 2), (4, 1) })
        {
            Assert.True(Has(battle, x, y, GroundState.Burning), $"({x},{y}) burns");
            Assert.False(Has(battle, x, y, GroundState.Oil), $"({x},{y}) has no oil left");
        }
    }

    [Fact]
    public void OilSlick_OnPlainGround_LeavesOil_ForACatalyst()
    {
        var battle = Started(["A....", ".....", "z...."], new FixedDiceRoller(20, 1), Caster(OilSlick), Foe('z'));

        battle.Use('A', OilSlick, new GridPos(3, 2));

        Assert.Equal(4, battle.State.Ground.CellsWith(GroundState.Oil).Count);
        Assert.Equal(2, Left(battle, 'A', PoolKind.Catalyst));
    }

    [Fact]
    public void ToxicCloud_FillsTheCellAndItsNeighbours_ForThreeRoundEnds_SpendingTwoSolvent()
    {
        var battle = Started(["A.....", "......", "z....."], new FixedDiceRoller(20, 1), Caster(ToxicCloud), Foe('z'));

        var result = battle.Use('A', ToxicCloud, new GridPos(4, 1));

        Assert.True(result.IsAccepted);
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(9, battle.State.AreaEffects.CellsWith(AreaEffect.ToxicCloud).Count);
        Assert.Equal(3, battle.State.AreaEffects.RoundsLeft(new GridPos(4, 1), AreaEffect.ToxicCloud));
        Assert.Equal(1, Left(battle, 'A', PoolKind.Solvent));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.False(battle.State.Map.BlocksSight(new GridPos(4, 1))); // it doesn't block sight
    }

    [Fact]
    public void ToxicCloud_PoisonsAUnitThatWalksIntoIt_NoRoll()
    {
        var battle = Started(["A.....", "......", "z....."], new FixedDiceRoller(20, 1), Caster(ToxicCloud), Foe('z'));
        battle.Use('A', ToxicCloud, new GridPos(4, 1));
        battle.EndTurn('A');

        battle.Move('z', new GridPos(3, 2));

        Assert.True(battle.UnitOf('z').HasCondition("poisoned"));
    }

    [Fact]
    public void ToxicCloud_PoisonsAUnitThatStartsItsTurnInside()
    {
        var battle = Started(["A...c.", "......", "......"], new FixedDiceRoller(20, 1, 2), Caster(ToxicCloud), Foe('c'));
        battle.Use('A', ToxicCloud, new GridPos(4, 1));
        Assert.False(battle.UnitOf('c').HasCondition("poisoned")); // it didn't enter

        battle.EndTurn('A');

        Assert.True(battle.UnitOf('c').HasCondition("poisoned"));
    }

    // ---- Tincture, Purge and Panacea

    [Fact]
    public void Tincture_HealsAnAlly1d4PlusMight_AndEndsPoisoned()
    {
        var poison = Mark("poisoned");
        var battle = Started(["Ab", "..", "z."], new FixedDiceRoller(20, 1, 1, 1, 1, 2), Caster(Hurt, poison, Tincture), Friend('b'), Foe('z'));
        battle.Use('A', Hurt, 'b');
        battle.Use('A', Hurt, 'b');
        battle.Use('A', poison, 'b');

        var result = battle.Use('A', Tincture, 'b');

        Assert.True(result.IsAccepted);
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(28, battle.UnitOf('b').Hp); // 24 + 2 + Might 2
        Assert.False(battle.UnitOf('b').HasCondition("poisoned"));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.Equal(2, Left(battle, 'A', PoolKind.Precipitate));
    }

    [Fact]
    public void Purge_EndsPoisonedCorrodedRadiatedWetChargedScorchedAndChilled()
    {
        var mark = Mark("poisoned", "corroded", "radiated", "wet", "charged", "scorched", "chilled");
        var battle = Started(["Ab", "..", "z."], new FixedDiceRoller(20, 1, 1), Caster(mark, Purge), Friend('b'), Foe('z'));
        battle.Use('A', mark, 'b');

        battle.Use('A', Purge, 'b');

        Assert.Empty(battle.UnitOf('b').Conditions);
        Assert.Equal(2, Left(battle, 'A', PoolKind.Solvent));
    }

    [Fact]
    public void Panacea_HealsYouAndYourAlliesWithinTwo_EndingPoisonedAndCorroded_ButNotEnemies()
    {
        var mark = Mark("poisoned", "corroded");
        var battle = Started(["Ab.", "..z", "..."], new FixedDiceRoller(20, 1, 1, 1, 1, 1, 4),
            Caster(Hurt, mark, Panacea), Friend('b'), Foe('z'));
        battle.Use('A', Hurt, 'b');
        battle.Use('A', mark, 'b');
        battle.Use('A', Hurt, 'z');
        battle.Use('A', mark, 'z');
        battle.Use('A', Hurt, 'A');

        var result = battle.Use('A', Panacea, 'A');

        Assert.True(result.IsAccepted);
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Single(result.Events, e => e is DiceRolled { Purpose: RollPurpose.Healing, Shared: true }); // one roll for all
        Assert.Contains(result.Events, e => e is UnitHealed { Amount: 3 } h && h.Unit == battle.UnitOf('A').Id); // 17 + 4 + 2, capped at 20
        Assert.Contains(result.Events, e => e is UnitHealed { Amount: 3 } h && h.Unit == battle.UnitOf('b').Id); // 27 + 4 + 2, capped at 30
        Assert.Equal(20, battle.UnitOf('A').Hp);
        Assert.Equal(30, battle.UnitOf('b').Hp);
        Assert.False(battle.UnitOf('b').HasCondition("poisoned") || battle.UnitOf('b').HasCondition("corroded"));
        Assert.Equal(27, battle.UnitOf('z').Hp);
        Assert.True(battle.UnitOf('z').HasCondition("poisoned"));
        Assert.Equal(1, Left(battle, 'A', PoolKind.Precipitate));
    }

    // ---- Alkahest

    [Theory]
    [InlineData(5, 25)]  // Chemical Resistance 5 is ignored: 1 + 2 + Might 2
    [InlineData(0, 25)]
    [InlineData(-3, 22)] // a Chemical Vulnerability still applies
    public void Alkahest_IgnoresResistance_ButNotVulnerability(int chemicalResistance, int hpLeft)
    {
        var golem = TestContent.Dummy(hp: 30) with
        {
            Resistances = new Dictionary<DamageType, int> { [DamageType.Chemical] = chemicalResistance },
        };
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 1, 2), Caster(Alkahest), ('c', golem, E));

        var result = battle.Use('A', Alkahest, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(hpLeft, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void Alkahest_OnAHit_EndsEveryBeneficialCondition_ButNotTheHarmfulOnes()
    {
        var mark = Mark("hardened", "braced", "poisoned");
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 19, 1, 2), Caster(mark, Alkahest), Foe('c'));
        battle.Use('A', mark, 'c');

        var result = battle.Use('A', Alkahest, 'c');

        Assert.True(result.IsAccepted);
        Assert.False(battle.UnitOf('c').HasCondition("hardened"));
        Assert.False(battle.UnitOf('c').HasCondition("braced"));
        Assert.True(battle.UnitOf('c').HasCondition("poisoned"));
        Assert.Contains(result.Events, e => e is ConditionRemoved { ConditionId: "hardened" });
        Assert.Equal(1, Left(battle, 'A', PoolKind.Catalyst));
        Assert.Equal(7, battle.UnitOf('A').Mana.Value);
    }

    // ---- Refilling: Synthesize (Rulebook §16)

    [Fact]
    public void Synthesize_GainsThreeRandomComponents_OneAtATime_SkippingFullOnes_AndIsRefusedWhenAllAreFull()
    {
        var acid = AcidFlask with { Tokens = 0 };
        var crust = MineralCrust with { Tokens = 0 };
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 3, 2), Caster(acid, crust, Synthesize), Foe('c'));
        Assert.Equal(ValidationReason.NoEffect, Reason(battle, 'A', Synthesize, battle.UnitOf('A').Position));
        battle.Use('A', acid, 'c');
        battle.Use('A', crust, 'A');

        var result = battle.Use('A', Synthesize, 'A');

        // Catalyst 2, Solvent 3, Precipitate 2: a d2 between Catalyst and Precipitate picks Precipitate (2); then only
        // Catalyst is open, no roll; then all three are full and the third gain is lost
        Assert.True(result.IsAccepted);
        foreach (var component in Unit.Components)
        {
            Assert.Equal(3, Left(battle, 'A', component));
        }

        Assert.Equal(2, result.Events.Count(e => e is ResourceChanged { Cause: ResourceChangeCause.Gain }));
        Assert.Equal(5, battle.UnitOf('A').Mana.Value); // 10 − 1 − 1 − 3
        Assert.Equal(0, battle.UnitOf('A').Resources.Tokens);
    }

    // ---- Reactive Salve

    [Fact]
    public void ReactiveSalve_HealsAnAllyWithinThreeThatJustTookDamage()
    {
        var battle = Started(["A.b", "..z"], new FixedDiceRoller(20, 1, 10, 15, 4, 3), Caster(ReactiveSalve), Friend('b'), Foe('z'));
        battle.EndTurn('A');
        battle.EndTurn('b');

        var result = battle.Use('z', TestContent.Strike, 'b'); // 4 + 2 = 6, then 3 + Might 2 healed

        Assert.Contains(result.Events, e => e is ReactionUsed { Trigger: ReactionTrigger.AllyHurt });
        Assert.Equal(29, battle.UnitOf('b').Hp);
        Assert.Equal(2, Left(battle, 'A', PoolKind.Precipitate));
        Assert.False(battle.UnitOf('A').HasReaction);
    }

    [Fact]
    public void ReactiveSalve_IsOfferedAfterTheWholeCast_NotBetweenItsTargets()
    {
        // an enemy area spell hits b, then A; the Salve (window 3, Rulebook §6.1) waits for the cast to resolve
        var blast = TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
            "lab_blast", SpellSchool.Electric, Delivery.Ranged, 1, 6, TargetRule.Cell, "1d4", new ManaCost(1),
            new DamageEffect(DiceExpression.Parse("1d4"))));
        var battle = Started(["b.A", "...", "..z"], new FixedDiceRoller(20, 10, 15, 15, 3, 3, 2),
            Caster(ReactiveSalve), Friend('b'), ('z', Chemist(blast), E));
        battle.EndTurn('A');

        var events = battle.Use('z', blast, new GridPos(1, 0)).Events.ToList();

        var salve = events.FindIndex(e => e is ReactionUsed { Trigger: ReactionTrigger.AllyHurt });
        Assert.True(salve > events.FindIndex(e => e is DamageDealt d && d.Target == Id('A')));
        Assert.Single(events.OfType<UnitHealed>());
        Assert.True(battle.UnitOf('b').Hp > 30 - 5);
    }

    [Fact]
    public void ReactiveSalve_IsNotOfferedForTheCastersOwnWounds()
    {
        var battle = Started(["Az"], new FixedDiceRoller(20, 1, 15, 4), Caster(ReactiveSalve), Foe('z'));
        battle.EndTurn('A');

        var result = battle.Use('z', TestContent.Strike, 'A');

        Assert.DoesNotContain(result.Events, e => e is ReactionUsed);
        Assert.True(battle.UnitOf('A').HasReaction);
    }
}
