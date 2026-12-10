namespace Crpg.Core.Magic;

/// <summary>
/// Synthesize (Rulebook §16): the caster gains <paramref name="Amount"/> components, one at a time, each a random one of
/// Catalyst, Solvent, and Precipitate that isn't full (cause <c>Gain</c>). Refused (<c>NoEffect</c>) while all three are
/// full or missing. No attack roll.
/// </summary>
public sealed record SynthesizeEffect(int Amount = 3) : SpellEffect;
