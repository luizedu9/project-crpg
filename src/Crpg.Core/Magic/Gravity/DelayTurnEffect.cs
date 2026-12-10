namespace Crpg.Core.Magic;

/// <summary>
/// Dilation (Rulebook §11), on a Hit or Critical (not a Graze): the target's place in the initiative moves to the end if
/// it hasn't acted this round (<c>Gravity.Delay</c>).
/// </summary>
public sealed record DelayTurnEffect : SpellEffect;
