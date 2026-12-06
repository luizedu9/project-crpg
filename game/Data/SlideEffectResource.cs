using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Slide effect content (Juggernaut's shove aside; Rulebook §10): cells slid and the collision dice.</summary>
[GlobalClass]
public partial class SlideEffectResource : SpellEffectResource
{
    /// <summary>Cells slid (Juggernaut 1).</summary>
    [Export] public int Cells { get; set; } = 1;

    /// <summary>Collision dice when the unit stops early (Juggernaut <c>1d6</c>).</summary>
    [Export] public string CollisionDamage { get; set; } = "1d4";

    /// <summary>Whether the caster's Might joins the collision (Juggernaut yes).</summary>
    [Export] public bool AddsMight { get; set; }

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Cells > 0 && DiceExpression.TryParse(CollisionDamage, out var dice)
            ? new SlideEffect(Cells, dice, AddsMight)
            : throw new InvalidOperationException(
                $"Content error: {ResourcePath} needs positive Cells and valid collision dice ('{CollisionDamage}').");
}
