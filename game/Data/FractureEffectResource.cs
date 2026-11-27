using Crpg.Core.Dice;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Fracture effect content (Rulebook §16): the object takes <see cref="ObjectDamage"/>, every unit beside it is rolled
/// against for <see cref="BurstDamage"/> (both + Might); only objects with an id in <see cref="Objects"/> can be targeted.
/// </summary>
[GlobalClass]
public partial class FractureEffectResource : SpellEffectResource
{
    /// <summary>Damage dice to the object (<c>2d6</c>).</summary>
    [Export] public string ObjectDamage { get; set; } = "2d6";

    /// <summary>Damage dice to each unit within 1 of it (<c>2d6</c>).</summary>
    [Export] public string BurstDamage { get; set; } = "2d6";

    /// <summary>Object content ids it can target.</summary>
    [Export] public string[] Objects { get; set; } = ["stone_pillar", "stone_wall", "cryo_barrier"];

    /// <inheritdoc />
    public override SpellEffect ToEffect() =>
        DiceExpression.TryParse(ObjectDamage, out var hit) && DiceExpression.TryParse(BurstDamage, out var burst)
            && Objects.Length > 0
            ? new FractureEffect(hit, burst, Objects)
            : throw new InvalidOperationException($"Content error: {ResourcePath} needs damage dice and object ids.");
}
