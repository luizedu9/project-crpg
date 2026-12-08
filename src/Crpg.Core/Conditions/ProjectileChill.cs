namespace Crpg.Core.Conditions;

/// <summary>
/// Frost Tip (Rulebook §12): the bearer's next ranged weapon attack (a physical projectile), on a Hit or Critical, applies
/// Chilled to its target. The condition ends when that shot is fired, whatever it rolls
/// (<c>Battle/Reactions.LoadShot</c>). The Heat comes with the cast, not the shot.
/// </summary>
public sealed record ProjectileChill : ConditionEffect;
