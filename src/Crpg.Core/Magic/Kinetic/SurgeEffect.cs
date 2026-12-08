namespace Crpg.Core.Magic;

/// <summary>
/// Surge (Rulebook §10): the caster gains <paramref name="MovePoints"/> movement points this turn. They are spent
/// after its own points, and steps paid with them give no kinetic.
/// </summary>
public sealed record SurgeEffect(int MovePoints) : SpellEffect;
