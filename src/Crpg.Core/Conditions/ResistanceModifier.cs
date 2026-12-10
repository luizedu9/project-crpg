using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>
/// Adds <paramref name="Amount"/> to the bearer's Resistance to <paramref name="Type"/> while it lasts (Rulebook §2.3);
/// negative is a Vulnerability (Corroded: Fire −3). It adds to the unit's own value, so a Fire Resistance 5 becomes 2.
/// </summary>
public sealed record ResistanceModifier(DamageType Type, int Amount) : ConditionEffect;
