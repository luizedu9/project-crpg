using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Drop effect content (Rulebook §11): the target holding <see cref="Condition"/> falls; the fall's dice (more against a
/// Slow unit) and the shockwave's on the enemies beside the landing.
/// </summary>
[GlobalClass]
public partial class DropEffectResource : SpellEffectResource
{
    /// <summary>Fall damage (<c>3d6</c>; + Might).</summary>
    [Export] public string Damage { get; set; } = "3d6";

    /// <summary>Fall damage while the target holds <see cref="SlowCondition"/> (<c>5d6</c>; + Might).</summary>
    [Export] public string SlowDamage { get; set; } = "5d6";

    /// <summary>The condition a unit must hold to fall, and loses (<c>levitated</c>).</summary>
    [Export] public string Condition { get; set; } = "levitated";

    /// <summary>The condition that raises the fall damage (<c>slow</c>).</summary>
    [Export] public string SlowCondition { get; set; } = "slow";

    /// <summary>Shockwave damage to each enemy within <see cref="Radius"/> of the landing (<c>1d6</c>; no Might), rolled against.</summary>
    [Export] public string Shockwave { get; set; } = "1d6";

    /// <summary>The shockwave's reach around the landing cell (1).</summary>
    [Export] public int Radius { get; set; } = 1;

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Radius >= 0 && SlowCondition.Length > 0 && Condition.Length > 0
        && DiceExpression.TryParse(Damage, out var fall)
        && DiceExpression.TryParse(SlowDamage, out var slow) && DiceExpression.TryParse(Shockwave, out var shock)
            ? new DropEffect(fall, slow, shock, SlowCondition, Radius, Condition)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs valid fall, slow and shockwave dice, a slow condition, a " +
                "condition, and a radius of 0 or more.");
}
