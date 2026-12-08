using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Wind (Rulebook §13): its gust blows every airborne effect (clouds, weather zones) out of the spell's area.</summary>
[GlobalClass]
public partial class WindEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new WindEffect();
}
