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

/// <summary>Exploration outside combat: vision, the party walk, detection, combats starting, joining and ending (Rulebook §18).</summary>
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

    /// <summary>
    /// Sends world ticks with <paramref name="leader"/> heading for <paramref name="destination"/> until the leader is
    /// there and nobody moves, or a combat starts. Returns every event and each walker's cells (start first).
    /// </summary>
    private static (List<IBattleEvent> Events, Dictionary<UnitId, List<GridPos>> Tracks) Walk(
        BattleEngine engine, char leader, GridPos destination, int maxTicks = 200)
    {
        var events = new List<IBattleEvent>();
        var tracks = new Dictionary<UnitId, List<GridPos>>();
        for (var i = 0; i < maxTicks; i++)
        {
            var result = engine.Execute(new WorldTickCommand(Id(leader), destination));
            Assert.True(result.IsAccepted, result.Reason.ToString());
            events.AddRange(result.Events);
            var walked = result.Events.OfType<UnitsWalked>().SelectMany(w => w.Paths).ToList();
            foreach (var path in walked)
            {
                if (!tracks.TryGetValue(path.Unit, out var track))
                {
                    tracks[path.Unit] = track = [path.Cells[0]];
                }

                track.Add(path.Cells[^1]);
            }

            if (engine.State.Phase != BattlePhase.Exploring
                || (walked.Count == 0 && engine.State.GetUnit(Id(leader)).Position == destination))
            {
                break;
            }
        }

        return (events, tracks);
    }

    [Fact]
    public void CombatRange_Cells_IsOneUnionOfTheRanges_InsideTheMap()
    {
        var map = TestMap.Open(10, 3);

        var cells = CombatRange.Cells(map, [new GridPos(1, 1), new GridPos(3, 1), new GridPos(1, 1)], 1);

        Assert.Equal(15, cells.Count); // two 3×3 squares (octagonal 1) sharing column 2: x 0..4 on rows 0..2
        Assert.Equal(cells.Distinct().Count(), cells.Count);
        Assert.DoesNotContain(new GridPos(5, 1), cells);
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
            engine.Validate(new WorldTickCommand(Id('g'), new GridPos(9, 0))).Reason);
    }

    [Fact]
    public void ExploreMove_LeaderWalksWithoutLimit_FollowerTrails_NothingGained()
    {
        var engine = Explore(
            ["BA...................", ".....................", "....................g"],
            new FixedDiceRoller(),
            ('A', TestContent.Dummy(stride: 2), P, Facing.East),
            ('B', TestContent.Dummy(stride: 2), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.East));
        engine.Start();

        var (events, _) = Walk(engine, 'A', new GridPos(12, 0));

        var ticks = events.OfType<UnitsWalked>().ToList();
        Assert.Equal(11, ticks.Count); // one step per tick, both at once
        Assert.All(ticks, t => Assert.Equal([Id('A'), Id('B')], t.Paths.Select(p => p.Unit)));
        Assert.All(ticks.SelectMany(t => t.Paths), p => Assert.Equal(2, p.Cells.Count));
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

        var (_, paths) = Walk(engine, 'A', new GridPos(6, 4));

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

        Walk(engine, 'A', new GridPos(8, 0));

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

        Walk(engine, 'A', new GridPos(3, 1));

        Assert.Equal(new GridPos(3, 1), engine.State.GetUnit(Id('A')).Position);
        Assert.Equal(new GridPos(2, 1), engine.State.GetUnit(Id('B')).Position);
    }

    [Fact]
    public void ExploreMove_StopsWhenSeen_AndStartsCombatWithTheEnemiesNearTheSpotter()
    {
        var engine = Explore(
            ["B...................................", "A..............g...................f", "................h..................."],
            new FixedDiceRoller(10, 10, 10, 10),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('B', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.West), // sees x ≥ 7 on its row
            ('h', TestContent.Dummy(), E, Facing.East), // 1 cell from the spotter: joins
            ('f', TestContent.Dummy(), E, Facing.East)); // 20 cells away: stays out
        engine.Start();

        var (events, _) = Walk(engine, 'A', new GridPos(12, 1));

        Assert.Equal(new GridPos(7, 1), engine.State.GetUnit(Id('A')).Position);
        var started = Assert.Single(events.OfType<CombatStarted>());
        Assert.Equal(Id('g'), started.Spotter);
        Assert.Equal(Id('A'), started.Seen);
        Assert.Equal([Id('A'), Id('B'), Id('g'), Id('h')], started.Combatants);
        Assert.Single(events.OfType<BattleStarted>());
        Assert.Equal(BattlePhase.InProgress, engine.State.Phase);
        Assert.False(engine.State.IsCombatant(Id('f')));
        Assert.DoesNotContain(Id('f'), engine.State.TurnOrder);
        Assert.Equal(ValidationReason.InCombat,
            engine.Validate(new WorldTickCommand(Id('A'), new GridPos(0, 2))).Reason);
        Assert.True(engine.Validate(new WorldTickCommand(Id('A'))).IsValid); // the clock still runs in combat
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
        // initiative A 20, g 1; A gains 3 Heat; Strike: d20 19 hits, d6 1 → 3 damage defeats g (1 HP)
        var stoke = TestContent.Stoke(3);
        var engine = Explore(["A.g..................f"], new FixedDiceRoller(20, 1, 19, 1),
            ('A', TestContent.Dummy() with { Spells = [stoke] }, P, Facing.East),
            ('g', TestContent.Dummy(hp: 1), E, Facing.West),
            ('f', TestContent.Dummy(), E, Facing.East));
        var start = engine.Start();
        Assert.Single(start.OfType<CombatStarted>());
        engine.Execute(new MoveCommand(Id('A'), new GridPos(1, 0)));
        engine.Execute(new UseAbilityCommand(Id('A'), stoke.Id, new GridPos(1, 0)));
        Assert.Equal(3, engine.State.GetUnit(Id('A')).Heat.Value);

        var result = engine.Execute(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(2, 0)));

        Assert.Contains(result.Events, e => e is CombatEnded);
        Assert.IsType<ExplorationStarted>(result.Events[^1]);
        Assert.DoesNotContain(result.Events, e => e is BattleEnded);
        var hero = engine.State.GetUnit(Id('A'));
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
        Assert.Equal(hero.MaxHp, hero.Hp);
        Assert.Equal(0, hero.Kinetic.Value);
        Assert.Equal(0, hero.Heat.Value); // Rulebook §9.5: Heat is lost when the combat ends
        Assert.Equal(TurnResources.None, hero.Resources);
        Assert.True(engine.Validate(new WorldTickCommand(Id('A'), new GridPos(5, 0))).IsValid);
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
    public void AVanguardWalkingWithinTheCombatRange_PullsAnExploringEnemyIn_AtItsInitiativePlace()
    {
        // initiative A 20, g 1; f rolls 5 when it joins: between A and g, so it acts this round
        var engine = Explore(["g.......A................f"], new FixedDiceRoller(20, 1, 5),
            ('A', TestContent.Dummy(stride: 10), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.East),
            ('f', TestContent.Dummy(), E, Facing.East)); // 17 cells from A, looking off the map
        engine.Start();
        Assert.False(engine.State.IsCombatant(Id('f')));

        var result = engine.Execute(new MoveCommand(Id('A'), new GridPos(15, 0))); // 10 cells from f

        var joined = Assert.Single(result.Events.OfType<CombatJoined>());
        Assert.Equal([Id('f')], joined.Units);
        Assert.Equal([Id('A'), Id('f'), Id('g')], joined.TurnOrder);
        Assert.True(engine.State.IsCombatant(Id('f')));
        Assert.Equal(Id('A'), engine.State.ActiveUnit);
        engine.Execute(new EndTurnCommand(Id('A')));
        Assert.Equal(Id('f'), engine.State.ActiveUnit);
    }

    [Fact]
    public void TheCombatRange_SpreadsThroughEveryUnitItReaches_WhenTheFightStarts()
    {
        // g sees A; h is 9 from g, k is 9 from h (18 from g): both join; initiative rolls for A, g, h, k
        var engine = Explore(["A.g........h........k"], new FixedDiceRoller(10, 9, 8, 7),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.West),
            ('h', TestContent.Dummy(), E, Facing.East),
            ('k', TestContent.Dummy(), E, Facing.East));

        var events = engine.Start();

        Assert.Equal([Id('A'), Id('g'), Id('h'), Id('k')], events.OfType<CombatStarted>().Single().Combatants);
    }

    // ---- Patrols (Rulebook §18)

    /// <summary>Like <see cref="Explore"/>, with a patrol radius per unit and custom rules.</summary>
    private static BattleEngine Patrolled(
        string[] rows,
        IDiceRoller dice,
        RulesConfig? rules,
        params (char Marker, UnitDefinition Definition, Faction Faction, Facing Facing, int Radius)[] units)
    {
        var parsed = TestMap.Parse(rows);
        var placements = units
            .Select(u => new UnitPlacement(Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker), u.Facing, u.Radius))
            .ToList();
        return new BattleEngine(
            new BattleSetup(parsed.Map, placements, rules, Mode: BattleMode.Exploration), dice, TestBattle.AlwaysReact);
    }

    [Fact]
    public void APatrol_WandersAndTurns_NeverFartherThanItsRadiusFromHome()
    {
        var engine = Patrolled(
            ["A........................", ".........................", ".........................",
             ".........................", "....................g....", ".........................",
             "........................."],
            new SeededDiceRoller(7), null,
            ('A', TestContent.Dummy(), P, Facing.East, 0),
            ('g', TestContent.Dummy(), E, Facing.East, 2)); // 22 cells away: never sees A
        engine.Start();
        var marauder = engine.State.GetUnit(Id('g'));
        var walked = 0;
        var turned = 0;

        for (var i = 0; i < 300; i++)
        {
            var tick = engine.Execute(new WorldTickCommand(Id('A')));
            Assert.True(tick.IsAccepted, tick.Reason.ToString());
            walked += tick.Events.OfType<UnitsWalked>().Count();
            turned += tick.Events.OfType<UnitTurned>().Count();
            Assert.True(Octagonal.Distance(marauder.Home, marauder.Position) <= 2, $"{marauder.Position} left home {marauder.Home}");
        }

        Assert.True(walked > 0);
        Assert.True(turned > 0);
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
    }

    [Fact]
    public void APatrolTurningTowardTheParty_StartsACombat_WhileThePartyStandsStill()
    {
        // countdown d1; act: d6 4 = turn, d8 7 = West; next countdown d1; initiative A 10, g 10
        var rules = RulesConfig.Default with
        {
            Exploration = ExplorationRules.Default with { PatrolMinTicks = 1, PatrolMaxTicks = 1 },
        };
        var engine = Patrolled(["A....g...."], new FixedDiceRoller(1, 4, 7, 1, 10, 10), rules,
            ('A', TestContent.Dummy(), P, Facing.East, 0),
            ('g', TestContent.Dummy(), E, Facing.East, 2));
        engine.Start();

        var tick = engine.Execute(new WorldTickCommand(Id('A')));

        Assert.Equal(new UnitTurned(Id('g'), Facing.West), tick.Events.OfType<UnitTurned>().Single());
        Assert.Equal(Id('g'), Assert.Single(tick.Events.OfType<CombatStarted>()).Spotter);
        Assert.Equal(BattlePhase.InProgress, engine.State.Phase);
    }

    [Fact]
    public void DuringACombat_BystandersKeepPatrolling_AndCombatantsDont()
    {
        var engine = Patrolled(
            ["A.g...........................", "..............................", ".............................f"],
            new SeededDiceRoller(3), null,
            ('A', TestContent.Dummy(), P, Facing.East, 0),
            ('g', TestContent.Dummy(), E, Facing.West, 2), // sees A: fights
            ('f', TestContent.Dummy(), E, Facing.East, 2)); // far away, looking off the map
        engine.Start();
        Assert.Equal(BattlePhase.InProgress, engine.State.Phase);
        var spotter = engine.State.GetUnit(Id('g')).Position;
        var moved = new HashSet<UnitId>();

        for (var i = 0; i < 100; i++)
        {
            var tick = engine.Execute(new WorldTickCommand(Id('A')));
            Assert.True(tick.IsAccepted, tick.Reason.ToString());
            moved.UnionWith(tick.Events.OfType<UnitsWalked>().SelectMany(w => w.Paths).Select(p => p.Unit));
        }

        Assert.Contains(Id('f'), moved);
        Assert.DoesNotContain(Id('g'), moved);
        Assert.DoesNotContain(Id('A'), moved);
        Assert.Equal(spotter, engine.State.GetUnit(Id('g')).Position);
        Assert.False(engine.State.IsCombatant(Id('f')));
    }

    [Fact]
    public void AUnitWithoutAPatrolRadius_NeverMoves_AndRollsNothing()
    {
        var engine = Patrolled(["A.........g"], new FixedDiceRoller(), null,
            ('A', TestContent.Dummy(), P, Facing.East, 0),
            ('g', TestContent.Dummy(), E, Facing.East, 0));
        engine.Start();

        var tick = engine.Execute(new WorldTickCommand(Id('A')));

        Assert.True(tick.IsAccepted);
        Assert.Empty(tick.Events);
    }

    // ---- Heroes outside a fight (Rulebook §18)

    /// <summary>
    /// 'g' (looking East) sees 'A' at once: initiative A 10, g 5. 'B' is 25 cells from g — beyond the join range — and
    /// stays out; then <paramref name="joinRoll"/> is B's initiative when it joins.
    /// </summary>
    private static BattleEngine FightWithAHeroOutside(int joinRoll)
    {
        var engine = Explore(["g....A...................B"], new FixedDiceRoller(10, 5, joinRoll),
            ('A', TestContent.Dummy(), P, Facing.East),
            ('B', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.East));
        engine.Start();
        return engine;
    }

    /// <summary>Walks the outside hero 'B' west, tick by tick, until it joins; returns the joining tick's events.</summary>
    private static IReadOnlyList<IBattleEvent> WalkInUntilJoined(BattleEngine engine)
    {
        for (var i = 0; i < 30; i++)
        {
            var tick = engine.Execute(new WorldTickCommand(Id('B'), new GridPos(10, 0)));
            Assert.True(tick.IsAccepted, tick.Reason.ToString());
            if (tick.Events.OfType<CombatJoined>().Any())
            {
                return tick.Events;
            }
        }

        throw new InvalidOperationException("B never joined.");
    }

    [Fact]
    public void OnlyHeroesInRangeOfTheSpotter_Fight_TheOthersKeepWalkingInRealTime()
    {
        var engine = FightWithAHeroOutside(joinRoll: 1);

        Assert.Equal(BattlePhase.InProgress, engine.State.Phase);
        Assert.True(engine.State.IsCombatant(Id('A')));
        Assert.False(engine.State.IsCombatant(Id('B')));
        Assert.True(engine.Validate(new WorldTickCommand(Id('B'), new GridPos(20, 0))).IsValid);
        Assert.Equal(ValidationReason.InCombat,
            engine.Validate(new WorldTickCommand(Id('A'), new GridPos(3, 0))).Reason);
        var tick = engine.Execute(new WorldTickCommand(Id('B'), new GridPos(20, 0)));
        Assert.Equal(new GridPos(24, 0), engine.State.GetUnit(Id('B')).Position);
        Assert.Contains(tick.Events, e => e is UnitsWalked);
    }

    [Fact]
    public void AHeroEnteringTheRange_JoinsAtOnce_AndALowRollActsLaterThisRound()
    {
        var engine = FightWithAHeroOutside(joinRoll: 1);

        var joined = WalkInUntilJoined(engine);

        Assert.Equal(new GridPos(15, 0), engine.State.GetUnit(Id('B')).Position); // 10 cells from A, who fights
        Assert.Contains(joined, e => e is InitiativeRolling { Rollers: [var b] } && b == Id('B'));
        Assert.Equal([Id('A'), Id('g'), Id('B')], joined.OfType<CombatJoined>().Single().TurnOrder);
        Assert.Equal(Id('A'), engine.State.ActiveUnit);
        engine.Execute(new EndTurnCommand(Id('A')));
        engine.Execute(new EndTurnCommand(Id('g')));
        Assert.Equal(Id('B'), engine.State.ActiveUnit); // still this round
        Assert.Equal(1, engine.State.Round);
    }

    [Fact]
    public void AHeroWhosePlaceHasPassed_ActsFromTheNextRound()
    {
        var engine = FightWithAHeroOutside(joinRoll: 20);

        var joined = WalkInUntilJoined(engine);

        Assert.Equal([Id('B'), Id('A'), Id('g')], joined.OfType<CombatJoined>().Single().TurnOrder);
        Assert.Equal(Id('A'), engine.State.ActiveUnit); // the turn in progress goes on
        engine.Execute(new EndTurnCommand(Id('A')));
        engine.Execute(new EndTurnCommand(Id('g')));
        Assert.Equal(Id('B'), engine.State.ActiveUnit);
        Assert.Equal(2, engine.State.Round);
    }

    [Fact]
    public void WhenEveryHeroInTheFightFalls_TheFightEnds_AndTheOthersKeepExploring()
    {
        // initiative A 10, g 5; g strikes A: d20 19, d6 1 → 3 defeats A (1 HP)
        var engine = Explore(["Ag...........................B"], new FixedDiceRoller(10, 5, 19, 1),
            ('A', TestContent.Dummy(hp: 1), P, Facing.East),
            ('B', TestContent.Dummy(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.West));
        engine.Start();
        engine.Execute(new EndTurnCommand(Id('A')));

        var result = engine.Execute(new UseAbilityCommand(Id('g'), TestContent.Strike.Id, new GridPos(0, 0)));

        Assert.Contains(result.Events, e => e is UnitDowned { Unit.Value: "A" });
        Assert.Contains(result.Events, e => e is CombatEnded);
        Assert.Contains(result.Events, e => e is UnitUnconscious { Unit.Value: "A" }); // no one left to help (Rulebook §3.3)
        Assert.DoesNotContain(result.Events, e => e is BattleEnded);
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
        Assert.True(engine.Validate(new WorldTickCommand(Id('B'), new GridPos(20, 0))).IsValid);
    }
}
