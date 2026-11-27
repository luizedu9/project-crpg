using Crpg.Core.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.AI;

/// <summary>
/// How AI-controlled units answer reactions (Rulebook §6.2, PROJECT_SPEC §4.8): every offer is taken — opportunity attacks,
/// Absorb Impact, and Deflect / Accelerate Shot whenever they are offered (they are only offered when they can matter).
/// </summary>
public static class ReactionBrain
{
    /// <summary>The AI's answer to <paramref name="reaction"/>: always react.</summary>
    public static bool Decide(PendingReaction reaction)
    {
        ArgumentNullException.ThrowIfNull(reaction);
        return true;
    }

    /// <summary>
    /// A policy for <c>BattleEngine</c>: AI units (enemies, and players when <paramref name="playersAreAi"/>) answer by
    /// <see cref="Decide"/>, but decline a reaction spell they could only cast with HP (PROJECT_SPEC §4.8); player units
    /// are asked (null). <paramref name="state"/> is read when an offer comes.
    /// </summary>
    public static ReactionPolicy Policy(Func<IReadOnlyBattleState> state, bool playersAreAi)
    {
        ArgumentNullException.ThrowIfNull(state);
        return reaction =>
        {
            var battle = state();
            var reactor = battle.GetUnit(reaction.Reactor);
            if (!playersAreAi && reactor.Faction == Faction.Player)
            {
                return null;
            }

            return reactor.FindAbility(reaction.Ability)?.Spell?.Cost.Plan(reactor, battle).CastsWithHp != true
                && Decide(reaction);
        };
    }
}
