using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Condense (MAGIC_SPEC §7.30): the clicked dry cell becomes wet. No fields.</summary>
[GlobalClass]
public partial class CondenseEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new CondenseEffect();
}
