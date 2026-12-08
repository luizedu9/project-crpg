namespace Crpg.Core.Magic;

/// <summary>
/// Refine and Crystallize (Rulebook §16): the caster gains <paramref name="Amount"/> of <paramref name="Component"/>
/// (Catalyst, Precipitate), up to its maximum (cause <c>Gain</c>). Refused (<c>NoEffect</c>) while that pool is full or
/// missing. No roll.
/// </summary>
public sealed record GainComponentEffect(PoolKind Component, int Amount = 1) : SpellEffect;
