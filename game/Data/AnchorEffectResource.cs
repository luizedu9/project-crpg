using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Anchor effect content (Rulebook §11): a reaction that stops a shove, pull or slide on the caster or an adjacent ally.</summary>
[GlobalClass]
public partial class AnchorEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new AnchorEffect();
}
