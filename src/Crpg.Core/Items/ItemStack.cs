namespace Crpg.Core.Items;

/// <summary>An item with a quantity (1 for items that don't stack), in a bag or a slot.</summary>
public sealed record ItemStack(ItemDefinition Item, int Quantity = 1)
{
    /// <summary>The item's id.</summary>
    public string Id => Item.Id;
}
