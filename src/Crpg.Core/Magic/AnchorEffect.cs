namespace Crpg.Core.Magic;

/// <summary>
/// Anchor (Rulebook §11): when the caster or an ally in range (adjacent) is about to be moved by another unit's forced
/// movement (a shove, pull or slide; not one's own recoil or bounce, nor Repel's slide), the movement doesn't happen — no
/// cells, no collision, and no damage that needs the move (Gravity Well).
/// </summary>
public sealed record AnchorEffect : ReactionEffect;
