namespace Crpg.Core.Magic;

/// <summary>
/// A spell effect that lets the caster pick up to <see cref="MaxCells"/> cells for one cast
/// (<c>UseAbilityCommand.Chosen</c>): Flashpoint's wet cells to boil, Condense's and Draw Water's extra dry cells.
/// Which cells qualify: <see cref="CellChoices"/>.
/// </summary>
public interface ICellChoice
{
    /// <summary>Most cells the caster may pick.</summary>
    int MaxCells { get; }
}
