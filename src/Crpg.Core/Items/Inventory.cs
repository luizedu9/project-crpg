namespace Crpg.Core.Items;

/// <summary>
/// What one unit carries in a battle (Rulebook §8, PROJECT_SPEC §6): a bag of item stacks and the equipment (slot → stack).
/// Equipped items are not in the bag. Read-only outside Core; only the battle engine changes it.
/// </summary>
public sealed class Inventory
{
    private readonly List<ItemStack> _bag = [];
    private readonly Dictionary<EquipmentSlot, ItemStack> _equipment = [];

    /// <summary>
    /// Starts with <paramref name="items"/> and <paramref name="gold"/>; those named in <paramref name="equipment"/> go to
    /// their slots.
    /// </summary>
    internal Inventory(IEnumerable<ItemStack> items, IReadOnlyDictionary<EquipmentSlot, string> equipment, int gold = 0)
    {
        Gold = gold;
        foreach (var stack in items)
        {
            var slot = equipment.Where(e => e.Value == stack.Id).Select(e => (EquipmentSlot?)e.Key).FirstOrDefault();
            if (slot is { } s)
            {
                _equipment[s] = stack;
            }
            else
            {
                AddToBag(stack);
            }
        }
    }

    /// <summary>Gold carried (Rulebook §8.7); never negative.</summary>
    public int Gold { get; private set; }

    /// <summary>Carried items that are not equipped, in the order they were added.</summary>
    public IReadOnlyList<ItemStack> Bag => _bag;

    /// <summary>Equipped items by slot.</summary>
    public IReadOnlyDictionary<EquipmentSlot, ItemStack> Equipment => _equipment;

    /// <summary>The stack in <paramref name="slot"/>, or null when it is empty.</summary>
    public ItemStack? InSlot(EquipmentSlot slot) => _equipment.GetValueOrDefault(slot);

    /// <summary>The weapon in the right hand; null when unarmed.</summary>
    public WeaponDefinition? Weapon => InSlot(EquipmentSlot.RightHand)?.Item as WeaponDefinition;

    /// <summary>The ammunition stack in the Ammunition slot; null when empty.</summary>
    public ItemStack? Ammunition => InSlot(EquipmentSlot.Ammunition);

    /// <summary>What the equipped gear changes, summed (Rulebook §8.8, §8.9); <see cref="GearBonuses.None"/> without gear.</summary>
    public GearBonuses Gear => _equipment.Values.Select(s => s.Item).OfType<GearDefinition>()
        .Aggregate(GearBonuses.None, (sum, gear) => sum + gear.Bonuses);

    /// <summary>True when a two-handed weapon keeps the left hand empty.</summary>
    public bool IsLeftHandBlocked => Weapon?.TwoHanded == true;

    /// <summary>Every weapon carried, the one in hand first.</summary>
    public IEnumerable<WeaponDefinition> Weapons =>
        _equipment.Values.Concat(_bag).Select(s => s.Item).OfType<WeaponDefinition>()
            .OrderBy(w => w != Weapon);

    /// <summary>True when <paramref name="slot"/> can't take an item now (the left hand under a two-handed weapon).</summary>
    public bool IsBlocked(EquipmentSlot slot) => slot == EquipmentSlot.LeftHand && IsLeftHandBlocked;

    /// <summary>The bag stack of <paramref name="itemId"/>, or null.</summary>
    public ItemStack? FindInBag(string itemId) => _bag.FirstOrDefault(s => s.Id == itemId);

    /// <summary>The slot holding <paramref name="itemId"/>, or null when it isn't equipped.</summary>
    public EquipmentSlot? SlotOf(string itemId) =>
        _equipment.Where(e => e.Value.Id == itemId).Select(e => (EquipmentSlot?)e.Key).FirstOrDefault();

    /// <summary>True when the Ammunition slot holds at least one item of <paramref name="type"/>.</summary>
    public bool HasAmmunition(AmmoType type) =>
        Ammunition is { Item: AmmunitionDefinition ammo, Quantity: > 0 } && ammo.AmmoType == type;

    /// <summary>
    /// The loaded ammunition a use of something needing <paramref name="type"/> would spend (Rulebook §8); null when
    /// <paramref name="type"/> is null or the slot holds none of that type.
    /// </summary>
    public AmmunitionDefinition? AmmunitionFor(AmmoType? type) =>
        type is { } t && HasAmmunition(t) ? (AmmunitionDefinition)Ammunition!.Item : null;

    /// <summary>
    /// Where <paramref name="item"/> would be equipped (Rulebook §8): <paramref name="requested"/> if given (even if
    /// the item doesn't fit; the validator rejects it), else the first free slot of its list, else its first slot.
    /// Null for items with no slots.
    /// </summary>
    public EquipmentSlot? SlotFor(ItemDefinition item, EquipmentSlot? requested = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (requested is not null)
        {
            return requested;
        }

        if (item.Slots.Count == 0)
        {
            return null;
        }

        return item.Slots.Where(s => InSlot(s) is null && !IsBlocked(s)).Select(s => (EquipmentSlot?)s).FirstOrDefault()
            ?? item.Slots[0];
    }

