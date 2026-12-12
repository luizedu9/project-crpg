using Crpg.Core.Abilities;
using Crpg.Core.Dice;

namespace Crpg.Core.Conditions;

/// <summary>
/// Radiated (Rulebook §7): at the end of its bearer's next turn it goes off — the bearer takes <paramref name="Damage"/> +
/// the Might of the unit that gave it (<c>ActiveCondition.SourceMight</c>) as <paramref name="Type"/>, and each other unit
/// within <paramref name="Radius"/> takes <paramref name="Splash"/> (no roll, no Might); then it ends
/// (<c>Magic.Chemistry.GoOff</c>).
/// </summary>
public sealed record DelayedBlast(DiceExpression Damage, DiceExpression Splash, int Radius, DamageType Type)
    : ConditionEffect
{
    /// <inheritdoc/>
    public override ConditionEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { Damage = Damage.Stepped(steps, sidesPerStep), Splash = Splash.Stepped(steps, sidesPerStep) };
}
