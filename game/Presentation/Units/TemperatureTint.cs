using Godot;

namespace Crpg.Game.Presentation.Units;

/// <summary>Thermal tint colors shared by unit visuals (PROJECT_SPEC §5): blue when cold, red when hot.</summary>
public static class TemperatureTint
{
    /// <summary>Tint at the coldest value.</summary>
    public static readonly Color Cold = new(0.45f, 0.7f, 1f);

    /// <summary>Tint at the hottest value.</summary>
    public static readonly Color Hot = new(1f, 0.5f, 0.4f);

    /// <summary>Multiplier color for <paramref name="heat"/> in −1…+1 (white at 0, stronger with |heat|).</summary>
    public static Color For(float heat)
    {
        var amount = Mathf.Clamp(Mathf.Abs(heat), 0f, 1f);
        return Colors.White.Lerp(heat < 0 ? Cold : Hot, amount);
    }
}
