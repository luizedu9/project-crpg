using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Haste (Rulebook §10): <paramref name="Unit"/> regained <paramref name="Tokens"/> spent action tokens (for Strides and
/// weapon attacks only) and now has <paramref name="TokensAfter"/>.
/// </summary>
public sealed record TokensRestored(UnitId Unit, int Tokens, int TokensAfter) : IBattleEvent;
