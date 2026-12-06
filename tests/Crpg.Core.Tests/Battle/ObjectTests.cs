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
/// Objects (Rulebook §4.8), raised by a lab wall: Solidify on oil for mana only (its own rules are in
/// <c>TransmutationTests</c>). <c>&amp;</c> is oil. 'A' is the test mage (Might 2, Finesse 0, 10 mana) and acts first; 'c' is an enemy dummy (Strike
/// melee 1d6+2, Bow 2–6).
/// </summary>
public sealed class ObjectTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    // A at (2, 1). The wall rises on the oil (3, 1), (3, 2), (3, 0).
    private static readonly string[] Open = ["...&.", "..A&.", "...&.", "....c"];
    private static readonly GridPos Front = new(3, 1);
    private static readonly GridPos[] Sides = [new(3, 2), new(3, 0)];

    private static AbilityDefinition LabWall(int hp = 20) => TestContent.LabWall(hp);

    private static UnitDefinition Builder(params AbilityDefinition[] spells) =>
        TestContent.Arcwright() with { Spells = spells.Length > 0 ? spells : [TestContent.LabBolt, LabWall()] };

    private static TestBattle Battle(string[] rows, UnitDefinition? builder = null, int hp = 30, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('A', builder ?? Builder(), P), ('c', TestContent.Dummy(hp: hp), E));

    private static Unit WallAt(TestBattle battle, GridPos cell) =>
        battle.State.UnitAt(cell) ?? throw new InvalidOperationException($"No wall at {cell}.");

    /// <summary>A raises the lab wall on <see cref="Front"/>, then A and c end their turns.</summary>
    private static Unit RaiseAndPassRound(TestBattle battle, AbilityDefinition? wall = null)
    {
        Assert.True(battle.Use('A', wall ?? LabWall(), Front, Sides).IsAccepted);
        battle.EndTurn('A');
        battle.EndTurn('c');
        return WallAt(battle, Front);
    }

    [Fact]
    public void Raise_CoversTheThreeCells_AsOneNeutralObject_OutsideTheTurnOrder()
    {
        var battle = Battle(Open);

        var result = battle.Use('A', LabWall(), Front, Sides);

        Assert.Contains("ObjectCreated lab_wall_1 Lab Wall [(3, 1) (3, 2) (3, 0)] hp 20",
            result.Events.Select(EventText.Describe));
        var wall = WallAt(battle, Front);
        Assert.Equal((Faction.Neutral, 20), (wall.Faction, wall.Hp));
        Assert.Same(wall, battle.State.UnitAt(new GridPos(3, 0)));
        Assert.Same(wall, battle.State.UnitAt(new GridPos(3, 2)));
        Assert.DoesNotContain(wall.Id, battle.State.TurnOrder);
        Assert.False(wall.HasPool(PoolKind.Heat));
    }

    [Fact]
    public void TheWall_IsAWall_ForMovementAndSight()
    {
        var battle = Battle(Open);
        battle.Use('A', LabWall(), Front, Sides);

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
    public void AttacksOnTheWall_AlwaysHit_NoRoll_NoKinetic()
    {
        var battle = Battle(["...&.", "..A&c", "...&.", "....."], rolls: [4]);
        battle.Use('A', LabWall(), Front, Sides);
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, Front);

        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(20 - 6, WallAt(battle, Front).Hp); // 1d6+2 = 4 + 2
        Assert.Equal(0, battle.UnitOf('c').Kinetic.Value);
        Assert.Equal(1, battle.Engine.PreviewAbility(Id('c'), TestContent.Bow.Id, new GridPos(3, 0)).HitChance);
    }

    [Fact]
    public void BrokenWall_IsGone_AndLeavesBareGround()
    {
        var weak = LabWall(hp: 5);
        var battle = Battle(["...&.", "..A&c", "...&.", "....."], Builder(weak), rolls: [6]);
        battle.Use('A', weak, Front, Sides);
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, Front);

        Assert.Contains(result.Events, e => e is UnitDefeated d && d.Unit == new UnitId("lab_wall_1"));
        Assert.Null(battle.State.UnitAt(Front));
        Assert.True(battle.State.Map.IsWalkable(Front));
        Assert.Empty(battle.State.Ground.At(Front));
        Assert.Equal(BattlePhase.InProgress, battle.State.Phase);
    }

    [Fact]
    public void AFireSpell_OnTheWall_DamagesIt_WithoutARoll_AndGivesItNoTemperature()
    {
        var battle = Battle(Open, rolls: [3]);
        var wall = RaiseAndPassRound(battle);
        battle.Move('A', new GridPos(0, 1));

        var result = battle.Use('A', TestContent.LabBolt, Front);

        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(20 - 5, wall.Hp); // 1d6 = 3 + Might 2
        Assert.Empty(wall.Conditions); // objects have no temperature (Rulebook §4.8)
    }

    [Fact]
    public void Victory_IgnoresWalls()
    {
        var battle = Battle(Open, hp: 1, rolls: [15, 3]);
        RaiseAndPassRound(battle);
        battle.Move('A', new GridPos(2, 3));

        var result = battle.Use('A', TestContent.LabBolt, 'c');

        Assert.Contains(new BattleEnded(Faction.Player), result.Events);
    }

    [Fact]
    public void PushingTheWall_BouncesTheCasterBack_TheWallHolds()
    {
        var push = TestContent.LabArcwright().KnownSpells.Single(s => s.Id == TestContent.Push.Id);
        var battle = Battle(Open, Builder(LabWall(), push));
        var wall = RaiseAndPassRound(battle);

        var result = battle.Use('A', push, Front);

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(0, 1), battle.UnitOf('A').Position); // 2 cells back, then the map edge
        Assert.Equal(20, wall.Hp);
        Assert.Equal(Front, wall.Position);
    }
}
