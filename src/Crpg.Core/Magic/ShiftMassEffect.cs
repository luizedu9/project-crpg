namespace Crpg.Core.Magic;

/// <summary>
/// Shift Mass (Rulebook §11), a two-target spell: the first target gains <paramref name="FirstCondition"/> (Buoyant), the
/// second <paramref name="SecondCondition"/> (Heavy); each is resolved on its own (its own roll when it is an enemy).
/// </summary>
public sealed record ShiftMassEffect(string FirstCondition, string SecondCondition) : SpellEffect;
