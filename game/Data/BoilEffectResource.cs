using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Boil (Rulebook §13): the clicked wet cell boils into steam. No fields.</summary>
[GlobalClass]
public partial class BoilEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new BoilEffect();
}
