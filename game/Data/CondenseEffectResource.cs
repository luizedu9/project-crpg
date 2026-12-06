using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Condense (Rulebook §13): every dry cell of the spell's area becomes wet. No fields.</summary>
[GlobalClass]
public partial class CondenseEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new CondenseEffect();
}
