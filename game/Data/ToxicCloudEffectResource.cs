using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Toxic Cloud effect content (Rulebook §16, §4.9): a Toxic Cloud fills the spell's area. No fields.</summary>
[GlobalClass]
public partial class ToxicCloudEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ToxicCloudEffect();
}
