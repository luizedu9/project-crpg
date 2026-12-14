using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Capacitor effect content (Rulebook §14): the caster gains a Capacitor stack for each charge its Draw took.</summary>
[GlobalClass]
public partial class CapacitorEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new CapacitorEffect();
}
