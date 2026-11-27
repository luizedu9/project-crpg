namespace Crpg.Core.Items;

/// <summary>
/// A Reagent (Rulebook §8.5): carried in the bag (fits no slot), stacks, and is spent by Chemistry spells
/// (<c>Magic.ReagentAndManaCost</c>) or gained by Refine. It can't be used on its own.
/// </summary>
/// <param name="Id">Content id (<c>vitriol</c>, <c>naphtha</c>, <c>lime</c>, <c>salts</c>).</param>
/// <param name="Name">UI name.</param>
public sealed record ReagentDefinition(string Id, string Name) : ItemDefinition(Id, Name, [])
{
    /// <inheritdoc />
    public override ItemCategory Category => ItemCategory.Reagent;

    /// <inheritdoc />
    public override bool Stackable => true;
}
