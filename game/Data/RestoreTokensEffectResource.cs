using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Restore Tokens effect content (Haste, Rulebook §10): the caster regains up to <see cref="Tokens"/> spent action
/// tokens, for Strides and weapon attacks only.
/// </summary>
[GlobalClass]
public partial class RestoreTokensEffectResource : SpellEffectResource
{
    /// <summary>Spent tokens regained at most (Haste 2).</summary>
    [Export] public int Tokens { get; set; } = 2;

    /// <inheritdoc />
    public override SpellEffect ToEffect() => new RestoreTokensEffect(Tokens);
}
