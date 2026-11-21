using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>Runs AI brains for the active unit's whole turn, the way the Godot controller does.</summary>
public static class AiDriver
{
    private const int MaxCommandsPerTurn = 50;

    /// <summary>
    /// Asks <paramref name="brainFor"/>'s brain for commands until the turn passes or the battle ends; every command
    /// must be accepted. <paramref name="afterEachCommand"/> runs after each one.
    /// </summary>
    public static IReadOnlyList<IBattleEvent> PlayTurn(BattleEngine engine, Func<Unit, IAiBrain> brainFor, Action afterEachCommand)
    {
        var events = new List<IBattleEvent>();
        var unit = engine.State.ActiveUnit;
        var context = new AiContext(engine);
        for (var i = 0; engine.State.Phase == BattlePhase.InProgress && engine.State.ActiveUnit == unit; i++)
        {
            Assert.True(i < MaxCommandsPerTurn, $"{unit} issued more than {MaxCommandsPerTurn} commands in one turn.");
            var command = brainFor(context.Self).ChooseNext(context);
            var result = engine.Execute(command);
            Assert.True(result.IsAccepted, $"{command} was rejected: {result.Reason}");
            events.AddRange(result.Events);
            afterEachCommand();
        }

        return events;
    }
}
