using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>World-space layer above the units for floating numbers and ability effects. Never decides outcomes.</summary>
public partial class FeedbackLayer : Node2D
{
    /// <summary>VisualId → effect scene lookup.</summary>
    [Export] public VfxLibrary Vfx { get; set; } = null!;

    /// <summary>Color of damage numbers.</summary>
    [Export] public Color DamageColor { get; set; } = new("ff6b5e");

    /// <summary>Color of "Miss".</summary>
    [Export] public Color MissColor { get; set; } = new("c8c8c8");

    /// <summary>Color of "Critical!".</summary>
    [Export] public Color CriticalColor { get; set; } = new("ffd34e");

    /// <summary>Font size of floating text.</summary>
    [Export] public int FontSize { get; set; } = 26;

    /// <summary>Pixels floating text rises.</summary>
    [Export] public float RiseDistance { get; set; } = 48f;

    /// <summary>Seconds floating text lives.</summary>
    [Export] public float FloatSeconds { get; set; } = 0.9f;

    /// <summary>Pixels above the unit center where text starts.</summary>
    [Export] public float TextOffset { get; set; } = 30f;

    /// <summary>Floats <c>-amount</c> above <paramref name="world"/>; does not block.</summary>
    public void ShowDamage(Vector2 world, int amount) => Float(world, $"-{amount}", DamageColor);

    /// <summary>Floats "Miss" above <paramref name="world"/>; does not block.</summary>
    public void ShowMiss(Vector2 world) => Float(world, "Miss", MissColor);

    /// <summary>Floats "Critical!" above <paramref name="world"/>; does not block.</summary>
    public void ShowCritical(Vector2 world) => Float(world, "Critical!", CriticalColor);

    /// <summary>Plays the effect for <paramref name="visualId"/> between two world points and waits for impact.</summary>
    public async Task PlayEffectAsync(string visualId, Vector2 fromWorld, Vector2 toWorld)
    {
        var node = Vfx.Resolve(visualId).Instantiate();
        var effect = node as IAbilityEffect
            ?? throw new InvalidOperationException($"Effect for '{visualId}' does not implement IAbilityEffect.");
        AddChild(node);
        await effect.PlayAsync(ToLocal(fromWorld), ToLocal(toWorld));
    }

    private void Float(Vector2 world, string text, Color color) =>
        FloatingText.Spawn(this, ToLocal(world) + new Vector2(0, -TextOffset), text, color, FontSize, RiseDistance, FloatSeconds);
}
