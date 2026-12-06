using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Chain Reaction (Rulebook §16): on a Hit each enemy in the area gains every chemical condition any enemy there had
/// before the cast. No fields.
/// </summary>
[GlobalClass]
public partial class ChainReactionEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ChainReactionEffect();
}
