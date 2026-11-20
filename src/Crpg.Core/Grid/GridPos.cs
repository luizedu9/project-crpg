namespace Crpg.Core.Grid;

/// <summary>A cell coordinate: origin top-left, X grows right, Y grows down.</summary>
public readonly record struct GridPos(int X, int Y)
{
    /// <summary>The cell displaced by (<paramref name="dx"/>, <paramref name="dy"/>).</summary>
    public GridPos Offset(int dx, int dy) => new(X + dx, Y + dy);

    /// <inheritdoc />
    public override string ToString() => $"({X}, {Y})";
}
