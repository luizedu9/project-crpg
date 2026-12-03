using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.AI;

/// <summary>Brain choice by primary ability.</summary>
public sealed class BrainSelectorTests
{
    /// <summary>
    /// The brain inside the consumable wrapper every acting brain gets, and the aid wrapper around it for heroes
    /// (PROJECT_SPEC §4.8).
    /// </summary>
    internal static IAiBrain Inner(IAiBrain brain) =>
        Assert.IsType<ConsumableBrain>(brain is AidBrain aid ? aid.Inner : brain).Inner;

    [Fact]
    public void Heroes_HelpDownedAlliesFirst_EnemiesDont()
    {
        var battle = TestBattle.Create(["FG"], new FixedDiceRoller(),
            ('F', TestContent.Vanguard, Faction.Player), ('G', TestContent.AshKinMarauder, Faction.Enemy));

        Assert.IsType<AidBrain>(BrainSelector.For(battle.UnitOf('F')));
        Assert.IsType<ConsumableBrain>(BrainSelector.For(battle.UnitOf('G')));
    }

    [Fact]
    public void Roster_GetsBrainFromFirstAbility()
    {
        var battle = TestBattle.Create(["FAGg"], new FixedDiceRoller(),
            ('F', TestContent.Vanguard, Faction.Player), ('A', TestContent.Emberwarden, Faction.Player),
            ('G', TestContent.AshKinMarauder, Faction.Enemy), ('g', TestContent.AshKinSkirmisher, Faction.Enemy));

        Assert.IsType<MeleeBrain>(Inner(BrainSelector.For(battle.UnitOf('F'))));
        Assert.IsType<RangedBrain>(Inner(BrainSelector.For(battle.UnitOf('A'))));
        Assert.IsType<MeleeBrain>(Inner(BrainSelector.For(battle.UnitOf('G'))));
        Assert.IsType<RangedBrain>(Inner(BrainSelector.For(battle.UnitOf('g'))));
    }

    [Fact]
    public void UnitsWithoutWeaponsButWithOffensiveSpells_GetTheCasterBrain()
    {
        var battle = TestBattle.Create(["MTw"], new FixedDiceRoller(),
            ('M', TestContent.Arcwright(), Faction.Player), ('T', TestContent.AshKinPyromancer, Faction.Enemy),
            ('w', TestContent.Dummy(abilities: TestContent.Strike), Faction.Enemy));

        Assert.IsType<CasterBrain>(Inner(BrainSelector.For(battle.UnitOf('M'))));
        Assert.IsType<CasterBrain>(Inner(BrainSelector.For(battle.UnitOf('T'))));
        Assert.IsType<MeleeBrain>(Inner(BrainSelector.For(battle.UnitOf('w'))));
    }

    [Fact]
    public void UnitsWithNoAbilityAtAll_GetTheIdleBrain_WhichOnlyEndsTheTurn()
    {
        var bag = new UnitDefinition("dummy", "Training Construct", 100, 10, 0, new Attributes(2, 2, 4, 0), [], []);
        var battle = TestBattle.Started(["d.F"], new FixedDiceRoller(20, 1),
            ('d', bag, Faction.Enemy), ('F', TestContent.Vanguard, Faction.Player));

        var brain = BrainSelector.For(battle.UnitOf('d'));

        Assert.IsType<IdleBrain>(brain);
        Assert.Equal(new EndTurnCommand(TestBattle.Id('d')), brain.ChooseNext(new AiContext(battle.Engine)));
    }
}
