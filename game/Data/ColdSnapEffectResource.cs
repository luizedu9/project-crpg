using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Cold Snap effect content (MAGIC_SPEC §7.20): the attacker's thermal shift (the caster pays CasterThermal).</summary>
[GlobalClass]
public partial class ColdSnapEffectResource : SpellEffectResource
{
    /// <summary>Attacker thermal shift (−3).</summary>
    [Export] public int AttackerDelta { get; set; } = -3;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => AttackerDelta != 0
        ? new ColdSnapEffect(AttackerDelta)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs a non-zero AttackerDelta.");
}
