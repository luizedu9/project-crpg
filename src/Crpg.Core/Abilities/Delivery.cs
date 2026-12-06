namespace Crpg.Core.Abilities;

/// <summary>
/// How an ability reaches its target (Rulebook §3, §4.6). Weapons set it in content; a spell's is derived from its range
/// and area (<see cref="Magic.SpellDelivery"/>). Decides the
/// melee / ranged rules that affect it (e.g. Cryo Snap, Jolt, opportunity attacks); Defense is the same for both.
/// </summary>
public enum Delivery
{
    /// <summary>Close combat: blades, bites, touch spells.</summary>
    Melee,

    /// <summary>Missiles: arrows, thrown weapons, bolts.</summary>
    Ranged,
}
