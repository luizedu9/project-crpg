using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Exploration;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>Per-hero stealth, heroes walking on their own and the party's formations outside combat (Rulebook §18).</summary>
public sealed class PartyControlTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static UnitId Id(char marker) => new(marker.ToString());

    private static BattleEngine Explore(
        string[] rows, IDiceRoller dice, params (char Marker, Faction Faction, Facing Facing)[] units)
    {
        var parsed = TestMap.Parse(rows);
        var placements = units
            .Select(u => new UnitPlacement(Id(u.Marker), TestContent.Dummy(), u.Faction, parsed.At(u.Marker), u.Facing))
            .ToList();
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, placements, Mode: BattleMode.Exploration), dice, TestBattle.AlwaysReact);
        engine.Start();
        return engine;
    }

    /// <summary>
    /// 'g' (looking East, cone 8) at 0; 'A' at 9 and 'B' at 11, out of its sight. B sneaks, then A alone walks one
    /// step west into the cone: initiative A 10, g 5, then <c>rest</c> for later joiners.
    /// </summary>
    private static (BattleEngine Engine, IReadOnlyList<IBattleEvent> Spotted) SpotAWithBSneaking(params int[] rest)
    {
        var engine = Explore(["g........A.B.......", "..................."], new FixedDiceRoller([10, 5, .. rest]),
            ('A', P, Facing.West), ('B', P, Facing.West), ('g', E, Facing.East));
        var sneak = engine.Execute(new SneakCommand(Id('B'), true));
        Assert.Equal([new SneakChanged(Id('B'), true)], sneak.Events);
        var tick = engine.Execute(new WorldTickCommand(Id('A'), Solo: [new SoloWalk(Id('A'), new GridPos(5, 0))]));
        Assert.True(tick.IsAccepted, tick.Reason.ToString());
        return (engine, tick.Events);
    }

    [Fact]
    public void Sneak_TogglesOneHero_AndIsRefusedForAFighterOrInAPlainBattle()
    {
        var (engine, _) = SpotAWithBSneaking();

        Assert.True(engine.State.GetUnit(Id('B')).IsSneaking);
        Assert.False(engine.State.GetUnit(Id('A')).IsSneaking);
        Assert.Equal(ValidationReason.InCombat, engine.Validate(new SneakCommand(Id('A'), true)).Reason);
        Assert.Equal(ValidationReason.NotInParty, engine.Validate(new SneakCommand(Id('g'), true)).Reason);
        Assert.Empty(engine.Execute(new SneakCommand(Id('B'), true)).Events); // already sneaking
    }

    [Fact]
    public void ASneakingHeroInRange_StaysOutOfTheFight_AndAWalkingAloneLeavesTheOthersStanding()
    {
        var (engine, spotted) = SpotAWithBSneaking();

        Assert.Equal(new GridPos(8, 0), engine.State.GetUnit(Id('A')).Position);
        Assert.Equal(new GridPos(11, 0), engine.State.GetUnit(Id('B')).Position); // unlinked: B stood
        Assert.Equal([Id('A'), Id('g')], spotted.OfType<CombatStarted>().Single().Combatants);
        Assert.False(engine.State.IsCombatant(Id('B')));
        Assert.True(engine.State.GetUnit(Id('B')).IsSneaking);
        Assert.False(engine.State.GetUnit(Id('A')).IsSneaking);
        var stay = engine.Execute(new WorldTickCommand(Id('B'), Solo: [new SoloWalk(Id('B'), new GridPos(12, 0))]));
        Assert.DoesNotContain(stay.Events, e => e is CombatJoined); // sneaking within the range: still out
    }

    [Fact]
    public void ASneakingHeroLeavingStealthInRange_JoinsTheFight()
    {
        var (engine, _) = SpotAWithBSneaking(1);

        var result = engine.Execute(new SneakCommand(Id('B'), false));

        Assert.Contains(result.Events, e => e is SneakChanged { Sneaking: false });
        Assert.Equal([Id('B')], result.Events.OfType<CombatJoined>().Single().Units);
    }

    [Fact]
    public void ASneakingHeroSeenByAnEnemy_JoinsAndLeavesStealth()
    {
        var (engine, _) = SpotAWithBSneaking(1);

        IReadOnlyList<IBattleEvent> events = [];
        for (var i = 0; i < 10 && !engine.State.IsCombatant(Id('B')); i++)
        {
            events = engine.Execute(
                new WorldTickCommand(Id('B'), Solo: [new SoloWalk(Id('B'), new GridPos(5, 0))])).Events;
        }

        Assert.Contains(events, e => e is CombatJoined);
        Assert.False(engine.State.GetUnit(Id('B')).IsSneaking);
    }

    [Fact]
    public void ASoloTick_RefusesAPartyDestinationOrAHeroTwice()
    {
        var engine = Explore(["A.B......", "........z"], new FixedDiceRoller(),
            ('A', P, Facing.East), ('B', P, Facing.East), ('z', E, Facing.East));
        var walk = new SoloWalk(Id('A'), new GridPos(1, 0));

        Assert.Equal(ValidationReason.InvalidWalkers,
            engine.Validate(new WorldTickCommand(Id('A'), new GridPos(5, 0), Solo: [walk])).Reason);
        Assert.Equal(ValidationReason.InvalidWalkers,
            engine.Validate(new WorldTickCommand(Id('A'), Solo: [walk, walk])).Reason);
        Assert.Equal(ValidationReason.Occupied,
            engine.Validate(new WorldTickCommand(Id('A'), Solo: [new SoloWalk(Id('A'), new GridPos(2, 0))])).Reason);
    }

    [Fact]
    public void TheBoxFormation_FormsTwoAbreastWhenTheLeaderStops_LeaderFrontLeft()
    {
        var engine = Explore([".........", "DCBA.....", ".........", "........z"], new FixedDiceRoller(),
            ('A', P, Facing.East), ('B', P, Facing.East), ('C', P, Facing.East), ('D', P, Facing.East), ('z', E, Facing.East));

        for (var i = 0; i < 12; i++)
        {
            engine.Execute(new WorldTickCommand(Id('A'), new GridPos(7, 1), PartyFormation.Box));
        }

        Assert.Equal(new GridPos(7, 1), engine.State.GetUnit(Id('A')).Position);
        // walked in line, then stood: front = East: the right hand is South, behind is West
        Assert.Equal(
            new HashSet<GridPos> { new(7, 2), new(6, 1), new(6, 2) },
            new[] { 'B', 'C', 'D' }.Select(m => engine.State.GetUnit(Id(m)).Position).ToHashSet());
    }

    /// <summary>
    /// Standing two abreast facing East (A 4,3; B 4,4; C 3,3; D 3,4), the leader takes one step and stops: the others
    /// re-form around it, facing the step (a diagonal rounded to the cardinal before it).
    /// </summary>
    [Theory]
    [InlineData(4, 2, 5, 2, 4, 3, 5, 3)] // North: right is East
    [InlineData(5, 2, 6, 2, 5, 3, 6, 3)] // North-east → North
    [InlineData(5, 4, 5, 5, 4, 4, 4, 5)] // South-east → East
    [InlineData(3, 2, 3, 1, 4, 2, 4, 1)] // North-west → West: right is North
    public void AOneCellStep_ThenStanding_ReformsTwoAbreast(int ax, int ay, int bx, int by, int cx, int cy, int dx, int dy)
    {
        var parsed = TestMap.Parse([".........", ".........", ".........", ".........", ".........", ".........", "........z"]);
        var cells = new Dictionary<char, GridPos>
        {
            ['A'] = new(4, 3), ['B'] = new(4, 4), ['C'] = new(3, 3), ['D'] = new(3, 4), ['z'] = new(8, 6),
        };
        var placements = "ABCDz".Select(m => new UnitPlacement(
            Id(m), TestContent.Dummy(), m == 'z' ? E : P, cells[m], Facing.East)).ToList();
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, placements, Mode: BattleMode.Exploration), new FixedDiceRoller(), TestBattle.AlwaysReact);
        engine.Start();

        engine.Execute(new WorldTickCommand(Id('A'), new GridPos(ax, ay), PartyFormation.Box));
        for (var i = 0; i < 6; i++)
        {
            engine.Execute(new WorldTickCommand(Id('A'), null, PartyFormation.Box));
        }

        GridPos At(char m) => engine.State.GetUnit(Id(m)).Position;
        Assert.Equal(new GridPos(ax, ay), At('A'));
        Assert.Equal([new GridPos(bx, by), new GridPos(cx, cy), new GridPos(dx, dy)], "BCD".Select(At));
    }

    [Fact]
    public void FromTwoAbreast_StartingToWalk_FallsIntoLine_OneCellATick()
    {
        var engine = Explore([".....................", "DCBA.................", ".....................", "....................z"],
            new FixedDiceRoller(),
            ('A', P, Facing.East), ('B', P, Facing.East), ('C', P, Facing.East), ('D', P, Facing.East), ('z', E, Facing.East));
        for (var i = 0; i < 8; i++)
        {
            engine.Execute(new WorldTickCommand(Id('A'), null, PartyFormation.Box)); // standing: two abreast forms
        }

        GridPos At(char m) => engine.State.GetUnit(Id(m)).Position;
        Assert.Equal(new GridPos(3, 2), At('B'));
        for (var i = 0; i < 12; i++)
        {
            var before = "BCD".ToDictionary(m => m, At);
            engine.Execute(new WorldTickCommand(Id('A'), new GridPos(18, 1), PartyFormation.Box));
            Assert.All("BCD", m => Assert.True(
                Math.Max(Math.Abs(At(m).X - before[m].X), Math.Abs(At(m).Y - before[m].Y)) <= 1));
        }

        Assert.Equal([new GridPos(14, 1), new GridPos(13, 1), new GridPos(12, 1)], "BCD".Select(At)); // a line
    }

    [Fact]
    public void TheBoxFormation_WalksInLinePastScatteredTrees_ThenFormsTwoAbreast()
    {
        var engine = Explore(
            [
                "..............................",
                "DCBA..........................",
                "......#....#.....#...#........",
                "...#......#....#......#....#..",
                ".............................z",
            ],
            new FixedDiceRoller(),
            ('A', P, Facing.East), ('B', P, Facing.East), ('C', P, Facing.East), ('D', P, Facing.East), ('z', E, Facing.East));

        static int Gap(GridPos a, GridPos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        for (var i = 0; i < 30; i++)
        {
            var before = new[] { 'B', 'C', 'D' }.ToDictionary(m => m, m => engine.State.GetUnit(Id(m)).Position);
            var from = engine.State.GetUnit(Id('A')).Position;
            engine.Execute(new WorldTickCommand(Id('A'), new GridPos(27, 1), PartyFormation.Box));
            var leader = engine.State.GetUnit(Id('A')).Position;
            foreach (var m in new[] { 'B', 'C', 'D' })
            {
                var at = engine.State.GetUnit(Id(m)).Position;
                Assert.True(Gap(at, before[m]) <= 1, $"tick {i}: {m} jumped from {before[m]} to {at}"); // one cell a tick
                Assert.True(leader == from || at.Y == 1, $"tick {i}: {m} at {at} left the line while walking");
                Assert.True(Gap(at, leader) <= 3, $"tick {i}: {m} at {at}, leader at {leader}"); // at worst single file
                Assert.True(at.Y is 0 or 1 or 2, $"tick {i}: {m} at {at} went round the trees");
                Assert.False(leader != from && Gap(before[m], leader) >= 2 && at == before[m],
                    $"tick {i}: {m} stood still at {at} while behind"); // nobody waits for the leader to stop
            }
        }

        Assert.Equal(new GridPos(27, 2), engine.State.GetUnit(Id('B')).Position); // two abreast again at the end
        Assert.Equal(new GridPos(26, 1), engine.State.GetUnit(Id('C')).Position);
        Assert.Equal(new GridPos(26, 2), engine.State.GetUnit(Id('D')).Position);
    }

    [Fact]
    public void TheBoxFormation_FallsBackToTheLine_InANarrowCorridor()
    {
        var engine = Explore(["#########", "CBA......", "#########", "........z"], new FixedDiceRoller(),
            ('A', P, Facing.East), ('B', P, Facing.East), ('C', P, Facing.East), ('z', E, Facing.East));

        for (var i = 0; i < 10; i++)
        {
            engine.Execute(new WorldTickCommand(Id('A'), new GridPos(7, 1), PartyFormation.Box));
        }

        Assert.Equal(new GridPos(7, 1), engine.State.GetUnit(Id('A')).Position);
        Assert.Equal(new GridPos(6, 1), engine.State.GetUnit(Id('B')).Position);
        Assert.Equal(new GridPos(5, 1), engine.State.GetUnit(Id('C')).Position);
    }

    [Fact]
    public void LinkingAgain_TheOthersWalkBackIntoLine_BehindTheChosenHero()
    {
        var engine = Explore(["A..B" + new string('.', 26) + "C", new string('.', 30) + "z"], new FixedDiceRoller(),
            ('A', P, Facing.East), ('B', P, Facing.East), ('C', P, Facing.East), ('z', E, Facing.East));

        for (var i = 0; i < 40; i++)
        {
            engine.Execute(new WorldTickCommand(Id('C'))); // A is farther than a follower's usual search
        }

        GridPos At(char m) => engine.State.GetUnit(Id(m)).Position;
        Assert.Equal(1, Octagonal.Distance(At('A'), At('C'))); // closed up behind C, then B behind A
        Assert.Equal(1, Octagonal.Distance(At('B'), At('A')));
        Assert.True(At('A').X >= 28 && At('B').X >= 27);
    }
}
