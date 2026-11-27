namespace Crpg.Core.Conditions;

/// <summary>
/// Veiled (Rulebook §15): enemies beyond <paramref name="Reach"/> cells can't target the holder directly (areas still
/// affect it). It ends when the holder attacks, casts a damaging spell or rolls a Utility spell against an enemy, and
/// when it is caught by a <see cref="LightAura"/> or a Flare (<c>Magic/Light</c>).
/// </summary>
public sealed record Veil(int Reach) : ConditionEffect;
