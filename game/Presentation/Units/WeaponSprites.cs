using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>Weapon id → sprite lookup for showing the weapon in hand (spec §3.12). Unknown ids have no sprite.</summary>
public sealed class WeaponSprites
{
    private readonly IReadOnlyDictionary<string, Texture2D?> _sprites;

    /// <summary>Wraps a weapon id → sprite map (from content).</summary>
    public WeaponSprites(IReadOnlyDictionary<string, Texture2D?> sprites)
    {
        _sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
    }

    /// <summary>The sprite for <paramref name="weaponId"/>, or null (unarmed, or a weapon without art).</summary>
    public Texture2D? For(string? weaponId) => weaponId is null ? null : _sprites.GetValueOrDefault(weaponId);
}
