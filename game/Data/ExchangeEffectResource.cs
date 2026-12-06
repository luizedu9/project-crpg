using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Exchange (Rulebook §17): the option's condition moves from the units holding it in the area to the chosen
/// units. No fields.
/// </summary>
[GlobalClass]
public partial class ExchangeEffectResource : SpellEffectResource
{

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new ExchangeEffect();
}
