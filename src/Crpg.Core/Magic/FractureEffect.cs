using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Fracture (Rulebook §16): the target must be a living object whose content id is one of <paramref name="Objects"/>
/// (<c>stone_pillar</c>, <c>stone_wall</c>, <c>cryo_barrier</c>). The object takes <paramref name="ObjectDamage"/> + the
/// caster's Might (no roll); then every other living unit with a cell within <paramref name="Radius"/> of any of the
/// object's cells is resolved like an area unit (a roll each, allies too) for <paramref name="BurstDamage"/> + Might.
/// </summary>
public sealed record FractureEffect(
    DiceExpression ObjectDamage, DiceExpression BurstDamage, IReadOnlyList<string> Objects, int Radius = 1) : SpellEffect;
