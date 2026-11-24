using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Thermal Transfer effect content (MAGIC_SPEC §7.14): the most thermal moved from the caster into the target.</summary>
[GlobalClass]
public partial class ThermalTransferEffectResource : SpellEffectResource
{
    /// <summary>Most thermal moved (3).</summary>
    [Export] public int MaxAmount { get; set; } = 3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => MaxAmount > 0
        ? new ThermalTransferEffect(MaxAmount)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a positive MaxAmount.");
}
