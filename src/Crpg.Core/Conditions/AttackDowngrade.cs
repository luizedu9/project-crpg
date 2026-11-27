namespace Crpg.Core.Conditions;

/// <summary>
/// The unit's attacks that deal damage of this kind are downgraded one tier (Rulebook §2.2): Physical damage
/// (<paramref name="Physical"/> true: Frostbite) or any other type (false: Overheated). At most one downgrade per attack.
/// </summary>
public sealed record AttackDowngrade(bool Physical) : ConditionEffect;
