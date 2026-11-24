using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Quench (MAGIC_SPEC §7.31, reaction): a heating spell effect on you or an ally in range is cancelled; it becomes Wet. No fields.</summary>
[GlobalClass]
public partial class QuenchEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new QuenchEffect();
}