    /// <summary>
    /// Moves the bag stack <paramref name="itemId"/> to <paramref name="slot"/>; whatever was there (and the left hand,
    /// for a two-handed weapon) goes back to the bag. Returns what was displaced.
    /// </summary>
    internal IReadOnlyList<DisplacedItem> Equip(string itemId, EquipmentSlot slot)
    {
        var stack = FindInBag(itemId) ?? throw new InvalidOperationException($"Item '{itemId}' is not in the bag.");
        _bag.Remove(stack);
        var displaced = new List<DisplacedItem>();
        Displace(slot, displaced);
        if (slot == EquipmentSlot.RightHand && stack.Item is WeaponDefinition { TwoHanded: true })
        {
            Displace(EquipmentSlot.LeftHand, displaced);
        }

        _equipment[slot] = stack;
        return displaced;
    }

    /// <summary>Moves the stack in <paramref name="slot"/> back to the bag and returns it.</summary>
    internal ItemStack Unequip(EquipmentSlot slot)
    {
        var stack = InSlot(slot) ?? throw new InvalidOperationException($"Slot {slot} is empty.");
        _equipment.Remove(slot);
        AddToBag(stack);
        return stack;
    }

    /// <summary>How many of <paramref name="itemId"/> the bag holds (0 when none).</summary>
    public int CountInBag(string itemId) => _bag.Where(s => s.Id == itemId).Sum(s => s.Quantity);

    /// <summary>Puts <paramref name="quantity"/> of <paramref name="item"/> in the bag (a drop, a purchase, a gift); returns the count now.</summary>
    internal int Add(ItemDefinition item, int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(item);
        AddToBag(new ItemStack(item, quantity));
        return CountInBag(item.Id);
    }

    /// <summary>Spends one of the bag stack <paramref name="itemId"/>; the entry goes at 0. Returns the quantity left.</summary>
    internal int ConsumeFromBag(string itemId)
    {
        var stack = FindInBag(itemId) ?? throw new InvalidOperationException($"Item '{itemId}' is not in the bag.");
        var index = _bag.IndexOf(stack);
        var left = stack.Quantity - 1;
        if (left > 0)
        {
            _bag[index] = stack with { Quantity = left };
        }
        else
        {
            _bag.RemoveAt(index);
        }

        return left;
    }

    /// <summary>Spends one item from <paramref name="slot"/>; the slot empties at 0. Returns the quantity left.</summary>
    internal int Consume(EquipmentSlot slot)
    {
        var stack = InSlot(slot) ?? throw new InvalidOperationException($"Slot {slot} is empty.");
        var left = stack.Quantity - 1;
        if (left > 0)
        {
            _equipment[slot] = stack with { Quantity = left };
        }
        else
        {
            _equipment.Remove(slot);
        }

        return left;
    }

    /// <summary>
    /// Empties the inventory (Rulebook §8.6: a defeated unit drops everything): the equipped stacks in slot order, then
    /// the bag in order.
    /// </summary>
    internal IReadOnlyList<ItemStack> TakeAll()
    {
        var all = _equipment.OrderBy(e => e.Key).Select(e => e.Value).Concat(_bag).ToList();
        _equipment.Clear();
        _bag.Clear();
        return all;
    }

    /// <summary>Adds <paramref name="delta"/> gold (negative = spent); returns the gold now. Never below 0.</summary>
    /// <summary>
    /// Replaces everything carried with a saved game's (PROJECT_SPEC §4.11): the bag in its order, the slots and the gold.
    /// </summary>
    internal void Restore(
        IEnumerable<ItemStack> bag, IEnumerable<KeyValuePair<EquipmentSlot, ItemStack>> equipment, int gold)
    {
        _bag.Clear();
        _bag.AddRange(bag);
        _equipment.Clear();
        foreach (var (slot, stack) in equipment)
        {
            _equipment[slot] = stack;
        }

        Gold = gold;
    }

    internal int ChangeGold(int delta)
    {
        if (Gold + delta < 0)
        {
            throw new InvalidOperationException($"Not enough gold: {Gold} + {delta}.");
        }

        Gold += delta;
        return Gold;
    }

    /// <summary>
    /// Takes <paramref name="quantity"/> of the bag stack <paramref name="itemId"/> out of the bag (an item handed to
    /// another hero); the entry goes at 0. Returns what was taken.
    /// </summary>
    internal ItemStack Remove(string itemId, int quantity)
    {
        var stack = FindInBag(itemId) ?? throw new InvalidOperationException($"Item '{itemId}' is not in the bag.");
        if (quantity < 1 || quantity > stack.Quantity)
        {
            throw new InvalidOperationException($"Can't take {quantity} of '{itemId}' (has {stack.Quantity}).");
        }

        var index = _bag.IndexOf(stack);
        if (quantity == stack.Quantity)
        {
            _bag.RemoveAt(index);
        }
        else
        {
            _bag[index] = stack with { Quantity = stack.Quantity - quantity };
        }

        return stack with { Quantity = quantity };
    }

    /// <summary>Puts a whole stack in the bag (a collected drop); returns the count now.</summary>
    internal int Add(ItemStack stack)
    {
        ArgumentNullException.ThrowIfNull(stack);
        AddToBag(stack);
        return CountInBag(stack.Id);
    }

    private void Displace(EquipmentSlot slot, List<DisplacedItem> displaced)
    {
        if (InSlot(slot) is not { } old)
        {
            return;
        }

        _equipment.Remove(slot);
        AddToBag(old);
        displaced.Add(new DisplacedItem(slot, old));
    }

    private void AddToBag(ItemStack stack)
    {
        var index = stack.Item.Stackable ? _bag.FindIndex(s => s.Id == stack.Id) : -1;
        if (index >= 0)
        {
            _bag[index] = _bag[index] with { Quantity = _bag[index].Quantity + stack.Quantity };
        }
        else
        {
            _bag.Add(stack);
        }
    }
}
