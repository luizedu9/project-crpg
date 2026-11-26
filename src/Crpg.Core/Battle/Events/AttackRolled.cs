using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// An attack roll (Rulebook §2.2): natural d20, total with the ability's attack attribute, the current Defense it was
/// compared to, and the outcome tier (after any downgrade).
/// </summary>
public sealed record AttackRolled(
    UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetDefense, RollOutcome Outcome, Delivery Delivery)
    : IBattleEvent
{
    /// <summary>A Hit or a Critical.</summary>
    public bool Hit => Outcome >= RollOutcome.Hit;

    /// <summary>A Critical.</summary>
    public bool Critical => Outcome == RollOutcome.Critical;

    /// <summary>A Graze.</summary>
    public bool Graze => Outcome == RollOutcome.Graze;
}
