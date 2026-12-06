using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Refine and Crystallize (Rulebook §16): the caster gains <see cref="Amount"/> of <see cref="Component"/>.</summary>
[GlobalClass]
public partial class GainComponentEffectResource : SpellEffectResource
{
    /// <summary>The component gained: Catalyst (Refine) or Precipitate (Crystallize).</summary>
    [Export] public PoolKind Component { get; set; } = PoolKind.Catalyst;

    /// <summary>How many (1).</summary>
    [Export] public int Amount { get; set; } = 1;

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        Amount > 0 && Component is PoolKind.Catalyst or PoolKind.Solvent or PoolKind.Precipitate
            ? new GainComponentEffect(Component, Amount)
            : throw new InvalidOperationException($"Content error: {ResourcePath} needs a component and an amount.");
}
