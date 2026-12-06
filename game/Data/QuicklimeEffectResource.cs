using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Quicklime (Rulebook §16), an area: against a Wet unit, extra <see cref="FireDamage"/> Fire (no Might) and, on a Hit, a heating
/// effect; the area's wet cells dry without steam and its oil ignites.
/// </summary>
[GlobalClass]
public partial class QuicklimeEffectResource : SpellEffectResource
{
    /// <summary>Fire dice against a Wet target (<c>1d6</c>).</summary>
    [Export] public string FireDamage { get; set; } = "1d6";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => DiceExpression.TryParse(FireDamage, out var fire)
        ? new QuicklimeEffect(fire)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs valid fire damage.");
}
