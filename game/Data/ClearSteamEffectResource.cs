using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Gust (MAGIC_SPEC §7.30): the steam in the area blows away first. No fields.</summary>
[GlobalClass]
public partial class ClearSteamEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ClearSteamEffect();
}
