namespace Crpg.Core.Magic;

/// <summary>
/// Tremor (Rulebook §16): on a Hit (not a Graze) the target loses its available Reaction until its next turn
/// (<c>ReactionLost</c>; refreshed at its turn's start as usual).
/// </summary>
public sealed record LoseReactionEffect : SpellEffect;
