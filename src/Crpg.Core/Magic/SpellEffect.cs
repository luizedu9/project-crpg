namespace Crpg.Core.Magic;

/// <summary>One effect of a spell, applied in order on success (PROJECT_SPEC §4.5).</summary>
public abstract record SpellEffect
{
    /// <summary>
    /// The effect with its dice <paramref name="steps"/> sizes bigger (the caster's level, Rulebook §3.4). An effect
    /// with dice overrides it; the rest are returned unchanged.
    /// </summary>
    public virtual SpellEffect WithDiceSteps(int steps, int sidesPerStep) => this;
}
