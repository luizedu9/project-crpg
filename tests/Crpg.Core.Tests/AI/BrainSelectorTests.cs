using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.AI;

/// <summary>Brain choice by primary ability.</summary>
public sealed class BrainSelectorTests
{
    /// <summary>The brain inside the consumable wrapper every acting brain gets (spec §3.11).</summary>
    private static IAiBrain Inner(IAiBrain brain) => Assert.IsType<ConsumableBrain>(brain).Inner;

    [Fact]
    public void Roster_GetsBrainFromFirstAbility()
    {
        var battle = TestBattle.Create(["FAGg"], new FixedDiceRoller(),
            ('F', TestContent.Fighter, Faction.Player), ('A', TestContent.Archer, Faction.Player),
            ('G', TestContent.Goblin, Faction.Enemy), ('g', TestContent.GoblinArcher, Faction.Enemy));

        Assert.IsType<MeleeBrain>(Inner(BrainSelector.For(battle.UnitOf('F'))));
        Assert.IsType<RangedBrain>(Inner(BrainSelector.For(battle.UnitOf('A'))));
        Assert.IsType<MeleeBrain>(Inner(BrainSelector.For(battle.UnitOf('G'))));
        Assert.IsType<RangedBrain>(Inner(BrainSelector.For(battle.UnitOf('g'))));
    }

    [Fact]
    public void UnitsWithoutWeaponsButWithOffensiveSpells_GetTheCasterBrain()
    {
        var battle = TestBattle.Create(["MTw"], new FixedDiceRoller(),
            ('M', TestContent.Mage(), Faction.Player), ('T', TestContent.GoblinThermalMage, Faction.Enemy),
            ('w', TestContent.Dummy(abilities: TestContent.Strike), Faction.Enemy));

        Assert.IsType<CasterBrain>(Inner(BrainSelector.For(battle.UnitOf('M'))));
        Assert.IsType<CasterBrain>(Inner(BrainSelector.For(battle.UnitOf('T'))));
        Assert.IsType<MeleeBrain>(Inner(BrainSelector.For(battle.UnitOf('w'))));
    }

    [Fact]
    public void UnitsWithNoAbilityAtAll_GetTheIdleBrain_WhichOnlyEndsTheTurn()
    {
        var bag = new UnitDefinition("dummy", "Training Dummy", 100, 10, 0, new Attributes(2, 2, 4, 0), [], []);
        var battle = TestBattle.Started(["d.F"], new FixedDiceRoller(20, 1),
            ('d', bag, Faction.Enemy), ('F', TestContent.Fighter, Faction.Player));

        var brain = BrainSelector.For(battle.UnitOf('d'));

        Assert.IsType<IdleBrain>(brain);
        Assert.Equal(new EndTurnCommand(TestBattle.Id('d')), brain.ChooseNext(new AiContext(battle.Engine)));
    }
}
