using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Pure queries for highlights and previews (PROJECT_SPEC §5, §3.3).</summary>
public sealed class QueryTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    [Fact]
    public void Preview_ValidTarget_ShowsHitChanceAndDamageRange()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(finesse: 4), P), ('c', TestContent.Dummy(defense: 12), E));

        var preview = battle.Engine.PreviewAbility(Id('A'), TestContent.Bow.Id, new GridPos(2, 0));

        Assert.True(preview.IsValid);
        Assert.True(preview.HasLineOfSight);
        Assert.Equal(0.65, preview.HitChance, precision: 10); // d20 + Finesse 4 vs Defense 12
        Assert.Equal(1, preview.MinDamage);
        Assert.Equal(6, preview.MaxDamage);
    }

    [Fact]
    public void Preview_WithoutLineOfSight_IsInvalidWithReason()
    {
        var battle = Started(["A#c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        var preview = battle.Engine.PreviewAbility(Id('A'), TestContent.Bow.Id, new GridPos(2, 0));

        Assert.False(preview.IsValid);
        Assert.Equal(ValidationReason.NoLineOfSight, preview.Reason);
        Assert.False(preview.HasLineOfSight);
    }

    [Fact]
    public void Preview_AgreesWithValidate_AndChangesNothing()
    {
        var dice = new FixedDiceRoller(20, 1);
        var battle = Started(["A...", "..#.", "...c"], dice,
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        for (var x = 0; x < 4; x++)
        {
            for (var y = 0; y < 3; y++)
            {
                var cell = new GridPos(x, y);
                var preview = battle.Engine.PreviewAbility(Id('A'), TestContent.Bow.Id, cell);
                var validation = battle.Engine.Validate(new UseAbilityCommand(Id('A'), TestContent.Bow.Id, cell));
                Assert.Equal(validation.Reason, preview.Reason);
            }
        }

        Assert.Equal(3, battle.UnitOf('A').Resources.Tokens);
        Assert.Equal(0, dice.Remaining);
    }

    [Fact]
    public void GetAbilityRangeCells_UsesOctagonalRange()
    {
        var battle = Started(["....", ".A..", "...c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        var cells = battle.Engine.GetAbilityRangeCells(Id('A'), TestContent.Strike.Id);

        Assert.Equal(8, cells.Count);
    }

    [Fact]
    public void TargetingArea_SplitsRangeByLineOfSight_AndListsValidTargets()
    {
        var battle = Started(["A.#.c", ".....", "..d.."], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E), ('d', TestContent.Dummy(), E));

        var area = battle.Engine.GetTargetingArea(Id('A'), TestContent.Bow.Id);

        Assert.Contains(new GridPos(4, 0), area.BlockedCells);
        Assert.Contains(new GridPos(2, 2), area.VisibleCells);
        Assert.Empty(area.VisibleCells.Intersect(area.BlockedCells));
        Assert.Equal(new[] { new GridPos(2, 2) }, area.ValidTargets);
    }

    [Fact]
    public void TargetingArea_NoTokensLeft_HasNoValidTargets()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 1, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));
        battle.Use('A', TestContent.Strike, 'c'); // 1 token
        battle.Use('A', TestContent.Strike, 'c'); // the second costs 2

        var area = battle.Engine.GetTargetingArea(Id('A'), TestContent.Strike.Id);

        Assert.Empty(area.ValidTargets);
        Assert.Contains(new GridPos(1, 0), area.VisibleCells);
    }

    [Fact]
    public void Queries_UnknownUnitOrAbility_Throws()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        Assert.Throws<KeyNotFoundException>(() => battle.Engine.GetReachable(Id('Z')));
        Assert.Throws<ArgumentException>(() => battle.Engine.GetAbilityRangeCells(Id('A'), TestContent.Spear.Id));
    }
}
