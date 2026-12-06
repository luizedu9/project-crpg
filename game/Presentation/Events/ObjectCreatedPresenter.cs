using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;

namespace Crpg.Game.Presentation.Events;

/// <summary>Spawns the view of a newly raised object (Solidify's Stone Wall, Rulebook §17) on its cells.</summary>
public sealed class ObjectCreatedPresenter(BoardView board, IReadOnlyBattleState state) : IEventPresenter<ObjectCreated>
{
    /// <inheritdoc />
    public Task PresentAsync(ObjectCreated battleEvent)
    {
        var contentId = state.GetUnit(battleEvent.Unit).Definition.Id;
        board.SpawnObject(battleEvent.Unit, contentId, battleEvent.Name, battleEvent.Cells, battleEvent.Hp);
        return Task.CompletedTask;
    }
}
