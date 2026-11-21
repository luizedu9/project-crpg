using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>Equip a carried weapon (one in hand at a time), paying the equip cost from <c>RulesConfig</c> (§3.12).</summary>
public sealed record EquipWeaponCommand(UnitId Unit, string WeaponId) : ICommand;
