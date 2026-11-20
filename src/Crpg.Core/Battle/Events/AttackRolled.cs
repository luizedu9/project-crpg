using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>An attack roll: natural d20, total with bonus, the AC it was compared to, and the result.</summary>
public sealed record AttackRolled(
    UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetAc, bool Hit, bool Critical) : IBattleEvent;
