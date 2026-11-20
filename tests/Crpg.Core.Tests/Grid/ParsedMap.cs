using Crpg.Core.Grid;

namespace Crpg.Core.Tests.Grid;

/// <summary>A map built by <see cref="TestMap.Parse"/> plus the cells marked with letters.</summary>
public sealed record ParsedMap(GridMap Map, IReadOnlyDictionary<char, IReadOnlyList<GridPos>> Markers)
{
    /// <summary>The single cell marked with <paramref name="marker"/>.</summary>
    public GridPos At(char marker) => Markers[marker].Single();

    /// <summary>Every cell marked with <paramref name="marker"/> (empty if none).</summary>
    public IReadOnlyList<GridPos> All(char marker) => Markers.TryGetValue(marker, out var cells) ? cells : [];
}
