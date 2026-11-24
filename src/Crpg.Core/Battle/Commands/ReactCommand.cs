using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>
/// Answers the pending reaction (spec §3.9): <paramref name="Use"/> spends the reaction on it, false declines and keeps
/// it. <paramref name="Unit"/> is the reactor, not the active unit.
/// </summary>
public sealed record ReactCommand(UnitId Unit, bool Use) : ICommand;
