using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// A heating effect on the target (Rulebook §9.6): Fire spells, Kindle, Thermite Arrows' on-hit effect. No settings.
/// </summary>
[GlobalClass]
public partial class HeatingEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new HeatingEffect();
}
