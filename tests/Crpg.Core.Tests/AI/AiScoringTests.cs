using Crpg.Core.Abilities;
using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>
/// The shared expected-value scorer (PROJECT_SPEC §4.8): Hit and Graze chances, friendly fire in areas, terrain
/// hazards, melee units that cast, healing allies.
/// </summary>
public sealed class AiScoringTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>Lab area spell: ranged 2–8 at a cell, radius 1, free, 2 tokens, INT, 2d6 + Might.</summary>
    private static readonly AbilityDefinition Blast = TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
            "blast", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.Cell, "2d6",
            new ManaCost(0), new DamageEffect(DiceExpression.Parse("2d6"))))));

    /// <summary>Lab heal: 0–3, an ally, 1 mana, 2d4 + Might.</summary>
    private static readonly AbilityDefinition Mend = TestContent.Spell(
        "mend", SpellSchool.Electric, Delivery.Melee, 0, 3, TargetRule.Ally, "1d1",
        new ManaCost(1), new HealingEffect(DiceExpression.Parse("2d4")));

    /// <summary>Lab self-harm: free, no token, 12 damage to its caster (no roll: Rulebook §2.4).</summary>
    private static readonly AbilityDefinition Hurt = TestContent.Spell(
        "hurt", SpellSchool.Electric, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
        new ManaCost(0), new DamageEffect(DiceExpression.Parse("1d1+11"))) with { Tokens = 0 };

    [Fact]
    public void WeaponAttack_PrefersTheTargetItIsLikelyToHit_OverTheWeakest()
    {
        // c has less HP but Defense 25 (only a natural 20 hits); d is likely to be hit (Rulebook §2.2).
        var battle = Started(["cAd"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Armed(10, 12, TestContent.Longsword), E),
            ('c', TestContent.Dummy(hp: 5, defense: 25), P), ('d', TestContent.Dummy(hp: 8, defense: 10), P));

        var command = Assert.IsType<UseAbilityCommand>(new MeleeBrain().ChooseNext(new AiContext(battle.Engine)));

        Assert.Equal(battle.UnitOf('d').Position, command.Target);
    }

    [Fact]
    public void AreaSpell_CatchesAnAlly_WhenTheEnemiesOutweighIt()
    {
        // Every cell catching c, d and e also catches the ally b; without b, at most one enemy (Rulebook §2.4: b is
        // rolled against too). 3 enemies − 1.5 × the ally beats 1 enemy.
        var battle = Started(
            ["A.........", "..........", ".....c....", "....dbe...", ".........."],
            new FixedDiceRoller(20, 1, 1, 1, 1),
            ('A', TestContent.Electrician(Blast), E), ('b', TestContent.Dummy(hp: 30), E),
            ('c', TestContent.Dummy(hp: 30), P), ('d', TestContent.Dummy(hp: 30), P), ('e', TestContent.Dummy(hp: 30), P));

        var command = Assert.IsType<UseAbilityCommand>(new CasterBrain().ChooseNext(new AiContext(battle.Engine)));

        var caught = battle.Engine.GetAreaCells(Id('A'), Blast.Id, command.Target);
        Assert.Contains(battle.UnitOf('b').Position, caught);
        Assert.All("cde", m => Assert.Contains(battle.UnitOf(m).Position, caught));
    }

    [Fact]
    public void AreaSpell_LeavesTheAllyOut_WhenOneEnemyDoesNotOutweighIt()
    {
        var battle = Started(
            ["A.........", "..........", "....bc....", ".........."],
            new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Electrician(Blast), E), ('b', TestContent.Dummy(hp: 30), E), ('c', TestContent.Dummy(hp: 30), P));

        var command = Assert.IsType<UseAbilityCommand>(new CasterBrain().ChooseNext(new AiContext(battle.Engine)));

        var caught = battle.Engine.GetAreaCells(Id('A'), Blast.Id, command.Target);
        Assert.Contains(battle.UnitOf('c').Position, caught);
        Assert.DoesNotContain(battle.UnitOf('b').Position, caught);
    }

    [Fact]
    public void Heat_IsAimedAtTheEnemyOnOil_OverAWeakerOne()
    {
        // Thermal Bolt on d sets its slick on fire (Rulebook §4.9); c is weaker but on plain ground.
        var parsed = TestMap.Parse(["A....c", "......", ".....d"]);
        var d = parsed.At('d');
        var engine = new BattleEngine(
            new BattleSetup(
                parsed.Map,
                [
                    new UnitPlacement(Id('A'), TestContent.Arcwright(), E, parsed.At('A')),
                    new UnitPlacement(Id('c'), TestContent.Dummy(hp: 10), P, parsed.At('c')),
                    new UnitPlacement(Id('d'), TestContent.Dummy(hp: 30), P, d),
                ],
                Ground: [(d, GroundState.Oil), (d.Offset(-1, 0), GroundState.Oil)]),
            new FixedDiceRoller(20, 1, 1),
            AlwaysReact);
        engine.Start();

        var command = Assert.IsType<UseAbilityCommand>(new CasterBrain().ChooseNext(new AiContext(engine)));

        Assert.Equal((TestContent.LabBolt.Id, d), (command.Ability, command.Target));
    }

    [Fact]
    public void Walk_ToAnEnemy_AvoidsBurningCells()
    {
        // The straight line to c crosses fire; another cell beside c is as close without it (Rulebook §4.9: 1d4 Fire and a heating effect).
        var battle = Started(["......", "A.**.c", "......"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Armed(10, 12, TestContent.Longsword), E), ('c', TestContent.Dummy(hp: 30), P));

        var events = AiDriver.PlayTurn(battle.Engine, _ => new MeleeBrain(), () => { });

        Assert.DoesNotContain(events, e => e is DamageDealt { Target.Value: "A" });
        Assert.Empty(battle.UnitOf('A').Conditions);
        Assert.Equal(1, Octagonal.Distance(battle.UnitOf('A').Position, battle.UnitOf('c').Position));
    }

    [Fact]
    public void MeleeUnit_CastsASpell_WhenItBeatsWalkingUpToSwing()
    {
        // c overheats itself on its turn (two heating effects, the overload's 1d4 = 1); then Detonate (3d6) is worth more
        // than a Stride and a Longsword swing. The swordsman's Detonate costs no Heat here (Heat costs have their own tests).
        var selfScald = TestContent.Spell(
            "self_scald", SpellSchool.Thermal, Delivery.Melee, 0, 0, TargetRule.Self, "1d1",
            new ManaCost(0), new HeatingEffect()) with { Tokens = 0, Attack = AttackAttribute.None };
        var swordsman = TestContent.Armed(10, 12, TestContent.Longsword) with
        {
            MaxMana = 4,
            Spells = [TestContent.FreeHeat(TestContent.Detonate)],
        };
        var hothead = TestContent.Dummy(hp: 30) with { Spells = [selfScald] };
        var battle = Started(["c.A"], new FixedDiceRoller(20, 1, 1), ('c', hothead, P), ('A', swordsman, E));
        battle.Use('c', selfScald, 'c');
        battle.Use('c', selfScald, 'c');
        battle.EndTurn('c');

        var command = Assert.IsType<UseAbilityCommand>(new MeleeBrain().ChooseNext(new AiContext(battle.Engine)));

        Assert.True(battle.UnitOf('c').HasCondition("overheated"));
        Assert.Equal((TestContent.Detonate.Id, battle.UnitOf('c').Position), (command.Ability, command.Target));
    }

    [Fact]
    public void Healer_HealsAHurtAlly()
    {
        var battle = Started(["bA.......c"], new FixedDiceRoller(20, 10, 1, 1),
            ('b', TestContent.Dummy(hp: 20) with { Spells = [Hurt] }, E),
            ('A', TestContent.Arcwright() with { Spells = [Mend] }, E),
            ('c', TestContent.Dummy(hp: 30), P));
        battle.Use('b', Hurt, 'b');
        battle.EndTurn('b');

        var command = Assert.IsType<UseAbilityCommand>(new CasterBrain().ChooseNext(new AiContext(battle.Engine)));

        Assert.Equal(8, battle.UnitOf('b').Hp);
        Assert.Equal((Mend.Id, battle.UnitOf('b').Position), (command.Ability, command.Target));
    }
}
