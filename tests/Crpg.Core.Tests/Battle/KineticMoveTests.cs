using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The Kinetic spells that move units (Rulebook §10) — Swing, Launch, Juggernaut, Shockwave — and Lubrication (§4.4). 'K'
/// is the test kineticist (Might 2, Finesse 0, 10 mana, Longsword) casting lab versions that cost no kinetic; the others are
/// 10 HP dummies (Defense 12). A d20 of 15 hits, 11 grazes.
/// </summary>
public sealed class KineticMoveTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static UnitDefinition Caster(AbilityDefinition spell) => TestContent.Kineticist(TestContent.FreeKinetic(spell));

    private static CommandResult Cast(TestBattle battle, AbilityDefinition spell, char target, GridPos destination) =>
        battle.Engine.Execute(new UseAbilityCommand(Id('K'), spell.Id, battle.UnitOf(target).Position, destination));

    private static UnitPushed PushOf(CommandResult result, char unit) =>
        result.Events.OfType<UnitPushed>().First(p => p.Unit == Id(unit));

    // ---- Swing

    [Fact]
    public void Swing_MovesTheTarget_AroundYou_ToTheFreeCellYouPick()
    {
        var battle = Started(["...", ".Kc", "..."], new FixedDiceRoller(20, 1, 15),
            ('K', Caster(TestContent.Swing), P), ('c', TestContent.Dummy(), E));

        var result = Cast(battle, TestContent.Swing, 'c', new GridPos(0, 1));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(0, 1), battle.UnitOf('c').Position);
        Assert.Equal(
            [new GridPos(2, 1), new GridPos(2, 2), new GridPos(1, 2), new GridPos(0, 2), new GridPos(0, 1)],
            PushOf(result, 'c').Path); // the short way round, clockwise on a tie
        Assert.Equal(9, battle.UnitOf('K').Mana.Value);
    }

    [Fact]
    public void Swing_OnAGraze_LandsOnACellAlsoBesideWhereItStood()
    {
        var battle = Started(["...", ".Kc", "..."], new FixedDiceRoller(20, 1, 11),
            ('K', Caster(TestContent.Swing), P), ('c', TestContent.Dummy(), E));

        Cast(battle, TestContent.Swing, 'c', new GridPos(0, 1));

        Assert.Equal(new GridPos(1, 0), battle.UnitOf('c').Position); // nearest to the pick, above you first
    }

    [Fact]
    public void Swing_AnAlly_NeedsNoRoll()
    {
        var battle = Started(["....e", ".KA..", "....."], new FixedDiceRoller(20, 1, 1),
            ('K', Caster(TestContent.Swing), P), ('A', TestContent.Dummy(), P), ('e', TestContent.Dummy(), E));

        var result = Cast(battle, TestContent.Swing, 'A', new GridPos(1, 2));

        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.Equal(new GridPos(1, 2), battle.UnitOf('A').Position);
    }

    [Fact]
    public void Swing_RefusesACellNotBesideYou_OrTaken()
    {
        var battle = Started(["....", ".Kcd", "...."], new FixedDiceRoller(20, 1, 1),
            ('K', Caster(TestContent.Swing), P), ('c', TestContent.Dummy(), E), ('d', TestContent.Dummy(), E));

        var far = battle.Engine.Validate(new UseAbilityCommand(Id('K'), TestContent.Swing.Id, new GridPos(2, 1), new GridPos(3, 0)));
        var none = battle.Engine.Validate(new UseAbilityCommand(Id('K'), TestContent.Swing.Id, new GridPos(2, 1)));

        Assert.Equal(ValidationReason.InvalidDestination, far.Reason);
        Assert.Equal(ValidationReason.SecondTargetMissing, none.Reason);
        Assert.Equal(7, battle.Engine.GetSecondTargetingArea(Id('K'), TestContent.Swing.Id, new GridPos(2, 1)).ValidTargets.Count);
    }

    [Fact]
    public void Swing_OntoIce_SlidesTwoMoreCellsAwayFromYou()
    {
        var battle = Started([".....", "..=Kc", "....."], new FixedDiceRoller(20, 1, 15),
            ('K', Caster(TestContent.Swing), P), ('c', TestContent.Dummy(), E));

        var result = Cast(battle, TestContent.Swing, 'c', new GridPos(2, 1));

        Assert.Equal(new GridPos(0, 1), battle.UnitOf('c').Position);
        Assert.Equal(2, result.Events.OfType<UnitPushed>().Count());
        Assert.DoesNotContain(result.Events, e => e is DamageDealt);
    }

    [Fact]
    public void Swing_OntoOil_AgainstAWall_Collides_1d6PlusMight()
    {
        var battle = Started(["....", "#&Kc", "...."], new FixedDiceRoller(20, 1, 15, 3),
            ('K', Caster(TestContent.Swing), P), ('c', TestContent.Dummy(), E));

        var result = Cast(battle, TestContent.Swing, 'c', new GridPos(1, 1));

        Assert.Equal(new GridPos(1, 1), battle.UnitOf('c').Position);
        Assert.True(result.Events.OfType<UnitPushed>().Last().StoppedEarly);
        Assert.Equal(10 - 5, battle.UnitOf('c').Hp); // 3 + Might 2, full against a wall
    }

    // ---- Launch

    [Fact]
    public void Launch_ThrowsTheAlly_ToTheFarthestFreeCell_AndBesideAnEnemy_ItsNextMeleeAttackDealsPlus1d6()
    {
        // initiative K 20, A 10, e 1; A's Strike: hit, 1d6 3 + Launched 1d6 4
        var battle = Started(["KA.....e"], new FixedDiceRoller(20, 10, 1, 15, 3, 4),
            ('K', Caster(TestContent.Launch), P), ('A', TestContent.Dummy(), P), ('e', TestContent.Dummy(hp: 20), E));

        var launch = Cast(battle, TestContent.Launch, 'A', new GridPos(6, 0)); // the landing to the east

        Assert.True(launch.IsAccepted, launch.Reason.ToString());
        Assert.Empty(launch.Events.OfType<AttackRolled>());
        Assert.Equal(new GridPos(6, 0), battle.UnitOf('A').Position); // 5 cells, before e
        Assert.Contains(launch.Events, e => e is ConditionApplied { ConditionId: "launched" });
        battle.EndTurn('K');

        var strike = battle.Use('A', TestContent.Strike, 'e');

        Assert.Contains(new ConditionRemoved(Id('A'), "launched", "Launched"), strike.Events);
        Assert.Equal(20 - (3 + 2 + 4), battle.UnitOf('e').Hp);
    }

    [Fact]
    public void Launch_StopsBeforeAUnit_IgnoresTheOilOnTheWay_AndAwayFromEnemiesGivesNothing()
    {
        var battle = Started(["KA&&.B", "......", ".....e"], new FixedDiceRoller(20, 10, 1, 1),
            ('K', Caster(TestContent.Launch), P), ('A', TestContent.Dummy(), P), ('B', TestContent.Dummy(), P),
            ('e', TestContent.Dummy(), E));

        var tooShort = battle.Engine.Validate(
            new UseAbilityCommand(Id('K'), TestContent.Launch.Id, new GridPos(1, 0), new GridPos(3, 0)));

        var launch = Cast(battle, TestContent.Launch, 'A', new GridPos(4, 0));

        Assert.Equal(ValidationReason.InvalidDestination, tooShort.Reason); // only the landing can be picked
        Assert.True(launch.IsAccepted, launch.Reason.ToString());
        Assert.Equal(new GridPos(4, 0), battle.UnitOf('A').Position);
        Assert.DoesNotContain(launch.Events, e => e is ConditionApplied);
    }

    // ---- Juggernaut

    [Fact]
    public void Juggernaut_ChargesThroughEnemies_HittingEach_AndShovingThemAside()
    {
        // K charges east from (0,1) to (5,1) through c (2,1) and d (3,1); a wall under c sends it to its left (north)
        var battle = Started(["......", "K.cd..", "..#..."], new FixedDiceRoller(20, 5, 1, 15, 15, 3, 3),
            ('K', Caster(TestContent.Juggernaut), P), ('c', TestContent.Dummy(), E), ('d', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('K', TestContent.Juggernaut, new GridPos(5, 1));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(5, 1), battle.UnitOf('K').Position);
        Assert.Equal(6, PushOf(result, 'K').Path.Count);
        Assert.Equal(new GridPos(2, 0), battle.UnitOf('c').Position); // right (south) is a wall: left
        Assert.Equal(new GridPos(3, 2), battle.UnitOf('d').Position); // right of the charge
        Assert.Equal((10 - 8, 30 - 8), (battle.UnitOf('c').Hp, battle.UnitOf('d').Hp)); // one 2d6 roll + Might for each
        Assert.Equal(0, battle.UnitOf('K').Kinetic.Value); // the charge gives no kinetic
    }

    [Theory]
    [InlineData(3, 0)] // through an ally
    [InlineData(2, 0)] // onto a unit
    [InlineData(2, 1)] // not a straight line
    public void Juggernaut_RefusesAChargeThroughAnAlly_OntoAUnit_OrOffTheLine(int x, int y)
    {
        var battle = Started(["KcA.", "...."], new FixedDiceRoller(20, 5, 1),
            ('K', Caster(TestContent.Juggernaut), P), ('c', TestContent.Dummy(), E), ('A', TestContent.Dummy(), P));

        var result = battle.Use('K', TestContent.Juggernaut, new GridPos(x, y));

        Assert.Equal(ValidationReason.InvalidDestination, result.Reason);
    }

    // ---- Shockwave

    [Fact]
    public void Shockwave_ShovesEveryOtherUnitWithin1_AlliesToo_TwoCellsAway()
    {
        var battle = Started(["........", "...AKc..", "........"], new FixedDiceRoller(20, 10, 1, 15, 15),
            ('K', Caster(TestContent.Shockwave), P), ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        var result = battle.Use('K', TestContent.Shockwave, 'K');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(2, result.Events.OfType<AttackRolled>().Count()); // the ally is rolled against too
        Assert.Equal(new GridPos(1, 1), battle.UnitOf('A').Position);
        Assert.Equal(new GridPos(7, 1), battle.UnitOf('c').Position);
        Assert.Equal(new GridPos(4, 1), battle.UnitOf('K').Position);
    }

    // ---- Lubrication

    [Fact]
    public void Lubrication_OnIce_AddsTwoCellsOnce_AndTheSlideCanStillCollide()
    {
        // Push 4: c enters ice at once, slides 6 cells in all, but the wall stops it after 4: collision 2d6 + Might
        var battle = Started(["Kc====#"], new FixedDiceRoller(20, 1, 15, 2, 3),
            ('K', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 20), E));

        var result = battle.Use('K', TestContent.Push, 'c');

        var pushed = PushOf(result, 'c');
        Assert.Equal((4, true), (pushed.CellsMoved, pushed.StoppedEarly));
        Assert.Equal(20 - 7, battle.UnitOf('c').Hp);
    }

    // ---- Hero level (a test bed for tiered spells)

    [Fact]
    public void AHeroLevel_StartsEveryHeroThere_WithItsHpManaAndSpells()
    {
        var tierFive = TestContent.Haste with { Spell = TestContent.Haste.Spell! with { Tier = 5 } };
        var parsed = TestMap.Parse(["H.e"]);
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, [
                new UnitPlacement(Id('H'), TestContent.Kineticist(tierFive), P, parsed.At('H')),
                new UnitPlacement(Id('e'), TestContent.Dummy(), E, parsed.At('e'))]) { HeroLevel = 6 },
            new FixedDiceRoller(20, 1));

        var hero = engine.State.GetUnit(Id('H'));
        var enemy = engine.State.GetUnit(Id('e'));

        Assert.Equal((6, 14000), (hero.Level, hero.Xp));
        Assert.Equal((20 + 15, 20 + 15), (hero.MaxHp, hero.Hp));
        Assert.Equal((10 + 5, 10 + 5), (hero.Mana.Max, hero.Mana.Value));
        Assert.Equal([tierFive], hero.KnownSpells);
        Assert.Equal((1, 10), (enemy.Level, enemy.Hp));
    }
}
