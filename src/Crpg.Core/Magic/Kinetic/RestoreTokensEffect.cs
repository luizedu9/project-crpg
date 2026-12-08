namespace Crpg.Core.Magic;

/// <summary>
/// Haste (Rulebook §10): the caster regains up to <paramref name="Tokens"/> of the action tokens it spent this turn (this
/// spell's own included). They pay only for Stride actions and weapon attacks, which then give no kinetic
/// (<c>TurnResources.Restored</c>).
/// </summary>
public sealed record RestoreTokensEffect(int Tokens) : SpellEffect;
