using Crpg.Core.Battle.Events;

namespace Crpg.Core.Tests.Battle;

/// <summary>Value-based text for events (records holding lists print the list type, not its contents).</summary>
public static class EventText
{
    /// <summary>A stable description of <paramref name="e"/> including list contents.</summary>
    public static string Describe(IBattleEvent e) => e switch
    {
        BattleStarted s => $"BattleStarted [{string.Join(", ", s.TurnOrder)}]",
        UnitMoved m => $"UnitMoved {m.Unit} [{string.Join(" ", m.Path)}] cost {m.CostSpent}",
        ObjectCreated o => $"ObjectCreated {o.Unit} {o.Name} [{string.Join(" ", o.Cells)}] hp {o.Hp} thermal {o.Thermal}",
        UnitPushed p => $"UnitPushed {p.Unit} [{string.Join(" ", p.Path)}] early {p.StoppedEarly} by {p.BlockedBy?.ToString() ?? "-"}",
        _ => e.ToString() ?? e.GetType().Name,
    };
}
