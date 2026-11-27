using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// A living hero collects the drop <paramref name="Drop"/> (its <c>Drop.Id</c>) into its bag (Rulebook §8.6): only while
/// exploring — never during a combat — from anywhere on the map, free.
/// </summary>
public sealed record CollectDropCommand(UnitId Unit, int Drop) : ICommand;
