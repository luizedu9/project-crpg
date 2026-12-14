namespace Crpg.Core.Magic;

/// <summary>
/// Capacitor (Rulebook §14): the caster gains <see cref="ConditionId"/> (Capacitor), one stack for each charge its Draw
/// took (<see cref="Capacitor.Store"/>).
/// </summary>
public sealed record CapacitorEffect(string ConditionId = "capacitor") : SpellEffect;
