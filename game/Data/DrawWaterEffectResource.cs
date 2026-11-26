using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Draw Water (Rulebook §13): the clicked dry cell receives the water the cost took. No fields.</summary>
[GlobalClass]
public partial class DrawWaterEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new DrawWaterEffect();
}
