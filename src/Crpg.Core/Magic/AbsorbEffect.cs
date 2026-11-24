using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Absorb Impact (MAGIC_SPEC §7.11): when the caster takes damage from a melee attack or a collision, that damage drops
/// by a roll of <paramref name="Reduction"/> (to 0 at least) and the caster gains the prevented amount as kinetic.
/// </summary>
public sealed record AbsorbEffect(DiceExpression Reduction) : ReactionEffect;
