using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Weapon strike effect content (Sweep, Knockback, Rulebook §10): a blow with the caster's melee weapon on each unit hit.</summary>
[GlobalClass]
public partial class WeaponStrikeEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new WeaponStrikeEffect();
}
