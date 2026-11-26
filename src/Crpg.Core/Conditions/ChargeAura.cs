namespace Crpg.Core.Conditions;

/// <summary>
/// An aura (Magnetic Aura, Rulebook §14): every other unit within <paramref name="Radius"/> cells of the holder gets
/// the condition <paramref name="ConditionId"/> when the aura starts, when it starts its turn there, when it steps there
/// and when the holder steps next to it. Objects are never affected.
/// </summary>
public sealed record ChargeAura(int Radius, string ConditionId) : ConditionEffect;
