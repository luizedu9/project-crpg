namespace Crpg.Core.Abilities;

/// <summary>The d20 part of an attack: natural roll, total with bonus, and whether it hit / was critical (spec §3.7).</summary>
public sealed record AttackRoll(int NaturalRoll, int Total, bool Hit, bool Critical);
