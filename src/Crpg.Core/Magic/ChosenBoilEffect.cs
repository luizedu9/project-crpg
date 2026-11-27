namespace Crpg.Core.Magic;

/// <summary>
/// Flashpoint (Rulebook §12.3): after the area resolves, whatever the rolls, up to <paramref name="MaxCells"/> wet cells
/// of the area chosen by the caster (<c>UseAbilityCommand.Chosen</c>) boil into steam. The area's other wet cells, and
/// the cells under the units it heats, don't boil.
/// </summary>
public sealed record ChosenBoilEffect(int MaxCells) : SpellEffect, ICellChoice;
