namespace Crpg.Core.Magic;

/// <summary>When a refill spell is cheaper, made easy by another school (Rulebook §16).</summary>
public enum CostDiscount
{
    /// <summary>Within 1 of a burning cell or of a Scorched or Overheated unit (the caster too): heat activates (Refine).</summary>
    NearHeat,

    /// <summary>On or next to ice, or Chilled: cold makes crystals form (Crystallize).</summary>
    NearCold,
}
