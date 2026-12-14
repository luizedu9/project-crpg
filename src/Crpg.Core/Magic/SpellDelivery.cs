using Crpg.Core.Abilities;

namespace Crpg.Core.Magic;

/// <summary>
/// Spell delivery (Rulebook §4.6): a spell is ranged if it can target beyond distance 1; cones, lines, <c>Self</c> and
/// <c>Self, radius</c> spells (range 0) are melee, and so is Dash Strike (its blow lands from beside the target). It
/// decides Blind, Levitated's +2, Jolt and Cryo Snap.
/// </summary>
public static class SpellDelivery
{
    /// <summary>The delivery of a spell with <paramref name="maxRange"/>, <paramref name="area"/> and <paramref name="effects"/>.</summary>
    public static Delivery For(int maxRange, SpellArea? area, IEnumerable<SpellEffect>? effects = null) =>
        maxRange > 1 && area is not (ConeArea or LineArea or RayArea) && effects?.Any(e => e is DashEffect) != true
            ? Delivery.Ranged
            : Delivery.Melee;
}
