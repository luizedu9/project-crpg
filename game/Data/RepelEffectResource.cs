using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Repel effect content (Rulebook §14): a Charged reactor about to be attacked in melee slides the attacker away; a Charged
/// attacker also takes the damage.
/// </summary>
[GlobalClass]
public partial class RepelEffectResource : SpellEffectResource
{
    /// <summary>Cells the attacker slides away (2).</summary>
    [Export] public int Cells { get; set; } = 2;

    /// <summary>Damage to a Charged attacker (<c>1d4</c>; + the reactor's Might).</summary>
    [Export] public string Damage { get; set; } = "1d4";

    /// <summary>The condition the reactor needs and spends, and that a Charged attacker loses (<c>charged</c>).</summary>
    [Export] public string ConditionId { get; set; } = "charged";

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && ConditionId.Length > 0 && DiceExpression.TryParse(Damage, out var dice)
            ? new RepelEffect(Cells, dice, ConditionId)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Cells, a ConditionId and valid Damage dice.");
}
