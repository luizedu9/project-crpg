using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Push (Rulebook §10): the target is shoved up to <paramref name="Cells"/> cells away from the caster; stopped early it
/// takes <paramref name="CollisionDamage"/> + Might (split in half with a unit it hits). On a Graze the target slides
/// half as far (at least 1; <paramref name="GrazeShoves"/> false: not at all — Wind) and the caster slides back up to
/// <paramref name="GrazeRecoil"/> cells, without collision damage.
/// </summary>
public sealed record PushEffect(int Cells, DiceExpression CollisionDamage, int GrazeRecoil = 0, bool GrazeShoves = true)
    : SpellEffect
{
    /// <inheritdoc/>
    public override SpellEffect WithDiceSteps(int steps, int sidesPerStep) =>
        this with { CollisionDamage = CollisionDamage.Stepped(steps, sidesPerStep) };
}
