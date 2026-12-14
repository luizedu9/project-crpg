using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Jolt effect content (Rulebook §14): an enemy walking into the reactor's melee reach is rolled against; a Hit deals
/// Electric damage and makes it Charged.
/// </summary>
[GlobalClass]
public partial class JoltEffectResource : SpellEffectResource
{
    /// <summary>Electric damage to the attacker (<c>1d4</c>; + the reactor's Might).</summary>
    [Export] public string Damage { get; set; } = "1d4";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        DiceExpression.TryParse(Damage, out var dice)
            ? new JoltEffect(dice)
            : throw new InvalidOperationException($"Content error: {ResourcePath} needs valid Damage dice.");
}
