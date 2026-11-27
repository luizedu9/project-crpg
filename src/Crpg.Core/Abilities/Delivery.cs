namespace Crpg.Core.Abilities;

/// <summary>
/// How an ability reaches its target (Rulebook §3). Set in content, not derived from distance. Decides the
/// defense used against it and which melee / ranged rules (e.g. Cryo Shell, opportunity attacks) affect it.
/// </summary>
public enum Delivery
{
    /// <summary>Close combat: blades, bites, touch spells.</summary>
    Melee,

    /// <summary>Missiles: arrows, thrown weapons, bolts.</summary>
    Ranged,
}
