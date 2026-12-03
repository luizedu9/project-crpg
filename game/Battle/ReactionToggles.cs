using Crpg.Core.Battle;
using Crpg.Core.Units;

namespace Crpg.Game.Battle;

/// <summary>
/// Which reactions the player switched off in the action bar's REACTIONS column, per unit (Rulebook §6.1). An off reaction
/// is declined without asking; everything else is asked. A UI preference, not a rule: Core never sees it.
/// </summary>
public sealed class ReactionToggles
{
    /// <summary>Key of the opportunity attack (reaction spells use their ability id).</summary>
    public const string OpportunityAttackKey = "opportunity_attack";

    private readonly HashSet<(UnitId Unit, string Key)> _off = [];

    /// <summary>The toggle key of <paramref name="reaction"/>: <see cref="OpportunityAttackKey"/> or the spell id.</summary>
    public static string KeyFor(PendingReaction reaction)
    {
        ArgumentNullException.ThrowIfNull(reaction);
        return reaction.Trigger == ReactionTrigger.OpportunityAttack ? OpportunityAttackKey : reaction.Ability.Value;
    }

    /// <summary>True when <paramref name="unit"/>'s reaction <paramref name="key"/> is switched off.</summary>
    public bool IsOff(UnitId unit, string key) => _off.Contains((unit, key));

    /// <summary>Switches <paramref name="unit"/>'s reaction <paramref name="key"/> on or off.</summary>
    public void Toggle(UnitId unit, string key)
    {
        if (!_off.Remove((unit, key)))
        {
            _off.Add((unit, key));
        }
    }

    /// <summary>Every switched-off reaction as (unit id, key), sorted (a saved game, PROJECT_SPEC §4.11).</summary>
    public IReadOnlyList<string[]> Off =>
        _off.OrderBy(o => o.Unit.Value, StringComparer.Ordinal).ThenBy(o => o.Key, StringComparer.Ordinal)
            .Select(o => new[] { o.Unit.Value, o.Key }).ToList();

    /// <summary>Toggles with the given (unit id, key) pairs switched off.</summary>
    public static ReactionToggles From(IEnumerable<string[]> off)
    {
        ArgumentNullException.ThrowIfNull(off);
        var toggles = new ReactionToggles();
        foreach (var pair in off.Where(p => p.Length == 2))
        {
            toggles._off.Add((new UnitId(pair[0]), pair[1]));
        }

        return toggles;
    }

    /// <summary>
    /// Wraps <paramref name="inner"/> (the AI policy): what it leaves to the player is declined at once when switched
    /// off, and asked otherwise.
    /// </summary>
    public ReactionPolicy Wrap(ReactionPolicy inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        return reaction => inner(reaction) ?? (IsOff(reaction.Reactor, KeyFor(reaction)) ? false : null);
    }
}
