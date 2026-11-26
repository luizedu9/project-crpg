using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>End the acting unit's turn; the next living unit in initiative order starts (Rulebook §5).</summary>
public sealed record EndTurnCommand(UnitId Unit) : ICommand;
