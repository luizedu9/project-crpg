using Crpg.Core.Battle.Events;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Collects the round-end thermal and kinetic changes (a Cryo Barrier's warming and the chill it gives its neighbours —
/// Rulebook §5.3, §12.4) per unit and floats one net result for each when the round is over: changes that cancel out on
/// the same unit show nothing. Decay happens at each unit's own turn end and floats no text.
/// </summary>
public sealed class RoundEndSummary
{
    private readonly Dictionary<UnitId, (int Thermal, int Kinetic)> _net = new();

    /// <summary>True for the causes that only happen at the end of a round.</summary>
    public static bool IsRoundEnd(ResourceChanged change) =>
        change.Cause == ResourceChangeCause.Ambient;

    /// <summary>Adds a round-end change to its unit's net.</summary>
    public void Add(ResourceChanged change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var (thermal, kinetic) = _net.GetValueOrDefault(change.Unit);
        _net[change.Unit] = change.Pool switch
        {
            PoolKind.Thermal => (thermal + change.Delta, kinetic),
            PoolKind.Kinetic => (thermal, kinetic + change.Delta),
            _ => (thermal, kinetic),
        };
    }

    /// <summary>
    /// Floats each unit's non-zero net ("−1 heat", "−2 kin" on the line above) over its view, skipping hidden views
    /// (defeated units, melted walls), then starts over.
    /// </summary>
    public void Flush(UnitViewRegistry units, FeedbackLayer feedback)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(feedback);
        foreach (var (id, (thermal, kinetic)) in _net)
        {
            var view = units.Get(id);
            if (!view.Visible)
            {
                continue;
            }

            if (thermal != 0)
            {
                feedback.ShowResource(view.GlobalPosition, $"{Sign(thermal)}{Math.Abs(thermal)} heat", PoolKind.Thermal, thermal);
            }

            if (kinetic != 0)
            {
                feedback.ShowResource(
                    view.GlobalPosition, $"{Sign(kinetic)}{Math.Abs(kinetic)} kin", PoolKind.Kinetic, kinetic, row: 1);
            }
        }

        _net.Clear();
    }

    private static string Sign(int value) => value < 0 ? "−" : "+";
}
