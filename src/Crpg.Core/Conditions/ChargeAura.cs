namespace Crpg.Core.Conditions;

/// <summary>
/// An aura (Magnetic Aura, MAGIC_SPEC §7.24): every other unit within <paramref name="Radius"/> cells of the holder gets
/// the condition <paramref name="ConditionId"/> when the aura starts, when it starts its turn there, when it steps there
/// and when the holder steps next to it. Ambient objects are never affected.
/// </summary>
public sealed record ChargeAura(int Radius, string ConditionId) : ConditionEffect;
