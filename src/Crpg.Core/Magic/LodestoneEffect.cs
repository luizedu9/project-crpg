using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Lodestone (MAGIC_SPEC §7.28): the spell's two targets are pulled toward each other, each up to
/// <paramref name="Cells"/> cells (the first target first); when they end next to each other after moving, each takes
/// <paramref name="CollisionDamage"/> + the caster's Might (one roll). Mass doesn't matter.
/// </summary>
public sealed record LodestoneEffect(int Cells, DiceExpression CollisionDamage) : SpellEffect;
