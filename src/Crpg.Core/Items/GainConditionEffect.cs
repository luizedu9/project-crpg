namespace Crpg.Core.Items;

/// <summary>
/// The user gains the condition <paramref name="ConditionId"/> from <c>RulesConfig.Conditions</c>, as if it cast it on
/// itself (its own clock, Rulebook §7): Static Phial (Charged), Stoneskin Draught (Stoneskin), Rulebook §8.4. In combat
/// only; not while the user has it.
/// </summary>
public sealed record GainConditionEffect(string ConditionId) : ConsumableEffect;
