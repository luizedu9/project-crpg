using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Alkahest (Rulebook §16): on a Hit the target loses every beneficial condition. No fields.</summary>
[GlobalClass]
public partial class RemoveBeneficialEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new RemoveBeneficialEffect();
}
