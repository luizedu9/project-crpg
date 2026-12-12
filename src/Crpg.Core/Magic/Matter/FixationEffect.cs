namespace Crpg.Core.Magic;

/// <summary>
/// Fixation (Rulebook §17), no roll: every chemical state of its area goes — the chemical conditions (Poisoned, Corroded,
/// Radiated) on the caster and its allies, the oiled cells and the Toxic Cloud cells; enemies keep theirs. The caster
/// gains one random component that isn't full (as Synthesize) per condition removed and per
/// <paramref name="CellsPerComponent"/> cells cleared, at most <paramref name="MaxComponents"/>.
/// </summary>
public sealed record FixationEffect(int MaxComponents = 3, int CellsPerComponent = 3) : SpellEffect;
