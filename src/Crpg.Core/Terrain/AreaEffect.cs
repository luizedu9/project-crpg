namespace Crpg.Core.Terrain;

/// <summary>Effects that fill cells without being ground (Rulebook §4.1, §4.9).</summary>
public enum AreaEffect
{
    /// <summary>Blocks ranged lines passing through; units inside are Blind.</summary>
    Steam,

    /// <summary>Blocks all sight through it; no Blind.</summary>
    Smoke,

    /// <summary>Shroud's darkness: units outside can't target units inside at range.</summary>
    Darkness,
}
