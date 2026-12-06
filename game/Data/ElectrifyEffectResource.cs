using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Electrify effect content (Rulebook §14): the area's cells, and the wet cells connected to them, shock a unit that
/// enters or starts its turn there.
/// </summary>
[GlobalClass]
public partial class ElectrifyEffectResource : SpellEffectResource
{
    /// <summary>Electric damage of a shock (<c>1d6</c>; no roll, no Might).</summary>
    [Export] public string Damage { get; set; } = "1d6";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        DiceExpression.TryParse(Damage, out var dice)
            ? new ElectrifyEffect(dice)
            : throw new InvalidOperationException($"Content error: {ResourcePath} needs valid Damage dice.");
}
