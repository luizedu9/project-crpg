using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Repel (Rulebook §14): a reaction of a unit with <paramref name="ConditionId"/> (Charged) that an enemy is about to
/// attack in melee, before the roll. It spends that condition as part of its cost; automatically the attacker slides
/// <paramref name="Cells"/> away (no collision damage: Repel lists no collision dice) and its attack is lost (its costs
/// stay paid). An attacker that had the condition loses it and takes <paramref name="Damage"/> + the reactor's Might as
/// the spell's damage type (Electric).
/// </summary>
public sealed record RepelEffect(int Cells, DiceExpression Damage, string ConditionId = "charged") : ReactionEffect;
