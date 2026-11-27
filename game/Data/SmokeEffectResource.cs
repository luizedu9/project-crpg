using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Smoke effect content (Smoke Pot, Rulebook §17): smoke fills the spell's area. No fields.</summary>
[GlobalClass]
public partial class SmokeEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new SmokeEffect();
}
