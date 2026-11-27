namespace Crpg.Core.Magic;

/// <summary>
/// Eclipse (Rulebook §15), on its caster's area: every unit there loses each of <paramref name="Conditions"/> (Dazzled,
/// Luminous Aura) and every burning cell there is put out, with no roll. If it ended at least one, the caster gains
/// <paramref name="CasterCondition"/> (Charged).
/// </summary>
public sealed record EclipseEffect(IReadOnlyList<string> Conditions, string CasterCondition = "charged") : SpellEffect;
