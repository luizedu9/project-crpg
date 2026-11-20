namespace Crpg.Core.Abilities;

/// <summary>Result of one attack roll (spec §3.7). <see cref="Damage"/> is 0 on a miss.</summary>
public sealed record AttackOutcome(int NaturalRoll, int Total, bool Hit, bool Critical, int Damage);
