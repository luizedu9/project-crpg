using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// The spell's area burns (Rulebook §4.9, §12): Flame Line (at once, at most twice per unit) and Inferno (after its rolls).
/// </summary>
[GlobalClass]
public partial class BurnCellsEffectResource : SpellEffectResource
{
    /// <summary>Round ends the cells burn (2).</summary>
    [Export] public int Rounds { get; set; } = 2;

    /// <summary>The units standing on the cells take the burning effect at once (Flame Line).</summary>
    [Export] public bool BurnsNow { get; set; }

    /// <summary>Most times a unit takes the burning effect from these cells (Flame Line 2); 0 = no limit.</summary>
    [Export] public int MaxBurns { get; set; }

    /// <inheritdoc />
    public override SpellEffect ToEffect() => Rounds > 0 && MaxBurns >= 0
        ? new BurnCellsEffect(Rounds, BurnsNow, MaxBurns)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs positive Rounds and no negative MaxBurns.");
}
