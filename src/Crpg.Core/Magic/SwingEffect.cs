using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Swing (Rulebook §10): the target moves to the free cell adjacent to the caster that the caster picks
/// (<c>UseAbilityCommand.SecondTarget</c>; on a Graze, or for a Heavy target, one also adjacent to where it stood —
/// <see cref="SpellMoves.SwingLanding"/>). It is a shove: Anchor and Pinned stop it, and the cell's ground state applies.
/// Landing on oil or ice it slides on directly away from the caster (Lubrication, Rulebook §4.4); stopped early there, it
/// takes <paramref name="CollisionDamage"/> + Might.
/// </summary>
public sealed record SwingEffect(DiceExpression CollisionDamage) : SpellEffect;
