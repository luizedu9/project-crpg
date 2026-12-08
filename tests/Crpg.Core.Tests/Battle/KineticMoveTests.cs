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
/// The Kinetic spells that move units (Rulebook §10) — Knockback, Dash Strike, Juggernaut, Shockwave — and Lubrication (§4.4). 'K'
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

    // ---- Knockback

    [Fact]
    public void Knockback_StrikesWithTheWeapon_ThenShovesTheTargetTwoCellsAway()
    {
        // initiative K 20, c 1; hit 15; Longsword d8 5 + Might 2
        var battle = Started(["Kc..."], new FixedDiceRoller(20, 1, 15, 5),
            ('K', Caster(TestContent.Knockback), P), ('c', TestContent.Dummy(hp: 20), E));

        var result = battle.Use('K', TestContent.Knockback, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('c').Position);
        Assert.Equal(20 - 7, battle.UnitOf('c').Hp);
        Assert.Equal(0, battle.UnitOf('K').Kinetic.Value); // the blow gives no kinetic
    }

    [Fact]
    public void Knockback_AgainstAWall_Collides_AndAGrazeDealsHalfWithoutAShove()
    {
        var wall = Started(["Kc.#"], new FixedDiceRoller(20, 1, 15, 5, 4),
            ('K', Caster(TestContent.Knockback), P), ('c', TestContent.Dummy(hp: 20), E));
        var graze = Started(["Kc..."], new FixedDiceRoller(20, 1, 11, 5),
            ('K', Caster(TestContent.Knockback), P), ('c', TestContent.Dummy(hp: 20), E));

        wall.Use('K', TestContent.Knockback, 'c');
        graze.Use('K', TestContent.Knockback, 'c');

        Assert.Equal(new GridPos(2, 0), wall.UnitOf('c').Position);
        Assert.Equal(20 - 7 - (4 + 2), wall.UnitOf('c').Hp); // the blow, then the collision 1d6 + Might
        Assert.Equal(new GridPos(1, 0), graze.UnitOf('c').Position);
        Assert.Equal(20 - 4, graze.UnitOf('c').Hp); // half of 7, rounded up
    }

    // ---- Dash Strike

    [Theory]
    [InlineData(4, 3, 4)] // dashes 3 cells: +1d6
    [InlineData(2, 1, 0)] // dashes 1 cell: no bonus
    public void DashStrike_DashesToTheCellBeforeTheEnemy_ThenStrikes(int x, int dashed, int bonus)
    {
        var rolls = new[] { 20, 1, 15, 5 }.Concat(bonus > 0 ? [bonus] : Array.Empty<int>()).ToArray();
        var row = "K" + new string('.', x - 1) + "c.";
        var battle = Started([row], new FixedDiceRoller(rolls),
            ('K', Caster(TestContent.DashStrike), P), ('c', TestContent.Dummy(hp: 20), E));

        var result = battle.Use('K', TestContent.DashStrike, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(dashed, 0), battle.UnitOf('K').Position);
        Assert.Equal(dashed + 1, PushOf(result, 'K').Path.Count);
        Assert.Equal(20 - (5 + 2 + bonus), battle.UnitOf('c').Hp);
        Assert.Equal(0, battle.UnitOf('K').Kinetic.Value); // the dash and the blow give no kinetic
    }

    [Fact]
    public void DashStrike_RefusesABlockedOrCrookedLine_AndAnAdjacentEnemy()
    {
        ValidationReason Reason(string[] rows, params (char, UnitDefinition, Faction)[] units)
        {
            var battle = Started(rows, new FixedDiceRoller(20, 1, 1), [('K', Caster(TestContent.DashStrike), P), .. units]);
            return battle.Engine.Validate(
                new UseAbilityCommand(Id('K'), TestContent.DashStrike.Id, battle.UnitOf('c').Position)).Reason;
        }

        var enemy = ('c', TestContent.Dummy(), E);
        Assert.Equal(ValidationReason.InvalidDestination, Reason(["KAc.."], ('A', TestContent.Dummy(), P), enemy));
        Assert.Equal(ValidationReason.InvalidDestination, Reason(["K#c.."], enemy));
        Assert.Equal(ValidationReason.InvalidDestination, Reason(["K....", "...c."], enemy));
        Assert.Equal(ValidationReason.OutOfRange, Reason(["Kc..."], enemy));
    }

    // ---- Juggernaut

    [Fact]
    public void Juggernaut_ChargesThroughEnemies_HittingEach_AndShovingThemAside()
    {
        // K charges east from (0,1) to (5,1) through c (2,1) and d (3,1); a wall under c sends it to its left (north)
        var battle = Started(["......", "K.cd..", "..#..."], new FixedDiceRoller(20, 5, 1, 15, 3, 3),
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
