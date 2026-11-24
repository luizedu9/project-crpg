namespace Crpg.Core.Magic;

/// <summary>
/// Haste (MAGIC_SPEC §7.7): the caster gains <paramref name="MovePoints"/> movement points this turn. They are spent
/// after its own points, and steps paid with them give no kinetic.
/// </summary>
public sealed record HasteEffect(int MovePoints) : SpellEffect;
