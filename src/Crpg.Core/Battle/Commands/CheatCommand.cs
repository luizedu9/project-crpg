using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// A debug cheat on <paramref name="Unit"/> (PROJECT_SPEC §4.12; the game's F2 console): outside the rules, free, at any
/// moment of a running battle while no reaction waits. <paramref name="Amount"/>: the number the kind takes (null = its
/// default); <paramref name="Pool"/> for <see cref="CheatKind.Pool"/>; <paramref name="Cell"/> for
/// <see cref="CheatKind.Teleport"/>; <paramref name="Item"/> for <see cref="CheatKind.Item"/>;
/// <paramref name="ConditionId"/> for <see cref="CheatKind.Condition"/>.
/// </summary>
public sealed record CheatCommand(
    UnitId Unit,
    CheatKind Kind,
    int? Amount = null,
    PoolKind? Pool = null,
    GridPos? Cell = null,
    ItemStack? Item = null,
    string? ConditionId = null) : ICommand;
