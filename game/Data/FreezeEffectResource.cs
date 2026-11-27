using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Freeze (Rulebook §13): the area's wet cells become ice; only the units on them are resolved. No fields.</summary>
[GlobalClass]
public partial class FreezeEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new FreezeEffect();
}
