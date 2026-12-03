using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The party buttons' icons, drawn in code (20×20, light grey on transparent): a linked chain, a broken chain, four
/// blocks in a line and four blocks in a 2×2 square (Rulebook §18).
/// </summary>
public static class PartyIcons
{
    private const int Size = 20;
    private static readonly Color Ink = new("e8e8e8");
    private static Texture2D? _chain;
    private static Texture2D? _brokenChain;
    private static Texture2D? _line;
    private static Texture2D? _box;

    /// <summary>Two links holding each other: the party walks together.</summary>
    public static Texture2D Chain => _chain ??= Draw(image =>
    {
        Outline(image, new Rect2I(1, 6, 11, 8));
        Outline(image, new Rect2I(8, 6, 11, 8));
    });

    /// <summary>Two links apart, one higher than the other: each hero walks alone.</summary>
    public static Texture2D BrokenChain => _brokenChain ??= Draw(image =>
    {
        Outline(image, new Rect2I(0, 9, 9, 7));
        Outline(image, new Rect2I(11, 4, 9, 7));
    });

    /// <summary>Four blocks in a row: single file.</summary>
    public static Texture2D Line => _line ??= Draw(image =>
    {
        for (var i = 0; i < 4; i++)
        {
            image.FillRect(new Rect2I(1 + (i * 5), 8, 3, 4), Ink);
        }
    });

    /// <summary>Four blocks in a square: two abreast.</summary>
    public static Texture2D Box => _box ??= Draw(image =>
    {
        foreach (var (x, y) in new[] { (3, 3), (11, 3), (3, 11), (11, 11) })
        {
            image.FillRect(new Rect2I(x, y, 6, 6), Ink);
        }
    });

    private static Texture2D Draw(Action<Image> paint)
    {
        var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        paint(image);
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>A 2-pixel frame with its corners cut, so a link reads round.</summary>
    private static void Outline(Image image, Rect2I r)
    {
        image.FillRect(new Rect2I(r.Position.X + 1, r.Position.Y, r.Size.X - 2, 2), Ink);
        image.FillRect(new Rect2I(r.Position.X + 1, r.End.Y - 2, r.Size.X - 2, 2), Ink);
        image.FillRect(new Rect2I(r.Position.X, r.Position.Y + 1, 2, r.Size.Y - 2), Ink);
        image.FillRect(new Rect2I(r.End.X - 2, r.Position.Y + 1, 2, r.Size.Y - 2), Ink);
    }
}
