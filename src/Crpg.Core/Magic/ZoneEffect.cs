using Crpg.Core.Terrain;

namespace Crpg.Core.Magic;

/// <summary>
/// A zone over the spell's area for <paramref name="Rounds"/> round ends (Rulebook §4.9, §5.4): a gravity zone
/// (<see cref="AreaEffect.Lighten"/>, <see cref="AreaEffect.Press"/>, <see cref="AreaEffect.GravityWell"/>; Rulebook
/// §11). On its own it is a board effect (no roll); with a Gravity Well's draw, the well forms after the units slid.
/// </summary>
public sealed record ZoneEffect(AreaEffect Zone, int Rounds = 2) : SpellEffect;
