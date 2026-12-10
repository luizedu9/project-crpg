using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Dilation's effect content (Rulebook §11): on a Hit the target's place in the initiative moves to the end, if it hasn't
/// acted this round.
/// </summary>
[GlobalClass]
public partial class DelayTurnEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new DelayTurnEffect();
}
