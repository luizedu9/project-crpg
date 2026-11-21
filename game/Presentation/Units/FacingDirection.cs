using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>The 8 sprite facings, named like the sprite builder's animation suffixes (<c>walk_south_east</c>).</summary>
public static class FacingDirection
{
    /// <summary>Clockwise from east in screen space (Y down): index = round(angle / 45°).</summary>
    public static readonly IReadOnlyList<string> All =
        ["east", "south_east", "south", "south_west", "west", "north_west", "north", "north_east"];

    /// <summary>The facing nearest to <paramref name="direction"/> (screen space, Y down).</summary>
    public static string FromVector(Vector2 direction) =>
        All[Mathf.PosMod(Mathf.RoundToInt(direction.Angle() / (Mathf.Pi / 4)), All.Count)];

    /// <summary>The horizontally mirrored facing (east ↔ west); north and south mirror to themselves.</summary>
    public static string Mirror(string facing) =>
        facing.Contains("east", StringComparison.Ordinal) ? facing.Replace("east", "west", StringComparison.Ordinal)
        : facing.Replace("west", "east", StringComparison.Ordinal);

    /// <summary>True for west, south-west and north-west (sprites drawn facing east must be flipped).</summary>
    public static bool FacesWest(string facing) => facing.Contains("west", StringComparison.Ordinal);
}
