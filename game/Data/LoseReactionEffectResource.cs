using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Resonant Pulse's effect content (Rulebook §15): on a Hit the target loses its reaction until its next turn.</summary>
[GlobalClass]
public partial class LoseReactionEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new LoseReactionEffect();
}
