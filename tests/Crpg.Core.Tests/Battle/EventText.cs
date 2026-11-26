using Crpg.Core.Battle.Events;

namespace Crpg.Core.Tests.Battle;

/// <summary>Value-based text for events (records holding lists print the list type, not its contents).</summary>
public static class EventText
{
    /// <summary>A stable description of <paramref name="e"/> including list contents.</summary>
    public static string Describe(IBattleEvent e) => e switch
    {
        BattleStarted s => $"BattleStarted [{string.Join(", ", s.TurnOrder)}]",
        InitiativeRolling r => $"InitiativeRolling [{string.Join(", ", r.Rollers)}]",
        UnitMoved m => $"UnitMoved {m.Unit} [{string.Join(" ", m.Path)}] cost {m.CostSpent}",
        ObjectCreated o => $"ObjectCreated {o.Unit} {o.Name} [{string.Join(" ", o.Cells)}] hp {o.Hp} thermal {o.Thermal}",
        DiceRolled d => DescribeRoll(d),
        UnitPushed p => $"UnitPushed {p.Unit} [{string.Join(" ", p.Path)}] early {p.StoppedEarly} by {p.BlockedBy?.ToString() ?? "-"}",
        _ => e.ToString() ?? e.GetType().Name,
    };

    /// <summary><c>DiceRolled A → c Attack [d20 10] +4 = 14 vs 12 hit</c>; <c>DiceRolled A Healing [d4 1, d4 2] +2 = 5</c>.</summary>
    private static string DescribeRoll(DiceRolled d)
    {
        var who = d.Target is { } target ? $"{d.Roller} → {target}" : d.Roller.ToString();
        var dice = string.Join(", ", d.Dice.Select(r => $"d{r.Sides} {r.Value}"));
        var modifier = d.Modifier < 0 ? $"{d.Modifier}" : $"+{d.Modifier}";
        var check = d.Check is { } c ? $" vs {c.TargetNumber} {(c.Critical ? "critical" : c.Success ? "hit" : c.Graze ? "graze" : "miss")}" : "";
        var type = d.DamageType is { } t ? $" {t}" : "";
        return $"DiceRolled {who} {d.Purpose} [{dice}] {modifier} = {d.Total}{check}{type}";
    }
}
