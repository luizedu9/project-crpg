using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Arc Step effect content (Rulebook §14): the caster teleports to a free cell adjacent to the Charged target.</summary>
[GlobalClass]
public partial class ArcStepEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ArcStepEffect();
}
