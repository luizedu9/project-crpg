namespace Crpg.Core.Magic;

/// <summary>
/// Juggernaut (Rulebook §10): the caster charges up to <paramref name="Cells"/> cells in a straight line to the free cell
/// it targets, passing through enemies but not allies, walls or objects (<see cref="SpellMoves.ChargePath"/>), with no
/// Opportunity Attacks and no kinetic. Then every enemy passed, in order, is rolled against and takes the spell's other
/// effects (its damage, and a slide of 1 cell aside: <see cref="SpellMoves.Aside"/>).
/// </summary>
public sealed record ChargeEffect(int Cells) : SpellEffect;
