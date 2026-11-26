using Crpg.Core.Battle.Commands;

namespace Crpg.Core.AI;

/// <summary>Chooses commands for an AI-controlled unit (PROJECT_SPEC §4.8). Never changes state itself.</summary>
public interface IAiBrain
{
    /// <summary>
    /// The next command for the active unit. Called repeatedly during its turn; must eventually return an
    /// <see cref="EndTurnCommand"/>. Returned commands must be valid.
    /// </summary>
    ICommand ChooseNext(AiContext context);
}
