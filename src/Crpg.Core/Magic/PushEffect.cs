using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Push (MAGIC_SPEC §7.1): mass decides who moves <paramref name="Cells"/> cells; a target stopped early takes
/// <paramref name="CollisionDamage"/> (split in half with a unit it hits).
/// </summary>
public sealed record PushEffect(int Cells, DiceExpression CollisionDamage) : SpellEffect;
