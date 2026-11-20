using Crpg.Core.Abilities;
using Crpg.Core.Grid;

namespace Crpg.Core.Units;

/// <summary>Runtime state of one unit in a battle. Read-only outside Core; only <c>BattleEngine</c> mutates it.</summary>
public sealed class Unit
{
    private readonly IReadOnlyList<AbilityDefinition> _abilities;

    internal Unit(UnitId id, UnitDefinition definition, Faction faction, GridPos position)
    {
        Id = id;
        Definition = definition;
        Faction = faction;
        Position = position;
        Hp = definition.MaxHp;
        _abilities = definition.Abilities;
    }

    /// <summary>Battle identity.</summary>
    public UnitId Id { get; }

    /// <summary>Content this unit was created from.</summary>
    public UnitDefinition Definition { get; }

    /// <summary>Side the unit fights for.</summary>
    public Faction Faction { get; }

    /// <summary>Current cell (the single source of truth for the unit's location).</summary>
    public GridPos Position { get; internal set; }

    /// <summary>Current hit points, never below 0.</summary>
    public int Hp { get; internal set; }

    /// <summary>Resources for the current turn; <see cref="TurnResources.None"/> outside its turn.</summary>
    public TurnResources Resources { get; internal set; }

    /// <summary>False once HP reaches 0 (§3.8).</summary>
    public bool IsAlive => Hp > 0;

    /// <summary>Armor class from the definition.</summary>
    public int ArmorClass => Definition.ArmorClass;

    /// <summary>All abilities the unit can use.</summary>
    public IReadOnlyList<AbilityDefinition> Abilities => _abilities;

    /// <summary>The ability with <paramref name="id"/>, or null if the unit has none.</summary>
    public AbilityDefinition? FindAbility(AbilityId id) => _abilities.FirstOrDefault(a => a.Id == id);
}
