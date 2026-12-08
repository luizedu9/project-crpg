namespace Crpg.Core.Magic;

/// <summary>
/// Distill (Rulebook §16), aimed at a cell at range 0–1: it draws Solvent from, in this order, a Poisoned unit on an
/// adjacent cell (its Poisoned ends, no roll), the Toxic Cloud on the caster's own cell (the whole connected cloud
/// disperses), or an adjacent wet cell (it dries, no steam); then the caster gains <paramref name="Amount"/> Solvent.
/// Refused (<c>NoEffect</c>) with no source there or with Solvent full.
/// </summary>
public sealed record DistillEffect(int Amount = 1) : SpellEffect;
