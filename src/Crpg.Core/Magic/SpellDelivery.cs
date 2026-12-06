using Crpg.Core.Abilities;

namespace Crpg.Core.Magic;

/// <summary>
/// Spell delivery (Rulebook §4.6): a spell is ranged if it can target beyond distance 1; cones, lines, <c>Self</c> and
/// <c>Self, radius</c> spells (range 0) are melee. It decides Blind, Levitated's +2, Jolt and Cryo Snap.
/// </summary>
public static class SpellDelivery
{
    /// <summary>The delivery of a spell with <paramref name="maxRange"/> and <paramref name="area"/>.</summary>
    public static Delivery For(int maxRange, SpellArea? area) =>
        maxRange > 1 && area is not (ConeArea or LineArea) ? Delivery.Ranged : Delivery.Melee;
}
