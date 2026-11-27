namespace Crpg.Core.Conditions;

/// <summary>
/// The holder ignores ground states (Buoyant, Levitated; Rulebook §4.1): no rubble cost, no oil slip, no soaking from
/// water, no burning from fire. Spells that apply a condition directly still affect it.
/// </summary>
public sealed record IgnoresGroundStates : ConditionEffect;
