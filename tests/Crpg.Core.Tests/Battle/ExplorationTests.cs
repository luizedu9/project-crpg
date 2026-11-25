using Crpg.Core.Abilities;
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

/// <summary>Exploration outside combat: vision, the party walk, detection, combats starting, joining and ending (EXPLORATION_SPEC).</summary>
public sealed class ExplorationTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static UnitId Id(char marker) => new(marker.ToString());

    /// <summary>An exploration encounter from an ASCII map; units placed in argument order, every reaction taken.</summary>
    private static BattleEngine Explore(
        string[] rows, IDiceRoller dice, params (char Marker, UnitDefinition Definition, Faction Faction, Facing Facing)[] units)
    {
        var parsed = TestMap.Parse(rows);
        var placements = units
            .Select(u => new UnitPlacement(Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker), u.Facing))
            .ToList();
        return new BattleEngine(
            new BattleSetup(parsed.Map, placements, Mode: BattleMode.Exploration), dice, TestBattle.AlwaysReact);
    }

    [Fact]
    public void VisionCone_SeesAheadWithinRangeAndAngle_NotBehindBeyondOrThroughWalls()
    {
        var map = TestMap.Parse(
            "..........",
            "....#.....",
            "..........",
            "..........").Map;
        var rules = ExplorationRules.Default with { VisionRange = 4 };
        var eye = new GridPos(2, 2);

        Assert.True(VisionCone.Sees(map, eye, Facing.East, new GridPos(6, 2), rules)); // straight ahead, range 4
        Assert.True(VisionCone.Sees(map, eye, Facing.East, new GridPos(5, 3), rules)); // inside the 90° cone
        Assert.False(VisionCone.Sees(map, eye, Facing.East, new GridPos(7, 2), rules)); // beyond the range
        Assert.False(VisionCone.Sees(map, eye, Facing.East, new GridPos(1, 2), rules)); // behind
        Assert.False(VisionCone.Sees(map, eye, Facing.East, new GridPos(3, 0), rules)); // outside the angle
        Assert.False(VisionCone.Sees(map, eye, Facing.NorthEast, new GridPos(6, 0), rules)); // the wall in between
        Assert.False(VisionCone.Sees(map, eye, Facing.East, eye, rules)); // never its own cell
    }

    [Fact]
    public void Start_InExploration_HasNoTurnsAndBlocksCombatCommands()
    {
        var engine = Explore(["A.........g"], new FixedDiceRoller(),
            ('A', TestContent.Dummy(), P, Facing.East), ('g', TestContent.Dummy(), E, Facing.East));

        var events = engine.Start();

        Assert.IsType<ExplorationStarted>(Assert.Single(events));
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
        Assert.Null(engine.State.ActiveUnit);
        Assert.Empty(engine.State.TurnOrder);
        Assert.False(engine.State.IsCombatant(Id('A')));
        Assert.Equal(ValidationReason.NotInCombat, engine.Validate(new MoveCommand(Id('A'), new GridPos(1, 0))).Reason);
        Assert.Equal(ValidationReason.NotInCombat, engine.Validate(new EndTurnCommand(Id('A'))).Reason);
        Assert.Equal(ValidationReason.NotInParty,
            engine.Validate(new ExploreMoveCommand(Id('g'), new GridPos(9, 0))).Reason);
    }

    [Fact]
    public void ExploreMove_LeaderWalksWithoutLimit_FollowerTrails_NothingGained()
    {
        var engine = Explore(
            ["BA...................", ".....................", "....................g"],
            new FixedDiceRoller(),
            ('A', TestContent.Dummy(speed: 2), P, Facing.East),
            ('B', TestContent.Dummy(speed: 2), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.East));
        engine.Start();

        var result = engine.Execute(new ExploreMoveCommand(Id('A'), new GridPos(12, 0)));

        Assert.True(result.IsAccepted);
        var moved = Assert.IsType<PartyMoved>(Assert.Single(result.Events));
        Assert.Equal([Id('A'), Id('B')], moved.Paths.Select(p => p.Unit));
        Assert.All(moved.Paths, p => Assert.Equal(moved.Paths[0].Cells.Count, p.Cells.Count));
        Assert.Equal(new GridPos(12, 0), engine.State.GetUnit(Id('A')).Position);
        Assert.Equal(new GridPos(11, 0), engine.State.GetUnit(Id('B')).Position);
        Assert.Equal(0, engine.State.GetUnit(Id('A')).Kinetic.Value);
        Assert.Equal(Facing.East, engine.State.GetUnit(Id('B')).Facing);
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
    }

    [Fact]
    public void ExploreMove_EachFollowerWalksExactlyTheCellsTheUnitAheadLeft()
    {
        var engine = Explore(
            ["CBA.........", "............", "............", "............", "............", "...........g"],
            new FixedDiceRoller(),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('B', TestContent.Dummy(), P, Facing.East),
            ('C', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.South));
        engine.Start();

        var result = engine.Execute(new ExploreMoveCommand(Id('A'), new GridPos(6, 4)));

        var paths = Assert.IsType<PartyMoved>(Assert.Single(result.Events)).Paths.ToDictionary(p => p.Unit, p => p.Cells);
        Assert.All(paths[Id('B')].Skip(1), cell => Assert.Contains(cell, paths[Id('A')]));
        Assert.All(paths[Id('C')].Skip(1), cell => Assert.Contains(cell, paths[Id('B')]));
        var leaderPath = paths[Id('A')];
        Assert.Equal(leaderPath[^2], engine.State.GetUnit(Id('B')).Position); // right behind, on the leader's cells
        Assert.Equal(leaderPath[^3], engine.State.GetUnit(Id('C')).Position);
    }

    [Fact]
    public void ExploreMove_AFollowerOutOfLine_RejoinsThenWalksTheTrail()
    {
        var engine = Explore(
            ["A..........", "...........", "...........", "B.........g"],
            new FixedDiceRoller(),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('B', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.South));
        engine.Start();

        engine.Execute(new ExploreMoveCommand(Id('A'), new GridPos(8, 0)));

        Assert.Equal(new GridPos(7, 0), engine.State.GetUnit(Id('B')).Position);
    }

    [Fact]
    public void ExploreMove_LeaderSwapsWithAPartyMemberInItsWay()
    {
        var engine = Explore(["######", "AB...#", "#####g"], new FixedDiceRoller(),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('B', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.South));
        engine.Start();

        var result = engine.Execute(new ExploreMoveCommand(Id('A'), new GridPos(3, 1)));

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(3, 1), engine.State.GetUnit(Id('A')).Position);
        Assert.Equal(new GridPos(2, 1), engine.State.GetUnit(Id('B')).Position);
    }

    [Fact]
    public void ExploreMove_StopsWhenSeen_AndStartsCombatWithTheEnemiesNearTheSpotter()
    {
        var engine = Explore(
            ["B.............................", "A..............g.............f", "................h............."],
            new FixedDiceRoller(10, 10, 10, 10),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('B', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.West), // sees x ≥ 7 on its row
            ('h', TestContent.Dummy(), E, Facing.East), // 1 cell from the spotter: joins
            ('f', TestContent.Dummy(), E, Facing.East)); // 14 cells away: stays out
        engine.Start();

        var result = engine.Execute(new ExploreMoveCommand(Id('A'), new GridPos(12, 1)));

        Assert.Equal(new GridPos(7, 1), engine.State.GetUnit(Id('A')).Position);
        var started = Assert.Single(result.Events.OfType<CombatStarted>());
        Assert.Equal(Id('g'), started.Spotter);
        Assert.Equal(Id('A'), started.Seen);
        Assert.Equal([Id('A'), Id('B'), Id('g'), Id('h')], started.Combatants);
        Assert.Single(result.Events.OfType<BattleStarted>());
        Assert.Equal(BattlePhase.InProgress, engine.State.Phase);
        Assert.False(engine.State.IsCombatant(Id('f')));
        Assert.DoesNotContain(Id('f'), engine.State.TurnOrder);
        Assert.Equal(ValidationReason.InCombat,
            engine.Validate(new ExploreMoveCommand(Id('A'), new GridPos(0, 2))).Reason);
    }

    [Fact]
    public void Equip_WhileExploring_IsFree()
    {
        var engine = Explore(["A........g"], new FixedDiceRoller(),
            ('A', TestContent.Armed(10, 12, TestContent.Longsword, TestContent.Dagger), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.East));
        engine.Start();

        var result = engine.Execute(new EquipItemCommand(Id('A'), "dagger"));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal("dagger", engine.State.GetUnit(Id('A')).EquippedWeapon?.Id);
        Assert.Equal(ValidationReason.NotInCombat,
            engine.Validate(new UseAbilityCommand(Id('A'), new AbilityId("stab"), new GridPos(9, 0))).Reason);
    }

    [Fact]
    public void WinningACombat_WithEnemiesLeft_GoesBackToExploring_KeepingHpAndClearingPools()
    {
        // initiative A 20, g 1; Strike: d20 19 hits, d6 1 → 3 damage defeats g (1 HP)
        var engine = Explore(["A.g..................f"], new FixedDiceRoller(20, 1, 19, 1),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(hp: 1), E, Facing.West),
            ('f', TestContent.Dummy(), E, Facing.East));
        var start = engine.Start();
        Assert.Single(start.OfType<CombatStarted>());
        engine.Execute(new MoveCommand(Id('A'), new GridPos(1, 0)));

        var result = engine.Execute(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(2, 0)));

        Assert.Contains(result.Events, e => e is CombatEnded);
        Assert.IsType<ExplorationStarted>(result.Events[^1]);
        Assert.DoesNotContain(result.Events, e => e is BattleEnded);
        var hero = engine.State.GetUnit(Id('A'));
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
        Assert.Equal(hero.MaxHp, hero.Hp);
        Assert.Equal(0, hero.Kinetic.Value);
        Assert.Equal(TurnResources.None, hero.Resources);
        Assert.True(engine.Validate(new ExploreMoveCommand(Id('A'), new GridPos(5, 0))).IsValid);
    }

    [Fact]
    public void WinningTheCombat_AgainstTheLastEnemies_EndsTheEncounter()
    {
        var engine = Explore(["A.g"], new FixedDiceRoller(20, 1, 19, 1),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(hp: 1), E, Facing.West));
        engine.Start();
        engine.Execute(new MoveCommand(Id('A'), new GridPos(1, 0)));

        var result = engine.Execute(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(2, 0)));

        Assert.Equal(Faction.Player, Assert.Single(result.Events.OfType<BattleEnded>()).Winner);
        Assert.DoesNotContain(result.Events, e => e is CombatEnded);
        Assert.Equal(BattlePhase.Ended, engine.State.Phase);
    }

    [Fact]
    public void AHurtBystander_JoinsAtTheNextRoundStart_ActingLast()
    {
        // initiative A 20, g 1; A hits f (d20 19, d6 1 → 3); f rolls 5 when it joins
        var engine = Explore(["g.......A...f..."], new FixedDiceRoller(20, 1, 19, 1, 5),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.East),
            ('f', TestContent.Dummy(), E, Facing.East)); // 12 cells from g, looks away from A
        engine.Start();
        Assert.False(engine.State.IsCombatant(Id('f')));
        engine.Execute(new MoveCommand(Id('A'), new GridPos(11, 0)));
        engine.Execute(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(12, 0)));
        engine.Execute(new EndTurnCommand(Id('A')));

        var result = engine.Execute(new EndTurnCommand(Id('g')));

        var joined = Assert.Single(result.Events.OfType<CombatJoined>());
        Assert.Equal([Id('f')], joined.Units);
        Assert.Equal([Id('A'), Id('g'), Id('f')], joined.TurnOrder);
        Assert.True(engine.State.IsCombatant(Id('f')));
        Assert.Equal(Id('A'), engine.State.ActiveUnit);
    }

    [Fact]
    public void Bystanders_DontMakeOpportunityAttacks()
    {
        var engine = Explore(["g.......A..f"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.East),
            ('f', TestContent.Dummy(), E, Facing.East)); // 11 cells from g: left out
        engine.Start();
        engine.Execute(new MoveCommand(Id('A'), new GridPos(10, 0)));

        var result = engine.Execute(new MoveCommand(Id('A'), new GridPos(8, 0)));

        Assert.DoesNotContain(result.Events, e => e is OpportunityAttackMade);
        Assert.Null(engine.PendingReaction);
    }
}
