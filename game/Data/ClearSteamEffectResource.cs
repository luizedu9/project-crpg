using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Gust (Rulebook §13): the steam and smoke in the area blow away first. No fields.</summary>
[GlobalClass]
public partial class ClearSteamEffectResource : SpellEffectResource
{
    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ClearSteamEffect();
}
