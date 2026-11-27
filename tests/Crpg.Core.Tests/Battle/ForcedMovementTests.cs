using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Forced movement and collisions (Rulebook §4.4): Heavy halves and Buoyant doubles a shove, Pinned prevents it, and a
/// Heavy unit doubles the collision dice. The lab mage 'A' pushes for free (no kinetic, no consequence).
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
    [InlineData("heavy", 2)]   // 4 × ½
    [InlineData("buoyant", 8)] // 4 × 2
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
    public void AHeavyUnit_DoublesTheCollisionDice()
    {
        var battle = Pushing("Ac#", "heavy", 15, 3, 4, 5, 6);

        battle.Use('A', TestContent.Push, 'c');

        Assert.Equal(30 - (3 + 4 + 5 + 6 + 2), battle.UnitOf('c').Hp); // 2d6 → 4d6, + Might 2
    }
}
