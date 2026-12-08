namespace Crpg.Core.Magic;

/// <summary>One change to a pool, e.g. Heat −2 or Mana −4.</summary>
public readonly record struct PoolChange(PoolKind Pool, int Delta);
