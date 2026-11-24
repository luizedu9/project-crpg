namespace Crpg.Core.Magic;

/// <summary>
/// The effect of a reaction spell (<c>AbilityCost.Reaction</c>, MAGIC_SPEC §7.13). Its type decides the trigger the spell
/// answers; a reaction spell has exactly one, and other spells have none (checked at setup).
/// </summary>
public abstract record ReactionEffect : SpellEffect;
