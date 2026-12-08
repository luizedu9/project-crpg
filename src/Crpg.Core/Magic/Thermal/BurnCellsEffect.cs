namespace Crpg.Core.Magic;

/// <summary>
/// The spell's area burns for <paramref name="Rounds"/> round ends (Rulebook §4.9, §12): every walkable cell without an
/// object, oil or not (Flame Line's line, Inferno's radius). With <paramref name="BurnsNow"/> the units standing there take
/// the burning effect at once (Flame Line). <paramref name="MaxBurns"/> &gt; 0: a unit takes the burning effect from these
/// cells at most that many times (Flame Line: 2), counted per cast.
/// </summary>
public sealed record BurnCellsEffect(int Rounds, bool BurnsNow = false, int MaxBurns = 0) : SpellEffect;
