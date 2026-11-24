using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Chain lightning (MAGIC_SPEC §7.26) jumped from <paramref name="From"/> to the charged unit <paramref name="To"/>;
/// <paramref name="Conducted"/> when <paramref name="To"/> is on the caster's side (no effects, only grounded).
/// </summary>
public sealed record LightningJumped(UnitId From, UnitId To, bool Conducted) : IBattleEvent;
