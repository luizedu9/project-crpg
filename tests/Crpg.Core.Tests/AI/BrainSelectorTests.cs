using Crpg.Core.AI;
using Crpg.Core.Dice;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.AI;

/// <summary>Brain choice by primary ability.</summary>
public sealed class BrainSelectorTests
{
    [Fact]
    public void Roster_GetsBrainFromFirstAbility()
    {
        var battle = TestBattle.Create(["FAGg"], new FixedDiceRoller(),
            ('F', TestContent.Fighter, Faction.Player), ('A', TestContent.Archer, Faction.Player),
            ('G', TestContent.Goblin, Faction.Enemy), ('g', TestContent.GoblinArcher, Faction.Enemy));

        Assert.IsType<MeleeBrain>(BrainSelector.For(battle.UnitOf('F')));
        Assert.IsType<RangedBrain>(BrainSelector.For(battle.UnitOf('A')));
        Assert.IsType<MeleeBrain>(BrainSelector.For(battle.UnitOf('G')));
        Assert.IsType<RangedBrain>(BrainSelector.For(battle.UnitOf('g')));
    }
}
