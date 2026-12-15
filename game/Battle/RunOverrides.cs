using Crpg.Game.Data;
using Godot;

namespace Crpg.Game.Battle;

/// <summary>
/// Overrides of <see cref="BattleSettings"/> for one run, read from the command line after <c>--</c> (headless test runs
/// use them so they never edit <c>battle_settings.tres</c>):
/// <c>--encounter=res://content/encounters/x.tres</c>, <c>--players-ai</c>, <c>--seed=N</c>, <c>--campaign</c> (start the
/// campaign, at <c>--encounter</c>'s map when given), <c>--check-saves[=folder]</c> (check the saves and quit,
/// PROJECT_SPEC §4.11).
/// </summary>
/// <param name="EncounterPath">Encounter resource to load instead of the settings' one; null = keep.</param>
/// <param name="PlayersAreAi">True forces AI-controlled heroes; null = keep the setting.</param>
/// <param name="Seed">Dice seed to use instead of the setting; null = keep.</param>
/// <param name="Campaign">True starts the campaign (Rulebook §18) instead of a single encounter.</param>
/// <param name="CheckSaves">The saves folder to check (<see cref="SaveCheck"/>; "" = the player's saves); null = play.</param>
public sealed record RunOverrides(
    string? EncounterPath, bool? PlayersAreAi, int? Seed, bool Campaign = false, string? CheckSaves = null)
{
    /// <summary>Parses user arguments (unknown ones are ignored).</summary>
    public static RunOverrides Parse(IEnumerable<string> args)
    {
        string? encounter = null;
        bool? ai = null;
        int? seed = null;
        var campaign = false;
        string? checkSaves = null;
        foreach (var arg in args)
        {
            if (arg.StartsWith("--encounter=", StringComparison.Ordinal))
            {
                encounter = arg["--encounter=".Length..];
            }
            else if (arg == "--players-ai")
            {
                ai = true;
            }
            else if (arg == "--campaign")
            {
                campaign = true;
            }
            else if (arg == "--check-saves" || arg.StartsWith("--check-saves=", StringComparison.Ordinal))
            {
                checkSaves = arg.Length > "--check-saves=".Length ? arg["--check-saves=".Length..] : "";
            }
            else if (arg.StartsWith("--seed=", StringComparison.Ordinal) && int.TryParse(arg["--seed=".Length..], out var n))
            {
                seed = n;
            }
        }

        return new RunOverrides(encounter, ai, seed, campaign, checkSaves);
    }

    /// <summary>The overrides passed to this run (<c>OS.GetCmdlineUserArgs</c>).</summary>
    public static RunOverrides FromCommandLine() => Parse(OS.GetCmdlineUserArgs());

    /// <summary>
    /// The encounter to play: the one picked on the main menu (<see cref="BattleLaunch.EncounterPath"/>), else the
    /// override (either is loaded and throws if missing), else the settings' one.
    /// </summary>
    public EncounterResource Encounter(BattleSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var path = BattleLaunch.EncounterPath ?? EncounterPath;
        if (path is null)
        {
            return settings.Encounter ?? throw new InvalidOperationException("BattleSettings has no Encounter.");
        }

        return GD.Load<EncounterResource>(path)
            ?? throw new InvalidOperationException($"No encounter at '{path}'.");
    }
}
