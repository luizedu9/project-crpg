using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.AI;

/// <summary>The AI party's exploration walk (EXPLORATION_SPEC §2).</summary>
public sealed class ExplorationBrainTests
{
    [Fact]
    public void ChooseNext_LeadsTowardTheNearestEnemy_UntilACombatStarts()
    {
        var parsed = TestMap.Parse("A..................", "...................", "..................g");
        var engine = new BattleEngine(
            new BattleSetup(
                parsed.Map,
                [
                    new UnitPlacement(new UnitId("A"), TestContent.Dummy(), Faction.Player, parsed.At('A')),
                    new UnitPlacement(new UnitId("g"), TestContent.Dummy(), Faction.Enemy, parsed.At('g'), Facing.West),
                ],
                Mode: BattleMode.Exploration),
            new FixedDiceRoller(10, 10),
            TestBattle.AlwaysReact);
        engine.Start();

        var command = ExplorationBrain.ChooseNext(engine);

        Assert.NotNull(command);
        var result = engine.Execute(command);
        Assert.True(result.IsAccepted);
        Assert.Contains(result.Events, e => e is CombatStarted);
        Assert.Null(ExplorationBrain.ChooseNext(engine)); // in combat now
    }
}
