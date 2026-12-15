using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Magic;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Spell costs, consumables and Heat gains float text such as "−2 Heat", "+3 Heat" or "−4 kin" (PROJECT_SPEC §5); kinetic
/// from walking and the resets after combat float nothing (the HUD bars show the numbers). Every Heat change also sets
/// the unit's Heat look (<see cref="HeatStage"/>, PROJECT_SPEC §6).
/// </summary>
public sealed class ResourceChangedPresenter(UnitViewRegistry units, FeedbackLayer feedback, IReadOnlyBattleState state)
    : IEventPresenter<ResourceChanged>
{
    /// <inheritdoc />
    public Task PresentAsync(ResourceChanged battleEvent)
    {
        if (battleEvent.Pool == PoolKind.Heat && units.Find(battleEvent.Unit) is { } heated)
        {
            heated.Visual.SetHeat(HeatStages.Of(battleEvent.After, state.GetUnit(battleEvent.Unit).Heat.Max));
        }

        if (battleEvent.Cause is ResourceChangeCause.Cost or ResourceChangeCause.Item
            || (battleEvent.Cause == ResourceChangeCause.Gain && battleEvent.Pool is not (PoolKind.Kinetic or PoolKind.Mana)))
        {
            var view = units.Get(battleEvent.Unit);
            feedback.ShowResource(view.GlobalPosition, Text(battleEvent), battleEvent.Pool, battleEvent.Delta);
        }

        return Task.CompletedTask;
    }

    private static string Text(ResourceChanged e)
    {
        var sign = e.Delta < 0 ? "−" : "+";
        var amount = Math.Abs(e.Delta);
        return e.Pool switch
        {
            PoolKind.Heat => $"{sign}{amount} Heat",
            PoolKind.Kinetic => $"{sign}{amount} kin",
            PoolKind.Catalyst or PoolKind.Solvent or PoolKind.Precipitate => $"{sign}{amount} {e.Pool}",
            _ => $"{sign}{amount} mana",
        };
    }
}
