using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Quicklime (Rulebook §17): against a target holding <paramref name="WetCondition"/>, after the spell's damage, also
/// <paramref name="FireDamage"/> Fire (no Might; halved on a Graze) and <paramref name="Heat"/> heat (a Graze half,
/// rounded up) — a heating effect: it removes Wet (Quench may cancel it), ignites the oil under the target and thaws its
/// ice, and the target's cell dries without steam. Aimed at a wet cell with no enemy on it, it only dries the cell: no
/// roll, no heat.
/// </summary>
public sealed record QuicklimeEffect(DiceExpression FireDamage, int Heat, string WetCondition = "wet") : SpellEffect;
