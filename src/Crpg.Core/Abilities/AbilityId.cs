namespace Crpg.Core.Abilities;

/// <summary>Identity of an ability within a unit (e.g. <c>slash</c>).</summary>
public readonly record struct AbilityId(string Value)
{
    /// <inheritdoc />
    public override string ToString() => Value;
}
