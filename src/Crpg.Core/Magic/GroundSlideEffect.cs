namespace Crpg.Core.Magic;

/// <summary>
/// Ground Slide (Rulebook §16): carries the target (self or ally) up to <paramref name="Cells"/> cells in a straight line
/// to the destination the caster picks (<c>UseAbilityCommand.SecondTarget</c>; <see cref="GroundSlide.Path"/>), and
/// smooths the rubble on the cells it enters back to plain ground. Not forced movement: no Kinetic, no Opportunity
/// Attacks, no rubble cost, and neither Pinned nor Heavy / Buoyant change it. Water and fire on the way act as on a slide.
/// </summary>
public sealed record GroundSlideEffect(int Cells) : SpellEffect;
