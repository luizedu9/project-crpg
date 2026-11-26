using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Base of a spell effect in content (PROJECT_SPEC §4.5); subclasses map to Core <see cref="SpellEffect"/>s.</summary>
[GlobalClass]
public abstract partial class SpellEffectResource : Resource
{
    /// <summary>The Core effect; throws <see cref="InvalidOperationException"/> on malformed data.</summary>
    public abstract SpellEffect ToEffect();
}
