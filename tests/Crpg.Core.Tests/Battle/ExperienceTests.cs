using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Experience and levels (Rulebook §3.4): enemies' XP rewards, every hero gaining them, the level table.</summary>
public sealed class ExperienceTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly UnitDefinition Hero = TestContent.Dummy(abilities: TestContent.Strike);

    /// <summary>A (initiative 20) strikes the 1 HP enemy g (10) down (19 to hit, d6 1); B (5) is the other hero.</summary>
    private static (TestBattle Battle, IReadOnlyList<IBattleEvent> Events) Defeat(int xpReward)
    {
        var enemy = TestContent.Dummy(hp: 1) with { XpReward = xpReward };
        var battle = Started(["AgB"], new FixedDiceRoller([20, 10, 5, 19, 1]),
            ('A', Hero, P), ('g', enemy, E), ('B', TestContent.Dummy(), P));
        var result = battle.Use('A', TestContent.Strike, 'g');
        Assert.True(result.IsAccepted, result.Reason.ToString());
        return (battle, result.Events);
    }

    [Fact]
    public void TheLevelTable_HasTwelveLevels_AndRisesWithXp()
    {
        var levels = LevelRules.Default;

        Assert.Equal(12, levels.MaxLevel);
        Assert.Equal(1, levels.LevelFor(0));
        Assert.Equal(1, levels.LevelFor(299));
        Assert.Equal(2, levels.LevelFor(300));
        Assert.Equal(3, levels.LevelFor(900));
        Assert.Equal(11, levels.LevelFor(99_999));
        Assert.Equal(12, levels.LevelFor(100_000));
        Assert.Equal(12, levels.LevelFor(1_000_000));
        Assert.Equal(900, levels.XpForNextLevel(2));
        Assert.Null(levels.XpForNextLevel(12));
    }

    [Fact]
    public void HeroesStart_AtLevelOne_WithNoXp()
    {
        var (battle, _) = Defeat(0);
        var hero = battle.UnitOf('B');

        Assert.Equal((0, 1, 300), (hero.Xp, hero.Level, hero.XpForNextLevel));
    }

    [Fact]
    public void DefeatingAnEnemy_GivesEveryHeroItsFullReward_AfterItsDrops()
    {
        var (battle, events) = Defeat(120);

        var defeated = events.ToList().FindIndex(e => e is UnitDefeated);
        var gained = events.ToList().IndexOf(new ExperienceGained(Id('g'), 120));
        Assert.True(defeated >= 0 && gained > defeated);
        Assert.Equal(120, battle.UnitOf('A').Xp);
        Assert.Equal(120, battle.UnitOf('B').Xp);
        Assert.Empty(events.OfType<LevelReached>());
    }

    [Fact]
    public void CrossingThresholds_ReachesEachLevelInTurn_ForEveryHero()
    {
        var (battle, events) = Defeat(1000);

        Assert.Equal(
            [new LevelReached(Id('A'), 2), new LevelReached(Id('A'), 3),
                new LevelReached(Id('B'), 2), new LevelReached(Id('B'), 3)],
            events.OfType<LevelReached>());
        Assert.Equal(3, battle.UnitOf('A').Level);
        Assert.Equal(2700, battle.UnitOf('B').XpForNextLevel);
    }

    [Fact]
    public void AnEnemyWithoutAReward_GivesNoXp()
    {
        var (battle, events) = Defeat(0);

        Assert.Empty(events.OfType<ExperienceGained>());
        Assert.Equal(0, battle.UnitOf('A').Xp);
    }

    [Fact]
    public void AnElite_IsWorthTwiceTheXp()
    {
        var salve = new ConsumableDefinition("salve", "Salve", [new HealEffect(DiceExpression.Parse("2d4"))]);

        var elite = EliteTemplate.Apply(TestContent.Dummy() with { XpReward = 75 }, salve);

        Assert.Equal(150, elite.XpReward);
    }
}
