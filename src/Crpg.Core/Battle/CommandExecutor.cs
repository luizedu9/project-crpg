using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Applies already-validated commands to <see cref="BattleState"/> and records the events.</summary>
internal sealed class CommandExecutor
{
    private readonly BattleState _state;
    private readonly CommandValidator _validator;
    private readonly IDiceRoller _dice;

    internal CommandExecutor(BattleState state, CommandValidator validator, IDiceRoller dice)
    {
        _state = state;
        _validator = validator;
        _dice = dice;
    }

    /// <summary>Rolls initiative and starts round 1 and the first turn.</summary>
    internal IReadOnlyList<IBattleEvent> Start()
    {
        var order = TurnOrder.Roll(_state.Units, _dice, _state.Rules);
        _state.SetInitiative(order);
        _state.Phase = BattlePhase.InProgress;
        _state.Round = 1;
        _state.ActiveIndex = 0;
        var events = new List<IBattleEvent> { new BattleStarted(order), new RoundStarted(1) };
        StartTurn(events);
        return events;
    }

    /// <summary>Executes a command that <see cref="CommandValidator"/> accepted.</summary>
    internal IReadOnlyList<IBattleEvent> Execute(ICommand command)
    {
        var events = new List<IBattleEvent>();
        var unit = _state.GetUnit(command.Unit);
        switch (command)
        {
            case MoveCommand move:
                Move(unit, move, events);
                break;
            case UseAbilityCommand use:
                UseAbility(unit, use, events);
                break;
            case EquipWeaponCommand equip:
                Equip(unit, equip, events);
                break;
            case EndTurnCommand:
                events.Add(new TurnEnded(unit.Id));
                AdvanceTurn(events);
                break;
            default:
                throw new ArgumentException($"Unknown command type {command.GetType().Name}.", nameof(command));
        }

        return events;
    }

    private void Move(Unit unit, MoveCommand move, List<IBattleEvent> events)
    {
        var path = _validator.Reachable(unit).PathTo(move.Destination);
        unit.Position = path.Destination;
        unit.Resources = unit.Resources with
        {
            MovePoints = unit.Resources.MovePoints - path.Cost,
            DiagonalParity = path.EndParity,
        };
        events.Add(new UnitMoved(unit.Id, path.Cells, path.Cost));
    }

    private void Equip(Unit unit, EquipWeaponCommand equip, List<IBattleEvent> events)
    {
        var weapon = unit.FindWeapon(equip.WeaponId)
            ?? throw new InvalidOperationException($"Validated weapon '{equip.WeaponId}' is missing.");
        unit.Resources = unit.Resources with
        {
            Actions = unit.Resources.Actions - _state.Rules.EquipActionCost,
            MovePoints = unit.Resources.MovePoints - _state.Rules.EquipMoveCost,
        };
        unit.EquippedWeapon = weapon;
        events.Add(new WeaponEquipped(unit.Id, weapon.Id));
    }

    private void UseAbility(Unit user, UseAbilityCommand use, List<IBattleEvent> events)
    {
        var ability = user.FindAbility(use.Ability)
            ?? throw new InvalidOperationException($"Validated ability '{use.Ability}' is missing.");
        var weapon = user.EquippedWeapon;
        user.Resources = user.Resources with { Actions = user.Resources.Actions - 1 };
        events.Add(new AbilityUsed(user.Id, ability.Id, use.Target, ability.VisualId));
        if (ability.ConsumesWeapon && weapon is not null && weapon.Abilities.Contains(ability))
        {
            user.RemoveWeapon(weapon);
            events.Add(new WeaponLost(user.Id, weapon.Id));
        }

        if (!ability.IsAttack || _state.UnitAt(use.Target) is not { } target)
        {
            return;
        }

        var outcome = AttackResolver.Resolve(ability, target.ArmorClass, _dice, _state.Rules);
        events.Add(new AttackRolled(
            user.Id, target.Id, outcome.NaturalRoll, outcome.Total, target.ArmorClass, outcome.Hit, outcome.Critical));
        if (!outcome.Hit)
        {
            return;
        }

        target.Hp = Math.Max(0, target.Hp - outcome.Damage);
        events.Add(new DamageDealt(target.Id, outcome.Damage, ability.DamageType, target.Hp));
        if (!target.IsAlive)
        {
            target.Resources = TurnResources.None;
            events.Add(new UnitDefeated(target.Id));
            CheckVictory(events);
        }
    }

    private void CheckVictory(List<IBattleEvent> events)
    {
        var standing = _state.Units.Where(u => u.IsAlive).Select(u => u.Faction).Distinct().ToList();
        if (standing.Count != 1)
        {
            return;
        }

        _state.Phase = BattlePhase.Ended;
        _state.Winner = standing[0];
        events.Add(new BattleEnded(standing[0]));
    }

    private void AdvanceTurn(List<IBattleEvent> events)
    {
        var active = _state.GetUnit(_state.Initiative[_state.ActiveIndex]);
        active.Resources = TurnResources.None;
        var count = _state.Initiative.Count;
        for (var step = 1; step <= count; step++)
        {
            if (_state.ActiveIndex + step == count)
            {
                _state.Round++;
                events.Add(new RoundStarted(_state.Round));
            }

            var index = (_state.ActiveIndex + step) % count;
            if (_state.GetUnit(_state.Initiative[index]).IsAlive)
            {
                _state.ActiveIndex = index;
                StartTurn(events);
                return;
            }
        }

        throw new InvalidOperationException("No living unit to take the next turn.");
    }

    private void StartTurn(List<IBattleEvent> events)
    {
        var unit = _state.GetUnit(_state.Initiative[_state.ActiveIndex]);
        unit.Resources = TurnResources.ForTurnStart(unit.Definition.Speed, _state.Rules.ActionsPerTurn);
        events.Add(new TurnStarted(unit.Id));
    }
}
