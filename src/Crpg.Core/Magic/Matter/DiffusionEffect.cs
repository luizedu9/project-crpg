namespace Crpg.Core.Magic;

/// <summary>
/// Diffusion (Rulebook §17): the chemical conditions on the target unit (Poisoned, Corroded, Radiated…) spread to each
/// enemy within <paramref name="Radius"/> of it that lacks one, with the same remaining turns, the giver's Might and
/// dice steps; the target keeps them. Each enemy is rolled against (one d20, Rulebook §4.7): only a Hit takes hold.
/// </summary>
public sealed record DiffusionEffect(int Radius = 2) : SpellEffect;
