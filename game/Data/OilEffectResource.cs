using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Oil effect content (Oil Slick, Rulebook §16): the spell's area becomes oiled. No fields.</summary>
[GlobalClass]
public partial class OilEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new OilEffect();
}
