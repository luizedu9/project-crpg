namespace Crpg.Core.Units;

/// <summary>Identity of a unit in a battle; the only way other layers refer to units.</summary>
public readonly record struct UnitId(string Value)
{
    /// <inheritdoc />
    public override string ToString() => Value;
}
