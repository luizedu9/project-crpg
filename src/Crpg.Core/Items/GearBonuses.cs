namespace Crpg.Core.Items;

/// <summary>
/// What worn gear changes while equipped (Rulebook §8.8, §8.9); the inventory sums every equipped piece's
/// (<see cref="Inventory.Gear"/>). All 0 = nothing.
/// </summary>
public sealed record GearBonuses
{
    /// <summary>Nothing changed.</summary>
    public static readonly GearBonuses None = new();

    /// <summary>Added to Defense (armor in the Chest, a shield in the Left Hand; Rulebook §8.8).</summary>
    public int Defense { get; init; }

    /// <summary>Added to Stride (heavy gear: −1; Rulebook §8.8); Stride never goes below 0.</summary>
    public int Stride { get; init; }

    /// <summary>Added to the kinetic a long Stride action gives (Momentum Greaves +1; Rulebook §9.4, §8.9).</summary>
    public int KineticPerStride { get; init; }

    /// <summary>Added to the Thermal limit (Salamander Torc +2; Rulebook §9.5, §8.9).</summary>
    public int ThermalLimit { get; init; }

    /// <summary>Added to a lightning jump's range (Conductor's Circlet +1; Rulebook §14, §8.9).</summary>
    public int JumpRange { get; init; }

    /// <summary>Taken off every stone cost, minimum 1 stone (Mason's Gauntlets 1; Rulebook §16, §8.9).</summary>
    public int StoneDiscount { get; init; }

    /// <summary>Both bonuses added together.</summary>
    public static GearBonuses operator +(GearBonuses a, GearBonuses b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return new GearBonuses
        {
            Defense = a.Defense + b.Defense,
            Stride = a.Stride + b.Stride,
            KineticPerStride = a.KineticPerStride + b.KineticPerStride,
            ThermalLimit = a.ThermalLimit + b.ThermalLimit,
            JumpRange = a.JumpRange + b.JumpRange,
            StoneDiscount = a.StoneDiscount + b.StoneDiscount,
        };
    }

    /// <summary>Same as <c>+</c>.</summary>
    public static GearBonuses Add(GearBonuses a, GearBonuses b) => a + b;
}
