using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>The four attributes and melee / ranged delivery (spec §3.2).</summary>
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
            ('A', TestContent.Archer with { MaxMana = 8 }, P), ('c', TestContent.Dummy(), E));

        var archer = battle.UnitOf('A'); // MIG 2 FIN 4 INT 1 RES 1, base 13 HP / AC 11 / 8 mana

        Assert.Equal(16, archer.MaxHp);
        Assert.Equal(16, archer.Hp);
        Assert.Equal(10, archer.Mana.Max);
        Assert.Equal(10, archer.Kinetic.Max);
        Assert.Equal((-7, 7), (archer.Thermal.Min, archer.Thermal.Max));
        Assert.Equal(11, archer.ArmorClass);
        Assert.Equal(12, archer.ArmorClassAgainst(Delivery.Melee));
        Assert.Equal(13, archer.ArmorClassAgainst(Delivery.Ranged));
        Assert.Equal((4, 2), (archer.AttackBonus, archer.DamageBonus));
    }

    [Fact]
    public void WeaponAttack_RollsD20PlusFinesse_AndDealsDicePlusMight()
    {
        var battle = Started(["Fc"], new FixedDiceRoller(20, 1, 10, 4),
            ('F', TestContent.Fighter, P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('F', TestContent.Longsword.Abilities[0], 'c');

        var roll = Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.Equal((10, 13), (roll.NaturalRoll, roll.Total)); // Finesse 3
        Assert.Contains(result.Events, e => e is DamageDealt { Amount: 7 }); // 1d8 = 4 + Might 3
    }

    [Theory]
    [InlineData(true, 16)]  // vs the Fighter: base 15 + Might 3 / 2
    [InlineData(false, 12)] // vs the Archer: base 11 + Might 2 / 2
    public void MeleeAttack_TargetsAcPlusMightHalf(bool fighter, int expectedAc)
    {
        var hero = fighter ? TestContent.Fighter : TestContent.Archer;
        var battle = Started(["gh"], new FixedDiceRoller(20, 1, 15, 3),
            ('g', TestContent.Goblin, E), ('h', hero, P));

        var result = battle.Use('g', TestContent.Scimitar.Abilities[0], 'h');

        var roll = Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.Equal(expectedAc, roll.TargetAc);
        Assert.Equal(Delivery.Melee, roll.Delivery);
    }

    [Fact]
    public void RangedAttack_TargetsAcPlusFinesseHalf()
    {
        var battle = Started(["A....c"], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.Archer, P), ('c', TestContent.Dummy(ac: 12, finesse: 4), E));

        var result = battle.Use('A', TestContent.Archer.Weapons[0].Abilities[0], 'c');

        var roll = Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.Equal(14, roll.TargetAc); // 12 + Finesse 4 / 2
        Assert.Equal(Delivery.Ranged, roll.Delivery);
    }

    [Fact]
    public void Preview_UsesFinesseMightAndTheTargetsEffectiveAc()
    {
        var battle = Started(["F.....c"], new FixedDiceRoller(20, 1),
            ('F', TestContent.Fighter with { Equipment = TestContent.InHand("lance") }, P), ('c', TestContent.Dummy(ac: 12, finesse: 4), E));

        var preview = battle.Engine.PreviewAbility(Id('F'), new AbilityId("throw"), battle.UnitOf('c').Position);

        Assert.Equal(0.5, preview.HitChance, 3); // (21 − (14 − 3)) / 20
        Assert.Equal((4, 9), (preview.MinDamage, preview.MaxDamage)); // 1d6 + Might 3
    }

    [Fact]
    public void Spell_RollsD20PlusFinesse_AndDealsDicePlusMight()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 10, 3),
            ('A', TestContent.Mage(attributes: new Attributes(1, 3, 0, 0)), P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.FireBolt, 'c');

        Assert.Equal(13, Assert.Single(result.Events.OfType<AttackRolled>()).Total); // 10 + Finesse 3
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
    public void Frostbite_HalvesRangedSpellDamage()
    {
        // A grasps enemy mage B twice (limit −3): Frostbite. Then B steps back and its Fire Bolt (ranged) deals half.
        var battle = Started(["AB.."], new FixedDiceRoller(20, 1, 15, 3, 3, 15, 3, 3, 1, 15, 4), Tight,
            ('A', TestContent.LabMage(), P), ('B', TestContent.LabMage(), E));
        battle.Use('A', TestContent.IceGrasp, 'B');
        battle.EndTurn('A');
        battle.EndTurn('B');
        battle.Use('A', TestContent.IceGrasp, 'B');
        battle.EndTurn('A');
        Assert.True(battle.UnitOf('B').HasCondition("frostbite"));
        battle.Move('B', new GridPos(2, 0));

        var bolt = battle.Use('B', TestContent.FireBolt, 'A');

        Assert.Contains(bolt.Events, e => e is DamageDealt { Amount: 3 }); // 1d6 = 4 + Might 2 = 6 → 3
    }

    [Fact]
    public void Overheated_HalvesMeleeSpellDamage_PushCollision()
    {
        // A heats enemy mage B twice (limit +3): Overheated. Then B pushes A into the wall: the collision is halved.
        var battle = Started(["#A.B."], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 15, 3, 4), Tight,
            ('A', TestContent.LabMage(), P), ('B', TestContent.LabMage(), E));
        battle.Use('A', TestContent.FireBolt, 'B');
        battle.EndTurn('A');
        battle.EndTurn('B');
        battle.Use('A', TestContent.FireBolt, 'B');
        battle.EndTurn('A');
        Assert.True(battle.UnitOf('B').HasCondition("overheated"));
        var hpBefore = battle.UnitOf('A').Hp;
        battle.Move('B', new GridPos(2, 0));

        battle.Use('B', TestContent.Push, 'A');

        Assert.Equal(hpBefore - 5, battle.UnitOf('A').Hp); // 2d6 = 7 + Might 2 = 9 → 5
    }

    [Fact]
    public void Intellect_ExtendsConditionsTheUnitCauses()
    {
        var rules = Tight with { Magic = Tight.Magic with { ThermalMax = 1 } };
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3, 1), rules,
            ('A', TestContent.Mage(attributes: new Attributes(2, 0, 3, 0)), P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.FireBolt, 'c');

        Assert.Contains(result.Events, e => e is ConditionApplied { Turns: 3 }); // 2 + Intellect 3 / 2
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
