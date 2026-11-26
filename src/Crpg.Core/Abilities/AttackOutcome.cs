namespace Crpg.Core.Abilities;

/// <summary>Result of one attack (Rulebook §2.2). <see cref="Damage"/> is 0 on a miss and halved on a graze.</summary>
public sealed record AttackOutcome(int NaturalRoll, int Total, RollOutcome Outcome, int Damage);
