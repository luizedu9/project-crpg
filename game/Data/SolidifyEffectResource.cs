using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Solidify (Rulebook §17): up to <see cref="Cells"/> connected cells of water, ice or oil become stone
/// wall sections of <see cref="SectionCells"/> cells with <see cref="SectionHp"/> HP each. Its visual is looked
/// up by <see cref="ObjectId"/> in <c>BoardView.ObjectVisuals</c>.
/// </summary>
[GlobalClass]
public partial class SolidifyEffectResource : SpellEffectResource
{
    /// <summary>Content id of each section object.</summary>
    [Export] public string ObjectId { get; set; } = "stone_wall";

    /// <summary>UI name of each section.</summary>
    [Export] public string ObjectName { get; set; } = "Stone Wall";

    /// <summary>Hit points of a full section.</summary>
    [Export] public int SectionHp { get; set; } = 30;

    /// <summary>Cells per section.</summary>
    [Export] public int SectionCells { get; set; } = 3;

    /// <summary>Most cells in all (the target and the chosen ones).</summary>
    [Export] public int Cells { get; set; } = 9;

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        ObjectId.Length == 0 || ObjectName.Length == 0 || SectionHp < 1 || SectionCells < 1 || Cells < 1
            ? throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs an object id and name, and positive HP and cell counts.")
            : new SolidifyEffect(ObjectId, ObjectName, SectionHp, SectionCells, Cells);
}
