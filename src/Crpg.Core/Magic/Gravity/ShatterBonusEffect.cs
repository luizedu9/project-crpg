using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Crush (Rulebook §11), listed before the damage: a target holding <paramref name="Condition"/> (Frostbite) takes
/// <paramref name="Bonus"/> more in the spell's damage roll, and the condition ends — it shatters (on a Graze too; the
/// bonus is halved with the rest).
/// </summary>
public sealed record ShatterBonusEffect(DiceExpression Bonus, string Condition = "frostbite") : SpellEffect;
