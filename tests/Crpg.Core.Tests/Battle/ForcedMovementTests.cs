using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Forced movement and collisions (Rulebook §4.4): Pinned prevents a shove, Slow doesn't change it. The lab mage 'A'
/// pushes for free (no kinetic, no consequence).
/// </summary>
public sealed class ForcedMovementTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>'A' gives 'c' the <paramref name="condition"/> (no roll), ready to Push it; rolls follow initiative.</summary>
    private static TestBattle Pushing(string row, string condition, params int[] rolls)
    {
        var give = TerrainTests.Give(condition);
        var mage = TestContent.LabArcwright() with { Spells = [.. TestContent.LabArcwright().KnownSpells, give] };
        var battle = Started([row], new FixedDiceRoller([20, 1, .. rolls]), ('A', mage, P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', give, 'c');
        return battle;
    }

    [Theory]
    [InlineData("slow", 4)]   // Slow changes walking only
    [InlineData("pinned", 0)]
    public void Conditions_ScaleOrPreventAShove(string condition, int cells)
    {
        var battle = Pushing("Ac.........", condition, 15);

        var result = battle.Use('A', TestContent.Push, 'c');

        var pushed = result.Events.OfType<UnitPushed>().Single();
        Assert.Equal(cells, pushed.CellsMoved);
        Assert.False(pushed.StoppedEarly);
        Assert.DoesNotContain(result.Events, e => e is DamageDealt); // Pinned: nothing moves, nothing collides
    }

    [Fact]
    public void ASlowUnit_PushedIntoAWall_TakesTheCollision()
    {
        // pushed 4 from 1: it moves 2 and hits the wall on 4: 2d6 (3, 4) + Might 2, no doubling
        var battle = Pushing("Ac..#", "slow", 15, 3, 4);

        var result = battle.Use('A', TestContent.Push, 'c');

        Assert.Contains(result.Events, e => e is UnitPushed { StoppedEarly: true, CellsMoved: 2 });
        Assert.Equal(30 - (3 + 4 + 2), battle.UnitOf('c').Hp);
    }
}
