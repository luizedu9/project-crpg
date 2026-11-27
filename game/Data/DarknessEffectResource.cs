using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Darkness effect content (Shroud, Rulebook §15): darkness fills the spell's area.</summary>
[GlobalClass]
public partial class DarknessEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new DarknessEffect();
}
