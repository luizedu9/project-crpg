using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>A chilling effect on the target (Rulebook §9.6): Ice spells. No settings.</summary>
[GlobalClass]
public partial class ChillingEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ChillingEffect();
}
