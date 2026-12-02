using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Cryo Barrier (Rulebook §12.4) and objects. 'A' is the test mage (Might 2, Finesse 0, 10 mana, thermal limits ±6)
/// and acts first; 'c' is an enemy dummy (Strike melee 1d6+2, Bow 2–6). Most tests use the lab Cryo Barrier (no thermal
/// requirement, no consequence) to isolate one rule.
/// </summary>
public sealed class CryoBarrierTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    // A at (2, 1). Clicking (3, 1) raises the wall on (3, 1), (3, 2), (3, 0).
    private static readonly string[] Open = [".....", "..A..", ".....", "....c"];
    private static readonly GridPos Front = new(3, 1);

    private static TestBattle Battle(string[] rows, UnitDefinition? arcwright = null, int hp = 30, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('A', arcwright ?? TestContent.WallArcwright(), P), ('c', TestContent.Dummy(hp: hp), E));

    private static Unit WallAt(TestBattle battle, GridPos cell) =>
        battle.State.UnitAt(cell) ?? throw new InvalidOperationException($"No wall at {cell}.");

    /// <summary>A raises the lab wall on <see cref="Front"/>, then A and c end their turns (one round end: +1).</summary>
    private static Unit RaiseAndPassRound(TestBattle battle, AbilityDefinition? wall = null)
    {
        Assert.True(battle.Use('A', wall ?? TestContent.LabCryoBarrier(), Front).IsAccepted);
        battle.EndTurn('A');
        battle.EndTurn('c');
        return WallAt(battle, Front);
    }

    [Fact]
    public void Raise_CoversTheClickedCellAndBothSides_AsOneNeutralObject()
    {
        var battle = Battle(Open);

        var result = battle.Use('A', TestContent.LabCryoBarrier(), Front);

        Assert.Equal(
            [
                "AbilityUsed { User = A, Ability = cryo_barrier, Target = (3, 1), VisualId = cryo_barrier, Source = Spell }",
                "ResourceChanged { Unit = A, Pool = Mana, Before = 10, After = 6, Cause = Cost, Delta = -4 }",
                "ObjectCreated cryo_barrier_1 Cryo Barrier [(3, 1) (3, 2) (3, 0)] hp 20 thermal -4",
            ],
            result.Events.Select(EventText.Describe));
        var wall = WallAt(battle, Front);
        Assert.Equal((Faction.Neutral, 20, -4), (wall.Faction, wall.Hp, wall.Thermal.Value));
        Assert.Same(wall, battle.State.UnitAt(new GridPos(3, 0)));
        Assert.Same(wall, battle.State.UnitAt(new GridPos(3, 2)));
        Assert.DoesNotContain(wall.Id, battle.State.TurnOrder);
    }

    [Fact]
    public void Raise_SkipsOccupiedAndWallCells()
    {
        var battle = Battle(["...#.", "..A..", "...c."]);

        battle.Use('A', TestContent.LabCryoBarrier(), Front);

        Assert.Equal([Front], WallAt(battle, Front).Cells);
    }

    [Theory]
    [InlineData(3, 0)] // diagonal neighbour
    [InlineData(4, 1)] // two cells away
    public void Raise_OnlyOnAStraightNeighbour(int x, int y)
    {
        var battle = Battle(Open);

        Assert.NotEqual(ValidationReason.None, battle.Use('A', TestContent.LabCryoBarrier(), new GridPos(x, y)).Reason);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Raise_WithNoFreeCell_IsRejected()
    {
        var battle = Battle(["...#.", "..Ac.", "...#."]);

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.LabCryoBarrier(), Front).Reason);
    }

    [Fact]
    public void TheWall_IsAWall_ForMovementAndSight()
    {
        var battle = Battle(Open);
        battle.Use('A', TestContent.LabCryoBarrier(), Front);

        var map = battle.State.Map;
        Assert.False(map.IsWalkable(Front));
        Assert.True(map.BlocksSight(Front));
        Assert.False(LineOfSight.HasLineOfSight(map, new GridPos(2, 1), new GridPos(4, 1)));
        battle.EndTurn('A');
        Assert.Equal(ValidationReason.NotWalkable, battle.Move('c', Front).Reason);
        // c (4, 3) → (2, 2): the diagonal (3, 3) → (2, 2) would cut the wall's corner at (3, 2), so it walks around.
        Assert.Equal(3, battle.Engine.GetReachable(Id('c')).CostTo(new GridPos(2, 2)));
    }

    [Fact]
    public void ThermalCost_TooWarm_IsRejected_AndPaysNothing()
    {
        var battle = Battle(Open, TestContent.WallArcwright(TestContent.CryoBarrier));

        Assert.Equal(ValidationReason.TooWarm, battle.Use('A', TestContent.CryoBarrier, Front).Reason);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void ThermalCost_Paid_Casts_AndTakesTheCold_WithNoConsequence()
    {
        // No thermal decay; a wall paying 2 cold after one Thermal Bolt (−3). The bolt misses (natural 1).
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { ThermalDecayPerTurn = 0 } };
        var wall = TestContent.PayThermal(-2, TestContent.CryoBarrier);
        var battle = Started(Open, new FixedDiceRoller(20, 1, 1), rules,
            ('A', TestContent.WallArcwright(TestContent.ThermalBolt, wall), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');

        var result = battle.Use('A', wall, Front);

        Assert.True(result.IsAccepted);
        Assert.Equal(-3 + 2, battle.UnitOf('A').Thermal.Value);
        Assert.DoesNotContain(result.Events.OfType<ResourceChanged>(), e => e.Cause == ResourceChangeCause.Consequence);
        Assert.Equal(10 - 2 - 4, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void AttacksOnTheWall_AlwaysHit_NoRoll_NoKinetic()
    {
        var battle = Battle([".....", "..A.c", ".....", "....."], rolls: [4]);
        battle.Use('A', TestContent.LabCryoBarrier(), Front);
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, Front);

        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(20 - 6, WallAt(battle, Front).Hp); // 1d6+2 = 4 + 2
        Assert.Equal(0, battle.UnitOf('c').Kinetic.Value);
        Assert.Equal(1, battle.Engine.PreviewAbility(Id('c'), TestContent.Bow.Id, new GridPos(3, 0)).HitChance);
    }

    [Fact]
    public void BrokenWall_IsGone_AndFreesItsCells()
    {
        var weak = TestContent.LabCryoBarrier() with
        {
            Spell = TestContent.LabCryoBarrier().Spell! with { Effects = [new WallEffect("cryo_barrier", "Cryo Barrier", 5, -6, 0, 1)] },
        };
        var battle = Battle([".....", "..A.c", ".....", "....."], TestContent.WallArcwright(weak), rolls: [6]);
        battle.Use('A', weak, Front);
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, Front);

        Assert.Contains(result.Events, e => e is UnitDefeated d && d.Unit == new UnitId("cryo_barrier_1"));
        Assert.Null(battle.State.UnitAt(Front));
        Assert.True(battle.State.Map.IsWalkable(Front));
        Assert.Equal(BattlePhase.InProgress, battle.State.Phase);
    }

    [Fact]
    public void EndOfRound_WarmsTheWallBy1()
    {
        var battle = Battle(Open);

        var wall = RaiseAndPassRound(battle);

        Assert.Equal(-3, wall.Thermal.Value);
    }

    [Fact]
    public void AtItsMeltPoint_TheWallMelts_AtTheRoundsEnd()
    {
        var thin = TestContent.LabCryoBarrier(startThermal: -1);
        var battle = Battle(Open, TestContent.WallArcwright(thin));
        battle.Use('A', thin, Front);
        battle.EndTurn('A');

        var result = battle.EndTurn('c');

        // The wall warms (−1 → 0), chills A and c (both touch it), melts, is removed; then the new round starts.
        var tail = result.Events.SkipWhile(e => e is not ResourceChanged).Select(e => e.GetType().Name).Take(7);
        Assert.Equal(
            ["ResourceChanged", "ResourceChanged", "ResourceChanged", "ObjectMelted", "UnitDefeated", "GroundChanged",
             "RoundStarted"],
            tail);
        Assert.Equal(ResourceChangeCause.Ambient, result.Events.OfType<ResourceChanged>().First().Cause);
        Assert.Null(battle.State.UnitAt(Front));
        Assert.Equal(BattlePhase.InProgress, battle.State.Phase);
    }

    [Fact]
    public void RoundEnd_TheWallsWarmingChillsEveryTouchingUnitOnce_DiagonalsIncluded()
    {
        // A (2, 1) touches all 3 wall cells; c (4, 3) touches (3, 2) diagonally.
        var battle = Battle(Open);

        var wall = RaiseAndPassRound(battle);

        Assert.Equal(-3, wall.Thermal.Value);
        Assert.Equal(-1, battle.UnitOf('A').Thermal.Value);
        Assert.Equal(-1, battle.UnitOf('c').Thermal.Value);
    }

    [Fact]
    public void RoundEnd_FarUnits_AreNotChilled()
    {
        var battle = Battle([".....", "..A..", ".....", ".....", "....c"]);

        RaiseAndPassRound(battle);

        Assert.Equal(0, battle.UnitOf('c').Thermal.Value);
    }

    [Fact]
    public void RoundEnd_OnlyTheWallActs_UnitsDecayAtTheirOwnTurnEnd()
    {
        var battle = Battle(Open);
        RaiseAndPassRound(battle); // round end: A chilled to −1

        var own = battle.EndTurn('A');

        Assert.Contains(new ResourceChanged(Id('A'), PoolKind.Thermal, -1, 0, ResourceChangeCause.Decay), own.Events);
        var roundEnd = battle.EndTurn('c').Events.ToList();
        var decays = roundEnd.Select((e, i) => (e, i)).Where(x => x.e is ResourceChanged { Cause: ResourceChangeCause.Decay });
        Assert.All(decays, d => Assert.Equal(Id('c'), ((ResourceChanged)d.e).Unit)); // only c's own turn end
        Assert.All(decays, d => Assert.True(d.i < roundEnd.FindIndex(e => e is TurnEnded)));
        Assert.Equal(-1, battle.UnitOf('A').Thermal.Value); // 0 after its decay, chilled again at the round end
    }

    [Fact]
    public void RoundEnd_ChillPastTheColdLimit_Overloads()
    {
        // Limits ±1, no decay: the 2nd round end pushes A from −1 to −2 → Frostbite and 1d4 (rolled 3).
        var rules = RulesConfig.Default with
        {
            Magic = MagicRules.Default with { ThermalMin = -1, ThermalMax = 1, ThermalDecayPerTurn = 0 },
        };
        var battle = Started([".....", "..A..", ".....", ".....", "....c"], new FixedDiceRoller(20, 1, 3), rules,
            ('A', TestContent.WallArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));
        RaiseAndPassRound(battle);
        battle.EndTurn('A');

        var result = battle.EndTurn('c');

        Assert.Contains(result.Events, e => e is ConditionApplied { Unit.Value: "A", ConditionId: "frostbite" });
        Assert.Equal(20 - 3, battle.UnitOf('A').Hp);
        Assert.Equal(0, battle.UnitOf('A').Thermal.Value);
    }

    [Fact]
    public void ThermalBolt_OnTheWall_DamagesAndHeatsIt_WithoutARoll()
    {
        var cold = TestContent.LabCryoBarrier(startThermal: -5);
        var battle = Battle(Open, TestContent.WallArcwright(TestContent.ThermalBolt, cold), rolls: [3]);
        var wall = RaiseAndPassRound(battle, cold); // thermal −4
        battle.Move('A', new GridPos(0, 1));

        var result = battle.Use('A', TestContent.ThermalBolt, Front);

        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(20 - 5, wall.Hp); // 1d6 = 3 + Might 2
        Assert.Equal(-4 + 3, wall.Thermal.Value); // Thermal Bolt's listed +3
        Assert.Empty(wall.Conditions);
    }

    [Fact]
    public void Fire_ReachingTheMeltPoint_MeltsItAtOnce()
    {
        var thin = TestContent.LabCryoBarrier(startThermal: -4);
        var battle = Battle(Open, TestContent.WallArcwright(TestContent.ThermalBolt, thin), rolls: [3]);
        var wall = RaiseAndPassRound(battle, thin); // −3 after the round
        battle.Move('A', new GridPos(0, 1));

        var result = battle.Use('A', TestContent.ThermalBolt, Front);

        Assert.Contains(result.Events, e => e is ObjectMelted);
        Assert.False(wall.IsAlive);
        Assert.Equal(0, wall.Thermal.Value); // reached 0, no overload
    }

    [Fact]
    public void Victory_IgnoresWalls()
    {
        var battle = Battle(Open, hp: 1, rolls: [15, 3]);
        RaiseAndPassRound(battle);
        battle.Move('A', new GridPos(2, 3));

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Contains(new BattleEnded(Faction.Player), result.Events);
    }

    [Fact]
    public void PushingTheWall_BouncesTheCasterBack_TheWallHolds()
    {
        var push = TestContent.LabArcwright().KnownSpells.Single(s => s.Id == TestContent.Push.Id);
        var battle = Battle(Open, TestContent.WallArcwright() with { Spells = [TestContent.LabCryoBarrier(), push] });
        var wall = RaiseAndPassRound(battle);

        var result = battle.Use('A', push, Front);

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(0, 1), battle.UnitOf('A').Position); // 2 cells back, then the map edge
        Assert.Equal(20, wall.Hp);
        Assert.Equal(Front, wall.Position);
    }
}
