namespace Crpg.Core.Conditions;

/// <summary>
/// Luminous Aura (Rulebook §15): units within <paramref name="Radius"/> of the holder can't be Veiled (a <see cref="Veil"/>
/// ends there), darkness within it is lit (<c>BattleState.IsDark</c>), and an enemy within it that aims an attack roll at
/// the holder gains <paramref name="DazzleCondition"/> before the roll (<c>Battle/Reactions.RollAttack</c>).
/// </summary>
public sealed record LightAura(int Radius, string DazzleCondition) : ConditionEffect;
