using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Magic;
using Crpg.Game.Presentation.Board;

namespace Crpg.Game.Presentation.Events;

/// <summary>Spawns the view of a newly raised ambient object (an Ice Wall, MAGIC_SPEC §7.5) on its cells.</summary>
public sealed class ObjectCreatedPresenter(BoardView board, IReadOnlyBattleState state, MagicRules magic)
    : IEventPresenter<ObjectCreated>
{
    /// <inheritdoc />
    public Task PresentAsync(ObjectCreated battleEvent)
    {
        var contentId = state.GetUnit(battleEvent.Unit).Definition.Id;
        var limit = battleEvent.Thermal < 0 ? -magic.ThermalMin : magic.ThermalMax;
        var heat = limit == 0 ? 0 : (float)battleEvent.Thermal / limit;
        board.SpawnObject(battleEvent.Unit, contentId, battleEvent.Name, battleEvent.Cells, battleEvent.Hp, heat);
        return Task.CompletedTask;
    }
}
