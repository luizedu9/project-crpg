namespace Crpg.Core.Magic;

/// <summary>
/// A spell that costs only <paramref name="Tokens"/> action tokens while <paramref name="When"/> holds (Crystallize: `◆`
/// on or next to ice, or Chilled; Rulebook §16); <c>Unit.TokenCost(ability, state)</c> reads it.
/// </summary>
public sealed record TokenDiscount(int Tokens, CostDiscount When);
