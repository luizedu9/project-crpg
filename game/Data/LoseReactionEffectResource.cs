using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Tremor's effect content (Rulebook §16): on a Hit the target loses its reaction until its next turn.</summary>
[GlobalClass]
public partial class LoseReactionEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new LoseReactionEffect();
}
