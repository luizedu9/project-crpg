using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Cryo Shell effect content (Rulebook §12.3): Defense added against one enemy melee attack that would land.</summary>
[GlobalClass]
public partial class CryoShellEffectResource : SpellEffectResource
{
    /// <summary>Defense bonus against the attack (+2).</summary>
    [Export] public int DefenseBonus { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DefenseBonus > 0
        ? new CryoShellEffect(DefenseBonus)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a positive DefenseBonus.");
}
