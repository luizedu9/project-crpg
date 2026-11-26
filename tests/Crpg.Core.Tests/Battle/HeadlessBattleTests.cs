using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>Whole battles played headless with a seed (PROJECT_SPEC §11.2).</summary>
public sealed class HeadlessBattleTests
{
    private const int MaxRounds = 100;

    private static readonly string[] Arena =
    [
        "..............",
        ".F....#.......",
        "......#....g..",
        ".A.........G..",
        "..........#...",
        "......#.......",
    ];

    public static TheoryData<int> Seeds => new(Enumerable.Range(1, 25));

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Battle_FirstEncounter_EndsWithWinner_AndKeepsInvariants(int seed)
    {
        var (battle, events) = Play(seed);

        Assert.Equal(BattlePhase.Ended, battle.State.Phase);
        var winner = Assert.IsType<BattleEnded>(events[^1]).Winner;
        Assert.Equal(winner, battle.State.Winner);
        Assert.All(battle.State.Units.Where(u => u.Faction != winner), u => Assert.False(u.IsAlive));
        Assert.Contains(battle.State.Units, u => u.Faction == winner && u.IsAlive);
        Assert.InRange(battle.State.Round, 1, MaxRounds);
    }

    [Fact]
    public void Battle_SameSeed_ReplaysIdentically()
    {
        var first = Play(seed: 7).Events.Select(EventText.Describe).ToList();
        var second = Play(seed: 7).Events.Select(EventText.Describe).ToList();

        Assert.Equal(first, second);
    }

    private static (TestBattle Battle, List<IBattleEvent> Events) Play(int seed)
    {
        var battle = TestBattle.Create(Arena, new SeededDiceRoller(seed),
            ('F', TestContent.Vanguard, Faction.Player),
            ('A', TestContent.Emberwarden, Faction.Player),
            ('G', TestContent.AshKinMarauder, Faction.Enemy),
            ('g', TestContent.AshKinSkirmisher, Faction.Enemy));
        var events = battle.Engine.Start().ToList();

        while (battle.State.Phase == BattlePhase.InProgress)
        {
            Assert.True(battle.State.Round <= MaxRounds, $"Seed {seed}: no winner after {MaxRounds} rounds.");
            events.AddRange(AiDriver.PlayTurn(battle.Engine, BrainSelector.For, () => CheckInvariants(battle.State)));
        }

        return (battle, events);
    }

    private static void CheckInvariants(IReadOnlyBattleState state)
    {
        var living = state.Units.Where(u => u.IsAlive).ToList();
        Assert.Equal(living.Count, living.Select(u => u.Position).Distinct().Count());
        Assert.All(living, u => Assert.True(state.Map.IsWalkable(u.Position)));
        Assert.All(state.Units, u =>
        {
            Assert.InRange(u.Hp, 0, u.MaxHp);
            Assert.True(u.Resources.MovePoints >= 0 && u.Resources.Tokens >= 0);
        });
    }
}
