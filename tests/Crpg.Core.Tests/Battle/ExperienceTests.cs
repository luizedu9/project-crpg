using Crpg.Core.Abilities;
using Crpg.Core.Battle;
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
            [(Id('A'), 2), (Id('A'), 3), (Id('B'), 2), (Id('B'), 3)],
            events.OfType<LevelReached>().Select(e => (e.Unit, e.Level)));
        Assert.Equal(3, battle.UnitOf('A').Level);
        Assert.Equal(2700, battle.UnitOf('B').XpForNextLevel);
    }

    [Fact]
    public void EachLevelAfterTheFirst_RaisesMaxAndCurrentHpByThree_AndManaByOne()
    {
        var (battle, events) = Defeat(1000); // B: 10 HP, 0 Mana at level 1 → level 3
        var hero = battle.UnitOf('B');

        Assert.Equal((16, 16), (hero.MaxHp, hero.Hp));
        Assert.Equal((2, 2, 2), (hero.MaxMana, hero.Mana.Max, hero.Mana.Value));
        Assert.Equal(
            [new LevelReached(Id('B'), 2, 13, 13, 1), new LevelReached(Id('B'), 3, 16, 16, 2)],
            events.OfType<LevelReached>().Where(e => e.Unit == Id('B')));
    }

    [Fact]
    public void LevelsTeachTiers_I1_II2_III3_IV5_V6_AI7_AII9_AIII11()
    {
        var levels = LevelRules.Default;

        Assert.Equal(
            [1, 2, 3, 3, 4, 5, 6, 6, 7, 7, 8, 8],
            Enumerable.Range(1, 12).Select(levels.HighestTier));
    }

    [Fact]
    public void AHero_KnowsATieredSpell_FromItsTiersLevel_AnEnemyAlways()
    {
        // Rulebook §9.1: Tier II comes at level 2. Surge is Kinetic, so the Kinetic pool comes with it (§9.2).
        var tierTwo = TestContent.Surge with { Spell = TestContent.Surge.Spell! with { Tier = 2 } };
        var hero = TestContent.Dummy(abilities: TestContent.Strike) with { Spells = [tierTwo] };
        var enemy = TestContent.Dummy(hp: 1) with { XpReward = 300, Spells = [tierTwo] };
        var battle = Started(["AgB"], new FixedDiceRoller([20, 10, 5, 19, 1]),
            ('A', hero, P), ('g', enemy, E), ('B', TestContent.Dummy(), P));

        Assert.Empty(battle.UnitOf('A').KnownSpells);
        Assert.DoesNotContain(tierTwo, battle.UnitOf('A').Abilities);
        Assert.False(battle.UnitOf('A').HasPool(Crpg.Core.Magic.PoolKind.Kinetic));
        Assert.Equal([tierTwo], battle.UnitOf('g').KnownSpells);

        Assert.True(battle.Use('A', TestContent.Strike, 'g').IsAccepted); // 300 XP: level 2

        Assert.Equal(2, battle.UnitOf('A').Level);
        Assert.Equal([tierTwo], battle.UnitOf('A').KnownSpells);
        Assert.Contains(tierTwo, battle.UnitOf('A').Abilities);
        Assert.True(battle.UnitOf('A').HasPool(Crpg.Core.Magic.PoolKind.Kinetic));
    }

    [Fact]
    public void ALevelOneHero_HasItsBaseHpAndMana()
    {
        var (battle, _) = Defeat(120);
        var hero = battle.UnitOf('B');

        Assert.Equal((10, 0), (hero.MaxHp, hero.MaxMana));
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

    // ---- a fixed hero level for an encounter (a test bed for tiered spells)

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
