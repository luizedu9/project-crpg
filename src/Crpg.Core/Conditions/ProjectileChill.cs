namespace Crpg.Core.Conditions;

/// <summary>
/// Frost Tip (Rulebook §12): the bearer's next physical projectile, on a Hit, gives its target a chilling effect and the
/// bearer <paramref name="HeatOnHit"/> Heat; on a Graze only <paramref name="HeatOnGraze"/> Heat. The condition ends when
/// that shot is fired, whatever it rolls (<c>Battle/Reactions.LoadShot</c>).
/// </summary>
public sealed record ProjectileChill(int HeatOnHit, int HeatOnGraze) : ConditionEffect;
