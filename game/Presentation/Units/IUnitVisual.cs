using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>
/// How a unit looks and animates (PROJECT_SPEC §7). Swapping art means swapping the implementation; nothing else changes.
/// Tasks complete when the animation is done.
/// </summary>
public interface IUnitVisual
{
    /// <summary>Called once after the visual is added to its unit view.</summary>
    void Initialize(UnitVisualSetup setup);

    /// <summary>Pixels from the unit's origin (cell center) up to the top of the drawn figure; the HP bar sits above it.</summary>
    float TopOffset { get; }

    /// <summary>Walks the body cell by cell; <paramref name="worldPath"/> starts at the current cell.</summary>
    Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath);

    /// <summary>Forced move (push): slides the body cell by cell without the walk cycle (PROJECT_SPEC §5).</summary>
    Task PlaySlideAsync(IReadOnlyList<Vector2> worldPath);

    /// <summary>
    /// Plays the <paramref name="motion"/> animation toward <paramref name="targetWorld"/>; <paramref name="withWeapon"/> shows
    /// the weapon in hand for the swing (it is hidden otherwise).
    /// </summary>
    Task PlayAbilityAsync(AbilityMotion motion, Vector2 targetWorld, bool withWeapon);

    /// <summary>Reacts to being hit.</summary>
    Task PlayHitAsync(bool critical);

    /// <summary>Reacts to an attack that missed it.</summary>
    Task PlayMissAsync();

    /// <summary>Plays death; the unit is hidden afterwards.</summary>
    Task PlayDeathAsync();

    /// <summary>
    /// Goes down (a Downed hero, Rulebook §3.3): lies on its cell, dimmed, and stays down through hits until
    /// <see cref="PlayGetUpAsync"/>.
    /// </summary>
    Task PlayDownedAsync();

    /// <summary>Lies on its cell at once, as after <see cref="PlayDownedAsync"/> (a hero spawned Downed or Unconscious).</summary>
    void ShowLying();

    /// <summary>Stands up again from lying down (a Downed or Unconscious hero getting up).</summary>
    Task PlayGetUpAsync();

    /// <summary>Faces <paramref name="direction"/> (world space).</summary>
    void SetFacing(Vector2 direction);

    /// <summary>Applies a persistent state look.</summary>
    void SetState(UnitVisualState state);

    /// <summary>
    /// Crouches (sneaking, Rulebook §18 stealth) or stands up: a lower, fainter figure that walks more slowly. Visual only.
    /// </summary>
    void SetCrouched(bool crouched);

    /// <summary>Shows <paramref name="weaponSprite"/> in hand; null shows an empty hand (Rulebook §8).</summary>
    void SetWeapon(Texture2D? weaponSprite);

    /// <summary>
    /// Shows the look for the unit's Heat (Rulebook §9.5, PROJECT_SPEC §6); art without Heat looks ignores it. The
    /// animation playing goes on where it was.
    /// </summary>
    void SetHeat(HeatStage stage);
}
