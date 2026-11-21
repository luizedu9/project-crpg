namespace Crpg.Core.Magic;

/// <summary>A clamped resource value (mana, kinetic, thermal) — MAGIC_SPEC §3.</summary>
public readonly record struct ResourcePool(int Min, int Max, int Value)
{
    /// <summary>A pool starting at <paramref name="value"/> (clamped).</summary>
    public static ResourcePool Create(int min, int max, int value)
    {
        if (max < min)
        {
            throw new ArgumentException($"Pool max {max} is below min {min}.");
        }

        return new ResourcePool(min, max, Math.Clamp(value, min, max));
    }

    /// <summary>True when adding <paramref name="delta"/> stays inside the pool without clamping.</summary>
    public bool CanAdd(int delta) => Value + delta >= Min && Value + delta <= Max;

    /// <summary>The pool after adding <paramref name="delta"/>, clamped to [Min, Max].</summary>
    public ResourcePool Add(int delta) => this with { Value = Math.Clamp(Value + delta, Min, Max) };

    /// <summary>The pool with <paramref name="value"/>, clamped.</summary>
    public ResourcePool WithValue(int value) => this with { Value = Math.Clamp(value, Min, Max) };
}
