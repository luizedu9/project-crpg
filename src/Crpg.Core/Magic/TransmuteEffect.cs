namespace Crpg.Core.Magic;

/// <summary>
/// Transmute (Rulebook §17): the state at the target cell changes, as the cast's option says
/// (<see cref="SpellOptions"/>): water → oil or ice, oil → water, ice → water on every connected cell (8 directions)
/// within <paramref name="Reach"/> of it that holds the same state; steam ↔ Toxic Cloud on the whole connected cloud,
/// keeping its rounds. No roll; with nothing to change the cast is refused.
/// </summary>
public sealed record TransmuteEffect(int Reach = 3) : SpellEffect;
