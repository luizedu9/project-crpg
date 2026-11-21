using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Units;

namespace Crpg.Game.UI;

/// <summary>One combat-log line per battle event. Uses the state only to look up names (definitions are immutable).</summary>
public static class CombatLogText
{
    /// <summary>The log line for <paramref name="battleEvent"/>, or null when it is not worth a line.</summary>
    public static string? Describe(IBattleEvent battleEvent, IReadOnlyBattleState state) => battleEvent switch
    {
        BattleStarted e => $"Initiative: {string.Join(", ", e.TurnOrder.Select(id => Name(state, id)))}",
        RoundStarted e => $"— Round {e.Round} —",
        TurnStarted e => $"{Name(state, e.Unit)}'s turn",
        UnitMoved e => $"{Name(state, e.Unit)} moves {e.CostSpent}",
        AbilityUsed e => $"{Name(state, e.User)} uses {AbilityName(state, e)}",
        AttackRolled e => $"  d20 {e.NaturalRoll} {Signed(e.Total - e.NaturalRoll)} = {e.Total} vs AC {e.TargetAc}: {Outcome(e)}",
        DamageDealt e => $"  {Name(state, e.Target)} takes {e.Amount} {e.Type.ToString().ToLowerInvariant()} ({e.HpAfter} HP left)",
        UnitDefeated e => $"{Name(state, e.Unit)} is defeated!",
        WeaponEquipped e => $"{Name(state, e.Unit)} equips {WeaponName(state, e.Unit, e.WeaponId)}",
        WeaponLost e => $"  {Name(state, e.Unit)}'s {WeaponName(state, e.Unit, e.WeaponId)} is gone",
        TurnEnded => null,
        BattleEnded e => e.Winner == Faction.Player ? "Victory!" : "Defeat…",
        _ => battleEvent.ToString(),
    };

    private static string Name(IReadOnlyBattleState state, UnitId id) => state.GetUnit(id).Definition.Name;

    private static string AbilityName(IReadOnlyBattleState state, AbilityUsed e) =>
        state.GetUnit(e.User).FindAbility(e.Ability)?.Name ?? e.Ability.Value;

    private static string WeaponName(IReadOnlyBattleState state, UnitId unit, string weaponId) =>
        state.GetUnit(unit).Definition.Weapons.FirstOrDefault(w => w.Id == weaponId)?.Name ?? weaponId;

    private static string Signed(int value) => value < 0 ? $"- {-value}" : $"+ {value}";

    private static string Outcome(AttackRolled e) => e switch
    {
        { Critical: true } => "CRITICAL HIT",
        { Hit: true } => "hit",
        _ => "miss",
    };
}
