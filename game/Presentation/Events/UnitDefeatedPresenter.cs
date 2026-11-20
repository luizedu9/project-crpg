using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>Plays the defeated unit's death.</summary>
public sealed class UnitDefeatedPresenter(UnitViewRegistry units) : IEventPresenter<UnitDefeated>
{
    /// <inheritdoc />
    public Task PresentAsync(UnitDefeated battleEvent) => units.Get(battleEvent.Unit).Visual.PlayDeathAsync();
}
