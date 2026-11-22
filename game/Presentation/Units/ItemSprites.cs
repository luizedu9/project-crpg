using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>Item id → sprite (content); weapons use it in the holder's hand, the inventory as icons.</summary>
public sealed class ItemSprites
{
    private readonly IReadOnlyDictionary<string, Texture2D?> _sprites;

    /// <summary>Wraps an item id → sprite map (from content).</summary>
    public ItemSprites(IReadOnlyDictionary<string, Texture2D?> sprites)
    {
        _sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
    }

    /// <summary>The sprite for <paramref name="itemId"/>, or null (nothing, or an item without art).</summary>
    public Texture2D? For(string? itemId) => itemId is null ? null : _sprites.GetValueOrDefault(itemId);
}
