using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Drop effect content (Rulebook §11): the units holding <see cref="Condition"/> within <see cref="Reach"/> that fall
/// (the spell chooses its units), the fall's dice (more against a Heavy unit) and the shockwave's on the enemies beside
/// each landing.
/// </summary>
[GlobalClass]
public partial class DropEffectResource : SpellEffectResource
{
    /// <summary>Fall damage (<c>3d6</c>; + Might).</summary>
    [Export] public string Damage { get; set; } = "3d6";

    /// <summary>Fall damage while the target holds <see cref="HeavyCondition"/> (<c>5d6</c>; + Might).</summary>
    [Export] public string HeavyDamage { get; set; } = "5d6";

    /// <summary>The condition a unit must hold to fall, and loses (<c>levitated</c>).</summary>
    [Export] public string Condition { get; set; } = "levitated";

    /// <summary>How far from the caster the falling units may be (8).</summary>
    [Export] public int Reach { get; set; } = 8;

    /// <summary>The condition that raises the fall damage (<c>heavy</c>).</summary>
    [Export] public string HeavyCondition { get; set; } = "heavy";

    /// <summary>Shockwave damage to each enemy within <see cref="Radius"/> of the landing (<c>1d6</c>; no Might), rolled against.</summary>
    [Export] public string Shockwave { get; set; } = "1d6";

    /// <summary>The shockwave's reach around the landing cell (1).</summary>
    [Export] public int Radius { get; set; } = 1;

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Radius >= 0 && Reach >= 1 && HeavyCondition.Length > 0 && Condition.Length > 0
        && DiceExpression.TryParse(Damage, out var fall)
        && DiceExpression.TryParse(HeavyDamage, out var heavy) && DiceExpression.TryParse(Shockwave, out var shock)
            ? new DropEffect(fall, heavy, shock, HeavyCondition, Radius, Condition, Reach)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs valid fall, heavy and shockwave dice, a heavy condition, a " +
                "condition, a radius of 0 or more and a reach of 1 or more.");
}
