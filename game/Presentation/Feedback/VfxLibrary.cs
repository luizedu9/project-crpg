using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>Maps ability <c>VisualId</c>s to effect scenes; unknown ids use <see cref="DefaultEffect"/> (PROJECT_SPEC §7).</summary>
[GlobalClass]
public partial class VfxLibrary : Resource
{
    /// <summary>Effect scene per visual id; each root implements <see cref="IAbilityEffect"/>.</summary>
    [Export] public Godot.Collections.Dictionary<string, PackedScene> Effects { get; set; } = new();

    /// <summary>Effect for ids not in <see cref="Effects"/>.</summary>
    [Export] public PackedScene DefaultEffect { get; set; } = null!;

    /// <summary>The scene for <paramref name="visualId"/>, or the default; throws if neither is set.</summary>
    public PackedScene Resolve(string visualId) =>
        Effects.TryGetValue(visualId, out var scene) ? scene
        : DefaultEffect ?? throw new InvalidOperationException($"No effect for '{visualId}' and no default effect.");
}
