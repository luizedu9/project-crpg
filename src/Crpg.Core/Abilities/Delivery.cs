namespace Crpg.Core.Abilities;

/// <summary>
/// How an ability reaches its target (Rulebook §3). Set in content, not derived from distance. Decides the
/// melee / ranged rules that affect it (e.g. Cryo Shell, Bulwark, opportunity attacks); Defense is the same for both.
/// </summary>
public enum Delivery
{
    /// <summary>Close combat: blades, bites, touch spells.</summary>
    Melee,

    /// <summary>Missiles: arrows, thrown weapons, bolts.</summary>
    Ranged,
}
