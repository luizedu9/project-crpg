using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Mirage effect content (Rulebook §15): a reaction lowering an attack that would land on the caster one tier.</summary>
[GlobalClass]
public partial class MirageEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new MirageEffect();
}
