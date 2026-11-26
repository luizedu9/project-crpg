using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Gust (Rulebook §13): the steam in the area blows away first. No fields.</summary>
[GlobalClass]
public partial class ClearSteamEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ClearSteamEffect();
}
