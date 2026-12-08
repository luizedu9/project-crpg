using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Zone effect content (Rulebook §4.9, §11, §13): the zone the spell leaves over its area and its round ends — Lighten
/// (<c>Lighten</c>), Press (<c>Press</c>), Gravity Well (<c>GravityWell</c>, with its draw effect), Cyclone
/// (<c>Cyclone</c>, with its draw effect), Heat Wave (<c>HeatWave</c>), Tempest (<c>Tempest</c>).
/// </summary>
[GlobalClass]
public partial class ZoneEffectResource : SpellEffectResource
{
    /// <summary>The zone (a gravity or weather zone).</summary>
    [Export] public AreaEffect Zone { get; set; } = AreaEffect.Lighten;

    /// <summary>Round ends it lasts (2).</summary>
    [Export] public int Rounds { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Rounds >= 1
            ? new ZoneEffect(Zone, Rounds)
            : throw new InvalidOperationException($"Content error: {ResourcePath} needs at least one round.");
}
