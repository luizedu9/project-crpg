namespace Crpg.Game.Presentation.Units;

/// <summary>
/// How hot a unit with the Heat pool (Rulebook §9.5) looks: art with three Heat looks (PROJECT_SPEC §6) shows the one
/// for its stage. Visual only; no rule reads it.
/// </summary>
public enum HeatStage
{
    /// <summary>The lowest third of the unit's maximum Heat, and a unit without Heat.</summary>
    Ice,

    /// <summary>The middle third.</summary>
    Warm,

    /// <summary>The top third, up to full Heat.</summary>
    Fire,
}

/// <summary>Picks the <see cref="HeatStage"/> for a Heat value.</summary>
public static class HeatStages
{
    /// <summary>
    /// The stage of <paramref name="heat"/> out of <paramref name="maxHeat"/>, by thirds: with a maximum of 8, Ice is 0–2,
    /// Warm 3–5, Fire 6–8; with 10, Ice 0–3, Warm 4–6, Fire 7–10.
    /// </summary>
    public static HeatStage Of(int heat, int maxHeat) =>
        maxHeat <= 0 || heat * 3 < maxHeat ? HeatStage.Ice
        : heat * 3 < maxHeat * 2 ? HeatStage.Warm
        : HeatStage.Fire;
}
