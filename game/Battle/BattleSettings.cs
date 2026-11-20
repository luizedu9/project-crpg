using Godot;

namespace Crpg.Game.Battle;

/// <summary>Tunable battle-run settings (spec §6.5). Edited as <c>content/settings/battle_settings.tres</c>.</summary>
[GlobalClass]
public partial class BattleSettings : Resource
{
    /// <summary>Dice seed; 0 picks a random seed (printed at start so the battle can be replayed).</summary>
    [Export] public int Seed { get; set; }

    /// <summary>Pause before each AI command, for readability.</summary>
    [Export] public double AiThinkSeconds { get; set; } = 0.35;

    /// <summary>When true, the AI also plays the player's units (M3 AI-vs-AI demo).</summary>
    [Export] public bool PlayersAreAi { get; set; } = true;
}
