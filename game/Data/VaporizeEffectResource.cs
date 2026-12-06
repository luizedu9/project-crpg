using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Vaporize (Rulebook §13): the area's wet and icy cells boil; only the units on them are scalded. No fields.</summary>
[GlobalClass]
public partial class VaporizeEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new VaporizeEffect();
}
