using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>The four attributes and melee / ranged delivery (Rulebook §3).</summary>
public sealed class AttributeTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>Thermal limits ±3, no decay: two bolts on the same target overload it.</summary>
    private static readonly RulesConfig Tight = RulesConfig.Default with
    {
        Magic = MagicRules.Default with { ThermalMin = -3, ThermalMax = 3, ThermalDecayPerTurn = 0 },
    };

    [Fact]
    public void DerivedNumbers_ComeFromBaseValuesAndAttributes()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Emberwarden with { MaxMana = 8 }, P), ('c', TestContent.Dummy(), E));

        var emberwarden = battle.UnitOf('A'); // MIG 2 FIN 4 INT 1 RES 1, base 13 HP / Defense 11 / 8 mana

        Assert.Equal(16, emberwarden.MaxHp);
        Assert.Equal(16, emberwarden.Hp);
        Assert.Equal(10, emberwarden.Mana.Max);
        Assert.Equal(10, emberwarden.Kinetic.Max);
        Assert.Equal((-7, 7), (emberwarden.Thermal.Min, emberwarden.Thermal.Max));
        Assert.Equal(11, emberwarden.Defense);
        Assert.Equal(11, emberwarden.DefenseAgainst(Delivery.Melee)); // no attribute adds to Defense (Rulebook §2.2)
        Assert.Equal(11, emberwarden.DefenseAgainst(Delivery.Ranged));
        Assert.Equal((4, 2), (emberwarden.AttackBonusFor(emberwarden.Abilities[0]), emberwarden.DamageBonus));
    }

    [Fact]
    public void WeaponAttack_RollsD20PlusFinesse_AndDealsDicePlusMight()
    {
        var battle = Started(["Fc"], new FixedDiceRoller(20, 1, 10, 4),
            ('F', TestContent.Vanguard, P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('F', TestContent.Longsword.Abilities[0], 'c');

        var roll = Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.Equal((10, 13), (roll.NaturalRoll, roll.Total)); // Finesse 3
        Assert.Contains(result.Events, e => e is DamageDealt { Amount: 7 }); // 1d8 = 4 + Might 3
    }

    [Theory]
    [InlineData(true, 15)]  // vs the Vanguard: base 15
    [InlineData(false, 11)] // vs the Emberwarden: base 11
    public void MeleeAttack_TargetsTheCurrentDefense(bool vanguard, int expectedDefense)
    {
        var hero = vanguard ? TestContent.Vanguard : TestContent.Emberwarden;
        var battle = Started(["gh"], new FixedDiceRoller(20, 1, 15, 3),
            ('g', TestContent.AshKinMarauder, E), ('h', hero, P));

        var result = battle.Use('g', TestContent.Scimitar.Abilities[0], 'h');

        var roll = Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.Equal(expectedDefense, roll.TargetDefense);
        Assert.Equal(Delivery.Melee, roll.Delivery);
    }

    [Fact]
    public void RangedAttack_TargetsTheCurrentDefense_FinesseAddsNothing()
    {
        var battle = Started(["A....c"], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.Emberwarden, P), ('c', TestContent.Dummy(defense: 12, finesse: 4), E));

        var result = battle.Use('A', TestContent.Emberwarden.Weapons[0].Abilities[0], 'c');

        var roll = Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.Equal(12, roll.TargetDefense);
        Assert.Equal(Delivery.Ranged, roll.Delivery);
    }

    [Fact]
    public void Preview_UsesFinesseMightAndTheTargetsEffectiveDefense()
    {
        var battle = Started(["F.....c"], new FixedDiceRoller(20, 1),
            ('F', TestContent.Vanguard with { Equipment = TestContent.InHand("javelin") }, P), ('c', TestContent.Dummy(defense: 12, finesse: 4), E));

        var preview = battle.Engine.PreviewAbility(Id('F'), new AbilityId("hurl"), battle.UnitOf('c').Position);

        Assert.Equal(0.6, preview.HitChance, 3); // naturals 9–20: 9 + Finesse 3 reaches Defense 12
        Assert.Equal(0.2, preview.GrazeChance, 3); // naturals 5–8
        Assert.Equal((4, 9), (preview.MinDamage, preview.MaxDamage)); // 1d6 + Might 3
    }

    [Fact]
    public void Spell_RollsD20PlusItsAttackAttribute_AndDealsDicePlusMight()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 10, 3),
            ('A', TestContent.Arcwright(attributes: new Attributes(1, 2, 3, 0)), P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.ThermalBolt, 'c'); // Thermal Bolt: Intellect (Rulebook §12.1)

        Assert.Equal(13, Assert.Single(result.Events.OfType<AttackRolled>()).Total); // 10 + Intellect 3, not Finesse 2
        Assert.Contains(result.Events, e => e is DamageDealt { Amount: 4 }); // 1d6 = 3 + Might 1
    }

    [Fact]
    public void Initiative_IsD20PlusFinesse()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(10, 12),
            ('A', TestContent.Dummy(finesse: 4), P), ('c', TestContent.Dummy(), E));

        Assert.Equal([Id('A'), Id('c')], battle.State.TurnOrder); // 14 vs 12
    }

    [Fact]
    public void Frostbite_LeavesTheHoldersFireSpellsAlone()
    {
        // A grasps enemy mage B twice (limit −3): Frostbite. B steps back; its Thermal Bolt deals Fire, so it still hits.
        // (the second 1: A's unarmed opportunity attack as B steps back misses)
        var battle = Started(["AB.."], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 1, 15, 4), Tight,
            ('A', TestContent.LabArcwright(), P), ('B', TestContent.LabArcwright(), E));
        battle.Use('A', TestContent.IceGrasp, 'B');
        battle.EndTurn('A');
        battle.EndTurn('B');
        battle.Use('A', TestContent.IceGrasp, 'B');
        battle.EndTurn('A');
        Assert.True(battle.UnitOf('B').HasCondition("frostbite"));
        battle.Move('B', new GridPos(2, 0));

        var bolt = battle.Use('B', TestContent.ThermalBolt, 'A');

        Assert.Equal(RollOutcome.Hit, bolt.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.Contains(bolt.Events, e => e is DamageDealt { Amount: 6 }); // 1d6 = 4 + Might 2
    }

    [Fact]
    public void Overheated_DowngradesTheHoldersFireSpells()
    {
        // A heats enemy mage B twice (limit +3): Overheated. B's Thermal Bolt (Fire) is one tier lower: a Hit grazes.
        var battle = Started(["A..B."], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 15, 4), Tight,
            ('A', TestContent.LabArcwright(), P), ('B', TestContent.LabArcwright(), E));
        battle.Use('A', TestContent.ThermalBolt, 'B');
        battle.EndTurn('A');
        battle.EndTurn('B');
        battle.Use('A', TestContent.ThermalBolt, 'B');
        battle.EndTurn('A');
        Assert.True(battle.UnitOf('B').HasCondition("overheated"));

        var bolt = battle.Use('B', TestContent.ThermalBolt, 'A'); // 15 + Intellect 0 vs 12: a Hit, downgraded

        Assert.Equal(RollOutcome.Graze, bolt.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.Contains(bolt.Events, e => e is DamageDealt { Amount: 3 }); // 1d6 = 4 + Might 2 = 6 → 3
    }

    [Fact]
    public void Intellect_DoesNotLengthenConditions()
    {
        var rules = Tight with { Magic = Tight.Magic with { ThermalMax = 1 } };
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3, 1), rules,
            ('A', TestContent.Arcwright(attributes: new Attributes(2, 0, 3, 0)), P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Contains(result.Events, e => e is ConditionApplied { ConditionId: "overheated", Turns: 2 }); // Rulebook §3.1
    }

    [Fact]
    public void Setup_RejectsAttributesAboveMax()
    {
        Assert.Throws<ArgumentException>(() => TestBattle.Create(["Ac"], new FixedDiceRoller(),
            ('A', TestContent.Dummy() with { Attributes = new Attributes(5, 0, 0, 0) }, P), ('c', TestContent.Dummy(), E)));
    }

    [Fact]
    public void Setup_RejectsAbilitySourceThatDoesNotMatchWhereItIsListed()
    {
        var wrong = TestContent.Weapon("odd", TestContent.Strike with { Source = AbilitySource.Innate });

        Assert.Throws<ArgumentException>(() => TestBattle.Create(["Ac"], new FixedDiceRoller(),
            ('A', TestContent.Armed(weapons: wrong), P), ('c', TestContent.Dummy(), E)));
    }
}
