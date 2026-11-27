using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Shift Mass effect content (Rulebook §11), on a two-target spell: the condition each target gains.</summary>
[GlobalClass]
public partial class ShiftMassEffectResource : SpellEffectResource
{
    /// <summary>The first target's condition (<c>buoyant</c>).</summary>
    [Export] public string FirstCondition { get; set; } = "buoyant";

    /// <summary>The second target's condition (<c>heavy</c>).</summary>
    [Export] public string SecondCondition { get; set; } = "heavy";

    /// <inheritdoc />
    public override SpellEffect ToEffect() => FirstCondition.Length > 0 && SecondCondition.Length > 0
        ? new ShiftMassEffect(FirstCondition, SecondCondition)
        : throw new InvalidOperationException($"Content error: {ResourcePath} needs both condition ids.");
}
