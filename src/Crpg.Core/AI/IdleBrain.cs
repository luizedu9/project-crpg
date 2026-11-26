using Crpg.Core.Battle.Commands;

namespace Crpg.Core.AI;

/// <summary>
/// Brain for units that do nothing (PROJECT_SPEC §4.8): Training Constructs with no weapon, innate ability or spell. It ends the
/// turn at once — never moves, never attacks.
/// </summary>
public sealed class IdleBrain : IAiBrain
{
    /// <inheritdoc />
    public ICommand ChooseNext(AiContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return new EndTurnCommand(context.Self.Id);
    }
}
