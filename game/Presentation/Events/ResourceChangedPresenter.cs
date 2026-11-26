using Crpg.Core.Battle.Events;
using Crpg.Core.Magic;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Thermal changes update the unit's tint; spell costs, transfers and consumables float text such as "−2 heat" or "−4 kin"
/// (PROJECT_SPEC §5). Walking gains and end-of-turn decay only update the tint (the HUD bars show the numbers); round-end
/// changes (a Cryo Barrier's warming and chill) update the tint and go to <paramref name="roundEnd"/>, which floats one net result per
/// unit when the round is over.
/// </summary>
public sealed class ResourceChangedPresenter(
    UnitViewRegistry units, FeedbackLayer feedback, MagicRules magic, RoundEndSummary roundEnd)
    : IEventPresenter<ResourceChanged>
{
    /// <inheritdoc />
    public Task PresentAsync(ResourceChanged battleEvent)
    {
        var view = units.Get(battleEvent.Unit);
        if (battleEvent.Pool == PoolKind.Thermal)
        {
            var limit = battleEvent.After < 0 ? -magic.ThermalMin : magic.ThermalMax;
            view.Visual.SetTemperature(limit == 0 ? 0 : (float)battleEvent.After / limit);
        }

        if (RoundEndSummary.IsRoundEnd(battleEvent))
        {
            roundEnd.Add(battleEvent);
        }
        else if (battleEvent.Cause is ResourceChangeCause.Cost or ResourceChangeCause.Transfer
            or ResourceChangeCause.Consequence or ResourceChangeCause.Item)
        {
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
            PoolKind.Thermal => $"{sign}{amount} heat",
            PoolKind.Kinetic => $"{sign}{amount} kin",
            _ => $"{sign}{amount} mana",
        };
    }
}
