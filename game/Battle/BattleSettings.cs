using Crpg.Game.Data;
using Godot;

namespace Crpg.Game.Battle;

/// <summary>Tunable battle-run settings (spec §6.5). Edited as <c>content/settings/battle_settings.tres</c>.</summary>
[GlobalClass]
public partial class BattleSettings : Resource
{
    /// <summary>The encounter to play (map + spawns).</summary>
    [Export] public EncounterResource Encounter { get; set; } = null!;

    /// <summary>Dice seed; 0 picks a random seed (printed at start so the battle can be replayed).</summary>
    [Export] public int Seed { get; set; }

    /// <summary>Pause before each AI command, for readability.</summary>
    [Export] public double AiThinkSeconds { get; set; } = 0.35;

    /// <summary>
    /// Period of the world clock outside combat (PROJECT_SPEC §3.15.6): one party step and one patrol tick each.
    /// </summary>
    [Export] public double WorldTickSeconds { get; set; } = 0.25;

    /// <summary>
    /// Debug: draws a running fight's combat range — the area where units outside it must join (PROJECT_SPEC §3.15.4).
    /// </summary>
    [Export] public bool ShowCombatRange { get; set; } = false;

    /// <summary>When true, the AI also plays the player's units (AI-vs-AI demo / soak runs).</summary>
    [Export] public bool PlayersAreAi { get; set; }
}
