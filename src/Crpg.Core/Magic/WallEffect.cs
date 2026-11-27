namespace Crpg.Core.Magic;

/// <summary>
/// Raises a wall object on the target side of the caster (Cryo Barrier, Rulebook §12.4; Stone Wall, §16): the clicked
/// straight neighbour and the two cells beside it (<see cref="WallShape"/>), skipping cells that aren't free — or, with
/// <see cref="OneCell"/>, just the clicked empty cell (Stone Pillar). The wall is one neutral object with
/// <paramref name="MaxHp"/>, starting at <paramref name="StartThermal"/>; it warms by <paramref name="ThermalPerRound"/>
/// at every round's end and melts at <paramref name="MeltThermal"/> (null: never — stone).
/// </summary>
/// <param name="Id">Content id of the object (unit ids become <c>{Id}_1</c>, <c>{Id}_2</c>, …).</param>
/// <param name="Name">UI name, e.g. <c>Cryo Barrier</c>.</param>
/// <param name="MaxHp">Hit points; damage breaks it at 0.</param>
/// <param name="StartThermal">Its thermal when raised (−4).</param>
/// <param name="MeltThermal">At this thermal or above it melts (0); null = it never melts (stone).</param>
/// <param name="ThermalPerRound">Warming at every round's end (+1).</param>
public sealed record WallEffect(
    string Id, string Name, int MaxHp, int StartThermal, int? MeltThermal, int ThermalPerRound) : SpellEffect
{
    /// <summary>A one-cell object on the clicked empty cell (Stone Pillar) instead of a 3-cell line.</summary>
    public bool OneCell { get; init; }

    /// <summary>The ground its cells become when destroyed or melted (Rulebook §4.8): water for a Cryo Barrier.</summary>
    public Terrain.GroundState? Leaves { get; init; } = Terrain.GroundState.Water;

    /// <summary>It stays after the combat (stone); a Cryo Barrier doesn't (Rulebook §18).</summary>
    public bool LastsAfterCombat { get; init; }
}
