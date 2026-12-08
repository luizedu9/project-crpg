using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Validation;

/// <summary>The single validator for every command, used by previews and execution alike (Rulebook §5, PROJECT_SPEC §3.3).</summary>
internal sealed class CommandValidator
{
    private readonly BattleState _state;

    internal CommandValidator(BattleState state)
    {
        _state = state;
    }

    /// <summary>Checks <paramref name="command"/> against the current state without changing it.</summary>
    internal ValidationResult Validate(ICommand command) => command switch
    {
        null => throw new ArgumentNullException(nameof(command)),
        ReactCommand react => ValidateReact(react),
        _ when _state.Pending is not null => ValidationResult.Fail(ValidationReason.ReactionPending),
        MoveCommand move => ValidateMove(move),
        UseAbilityCommand use => ValidateAbility(use),
        EquipItemCommand equip => ValidateEquip(equip),
        UnequipItemCommand unequip => ValidateUnequip(unequip),
        UseItemCommand use => ValidateUseItem(use),
        EndTurnCommand end => ValidateActor(end.Unit, out _),
        WorldTickCommand tick => ValidateWorldTick(tick),
        SneakCommand sneak => ValidateSneak(sneak),
        CollectDropCommand collect => ValidateCollect(collect),
        BuyItemCommand buy => ValidateBuy(buy),
        GiveItemCommand give => ValidateGive(give),
        GiveGoldCommand gold => ValidateGiveGold(gold),
        CheatCommand cheat => new ValidationResult(Cheats.Validate(_state, cheat)),
        _ => throw new ArgumentException($"Unknown command type {command.GetType().Name}.", nameof(command)),
    };

    /// <summary>
    /// Cells <paramref name="unit"/> can walk to this turn with its current Stride action's points and its tokens
    /// (Rulebook §4.3, <see cref="StrideSteps"/>), on the current map (objects count as walls; Press's heavy ground costs double, a
    /// walk stops on oil — unless the unit ignores ground states; Rulebook §4.9).
    /// </summary>
    internal ReachableArea Reachable(Unit unit)
    {
        var resources = unit.Resources;
        var stride = Magic.Tailwind.StrideOf(_state, unit); // Slipstream's tailwind (Rulebook §13)
        var multiplier = _state.Rules.Terrain.HeavyGroundCostMultiplier;
        return new Pathfinder(_state.Map, unit.IgnoresGroundStates, multiplier).FindReachable(
                unit.Position,
                StrideSteps.Budget(resources, stride),
                cell => _state.UnitAt(cell) is { } other && other.Id != unit.Id,
                resources.DiagonalParity)
            .Filter(path => StrideSteps.Fits(
                resources, stride, path.Cells, _state.Map, unit.IgnoresGroundStates, multiplier));
    }

    /// <summary>
    /// Darkness (Rulebook §4.9): a unit outside it can't target a unit inside it beyond melee reach — an area aimed at a
    /// unit too (Blinding Flash), except Flare (§15). Areas aimed at a cell still reach inside; a unit inside sees out.
    /// </summary>
    private bool HiddenInDarkness(Unit unit, AbilityDefinition ability, GridPos target) =>
        (ability.Spell?.Area is null || ability.TargetRule is not (TargetRule.Cell or TargetRule.Self))
        && !FlaresIntoDarkness(ability, target) && Octagonal.Distance(unit.Position, target) > 1
        && _state.UnitAt(target) is { } held && held.Id != unit.Id
        && _state.IsDark(target) && !_state.IsDark(unit.Position);

    /// <summary>
    /// Veiled (Rulebook §15): an enemy farther than the veil's reach (1) can't target its holder directly — a single
    /// target, a second target, or the unit an area spell is aimed at (Flare). Areas aimed at a cell still reach it.
    /// </summary>
    private bool Veiled(Unit unit, AbilityDefinition ability, GridPos target) =>
        (ability.Spell?.Area is null || ability.TargetRule is not (TargetRule.Cell or TargetRule.Self))
        && _state.UnitAt(target) is { } held && held.Faction != unit.Faction
        && Conditions.ConditionRules.VeilReach(held.Conditions) is { } reach
        && Octagonal.Distance(unit.Position, target) > reach;

    /// <summary>Flare (Rulebook §15) needs no line of sight to a target standing in darkness.</summary>
    private bool FlaresIntoDarkness(AbilityDefinition ability, GridPos target) =>
        ability.Spell?.Effects.Any(e => e is Magic.FlareEffect { SeesIntoDarkness: true }) == true
        && _state.IsDark(target);

    /// <summary>
    /// Levitated (Rulebook §7): a melee attack — a melee weapon, unarmed or natural attack, or a melee spell aimed at a
    /// unit it rolls against (never an area) — by a unit that can't make melee attacks, or at one that can't receive them.
    /// </summary>
    private bool LevitatedMelee(Unit unit, AbilityDefinition ability, GridPos target)
    {
        if (ability.Delivery != Delivery.Melee || ability.Spell?.Area is not null || ability.IsAid
            || _state.UnitAt(target) is not { } struck || struck.Id == unit.Id
            || (ability.IsSpell && !Magic.SpellExecutor.Rolls(unit, struck, ability, inArea: false)))
        {
            return false;
        }

        return !Conditions.ConditionRules.AllowsMeleeAttacks(unit.Conditions)
            || !Conditions.ConditionRules.AllowsMeleeAttacks(struck.Conditions);
    }

    private ValidationResult ValidateActor(UnitId id, out Unit unit)
    {
        unit = null!;
        if (_state.Phase == BattlePhase.NotStarted)
        {
            return ValidationResult.Fail(ValidationReason.BattleNotStarted);
        }

        if (_state.Phase == BattlePhase.Ended)
        {
            return ValidationResult.Fail(ValidationReason.BattleOver);
        }

        if (_state.FindUnit(id) is not { } found)
        {
            return ValidationResult.Fail(ValidationReason.UnknownUnit);
        }

        unit = found;
        if (!unit.IsAlive)
        {
            return ValidationResult.Fail(ValidationReason.UnitDefeated);
        }

        if (_state.Phase == BattlePhase.Exploring)
        {
            return ValidationResult.Fail(ValidationReason.NotInCombat);
        }

        return _state.ActiveUnit == id ? ValidationResult.Ok : ValidationResult.Fail(ValidationReason.NotYourTurn);
    }

    /// <summary>
    /// The actor of an equip / unequip / item use: on its turn in combat, or any living party member while exploring (free
    /// then, Rulebook §8.1, §18).
    /// </summary>
    private ValidationResult ValidateItemActor(UnitId id, out Unit unit)
    {
        var actor = ValidateActor(id, out unit);
        return actor.Reason != ValidationReason.NotInCombat ? actor
            : unit.Faction == Faction.Player ? ValidationResult.Ok
            : ValidationResult.Fail(ValidationReason.NotInParty);
    }

    /// <summary>Whether the cost checks apply: not while exploring, where equipping is free.</summary>
    private bool PaysCosts => _state.Phase != BattlePhase.Exploring;

    /// <summary>
    /// A world tick (PROJECT_SPEC §4.7, Rulebook §18): any time after <c>Start()</c> until the end, from a living party member.
    /// A <see cref="WorldTickCommand.Destination"/> only while exploring (<c>InCombat</c> otherwise): its own cell, or a
    /// free walkable cell it can reach (party members don't block it).
    /// </summary>
    private ValidationResult ValidateWorldTick(WorldTickCommand tick)
    {
        var reason = _state.Phase switch
        {
            BattlePhase.NotStarted => ValidationReason.BattleNotStarted,
            BattlePhase.Ended => ValidationReason.BattleOver,
            _ => ValidationReason.None,
        };
        if (reason != ValidationReason.None)
        {
            return ValidationResult.Fail(reason);
        }

        if (_state.FindUnit(tick.Unit) is not { } unit)
        {
            return ValidationResult.Fail(ValidationReason.UnknownUnit);
        }

        reason = !unit.IsAlive ? ValidationReason.UnitDefeated
            : unit.Faction != Faction.Player || unit.IsObject ? ValidationReason.NotInParty
            : tick.Solo is { } solo ? ValidateSolo(tick, solo)
            : tick.Destination is not { } destination ? ValidationReason.None
            : WalkReason(unit, destination);
        return new ValidationResult(reason);
    }

    /// <summary>
    /// An unlinked tick (Rulebook §18): no party destination, each hero once, each a living hero outside combat in an
    /// exploration encounter with a destination it can walk to.
    /// </summary>
    private ValidationReason ValidateSolo(WorldTickCommand tick, IReadOnlyList<SoloWalk> solo)
    {
        if (tick.Destination is not null || solo.Select(w => w.Unit).Distinct().Count() != solo.Count)
        {
            return ValidationReason.InvalidWalkers;
        }

        foreach (var walk in solo)
        {
            var reason = _state.FindUnit(walk.Unit) is not { } walker ? ValidationReason.UnknownUnit
                : !walker.IsAlive ? ValidationReason.UnitDefeated
                : walker.Faction != Faction.Player || walker.IsObject ? ValidationReason.NotInParty
                : WalkReason(walker, walk.Destination);
            if (reason != ValidationReason.None)
            {
                return reason;
            }
        }

        return ValidationReason.None;
    }

    /// <summary>
    /// Whether <paramref name="unit"/> may walk to <paramref name="destination"/> outside combat: in an exploration
    /// encounter, not fighting; its own cell, or a free walkable cell it can reach (party members don't block it).
    /// </summary>
    private ValidationReason WalkReason(Unit unit, GridPos destination) =>
        _state.Mode != BattleMode.Exploration || _state.IsCombatant(unit.Id) ? ValidationReason.InCombat
        : destination == unit.Position ? ValidationReason.None
        : !_state.Map.Contains(destination) ? ValidationReason.OutsideMap
        : !_state.Map.IsWalkable(destination) ? ValidationReason.NotWalkable
        : _state.UnitAt(destination) is not null ? ValidationReason.Occupied
        : !ExplorationSteps.Reachable(_state, unit).CanReach(destination) ? ValidationReason.Unreachable
        : ValidationReason.None;

    /// <summary>
    /// Stealth (Rulebook §18): in an exploration encounter, after <c>Start()</c> and before the end, from a living hero
    /// outside combat.
    /// </summary>
    private ValidationResult ValidateSneak(SneakCommand sneak)
    {
        var reason = _state.Phase switch
        {
            BattlePhase.NotStarted => ValidationReason.BattleNotStarted,
            BattlePhase.Ended => ValidationReason.BattleOver,
            _ => ValidationReason.None,
        };
        reason = reason != ValidationReason.None ? reason
            : _state.FindUnit(sneak.Unit) is not { } unit ? ValidationReason.UnknownUnit
            : !unit.IsAlive ? ValidationReason.UnitDefeated
            : unit.Faction != Faction.Player || unit.IsObject ? ValidationReason.NotInParty
            : _state.Mode != BattleMode.Exploration || _state.IsCombatant(unit.Id) ? ValidationReason.InCombat
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>A reaction answer: only while one is pending, and only from its reactor (Rulebook §6.1).</summary>
    private ValidationResult ValidateReact(ReactCommand react) =>
        _state.PendingGroup is not { } group ? ValidationResult.Fail(ValidationReason.NoReactionPending)
        : !group.Reactors.Contains(react.Unit) ? ValidationResult.Fail(ValidationReason.NotYourReaction)
        : react.Taken is { } taken && !group.IsValidChoice(taken) ? ValidationResult.Fail(ValidationReason.InvalidReactionChoice)
        : ValidationResult.Ok;

    private ValidationResult ValidateMove(MoveCommand move)
    {
        var actor = ValidateActor(move.Unit, out var unit);
        var destination = move.Destination;
        var reason = actor.Reason;
        if (actor.IsValid)
        {
            reason = !_state.Map.Contains(destination) ? ValidationReason.OutsideMap
                : destination == unit.Position ? ValidationReason.AlreadyThere
                : !_state.Map.IsWalkable(destination) ? ValidationReason.NotWalkable
                : _state.UnitAt(destination) is not null ? ValidationReason.Occupied
                : unit.Resources is { MovePoints: 0, Tokens: 0 } ? ValidationReason.NoTokensLeft
                : !Reachable(unit).CanReach(destination) ? ValidationReason.Unreachable
                : ValidationReason.None;
        }

        return new ValidationResult(reason);
    }

    private ValidationResult ValidateAbility(UseAbilityCommand use)
    {
        var actor = ValidateActor(use.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        if (unit.FindAbility(use.Ability) is not { } ability)
        {
            return ValidationResult.Fail(ValidationReason.UnknownAbility);
        }

        var target = use.Target;
        var reason = ability.IsReaction ? ValidationReason.ReactionOnly
            : (ability.IsAttack ? unit.Resources.Tokens : unit.Resources.FreeTokens) < unit.TokenCost(ability, _state)
                ? ValidationReason.NoTokensLeft // Haste's restored tokens pay only Strides and weapon attacks (§10)
            : ability.Ammunition is { } ammo && !unit.Inventory.HasAmmunition(ammo) ? ValidationReason.NoAmmunition
            : ability.IsSpell && Magic.Waves.IsSilenced(_state, unit) ? ValidationReason.Silenced // Rulebook §15
            : ability.IsSpell && PaysCosts && _state.Rules.Magic.SpellOncePerTurn
                && unit.Resources.HasCast(ability.Id)
                ? ValidationReason.SpellAlreadyCast // each spell once per turn (Rulebook §9.2)
            : ability.Delivery == Delivery.Ranged && ability.Spell is not { Sound: true } // sound: cast while Blind (§15)
                && !Conditions.ConditionRules.AllowsRangedAttacks(unit.Conditions)
                ? ValidationReason.Blinded
            : !_state.Map.Contains(target) ? ValidationReason.OutsideMap
            : !AbilityTargeting.IsInRange(ability, unit.Position, target) ? ValidationReason.OutOfRange
            : !MatchesTargetRule(unit, ability.TargetRule, target) ? ValidationReason.InvalidTarget
            : ability.RequiresLineOfSight && !FlaresIntoDarkness(ability, target)
                && !LineOfSight.HasLineOfSight(_state.MapFor(ability), unit.Position, target)
                ? ValidationReason.NoLineOfSight
            : HiddenInDarkness(unit, ability, target) ? ValidationReason.TargetInDarkness
            : Veiled(unit, ability, target) ? ValidationReason.TargetVeiled
            : LevitatedMelee(unit, ability, target) ? ValidationReason.Levitated
            : ability.Spell is { } ball && ball.Effects.Any(e => e is Magic.BallLightningEffect)
                && (_state.UnitAt(target) is not null || !_state.Map.IsWalkable(target)
                    || _state.AreaEffects.Has(target, Terrain.AreaEffect.BallLightning))
                ? ValidationReason.InvalidTarget // Ball Lightning: an empty cell with no orb (Rulebook §14)
            : ability.Spell is { } distill && distill.Effects.Any(e => e is Magic.DistillEffect)
                && Magic.Chemistry.Source(_state, unit, target) == Magic.Chemistry.DistillSource.None
                ? ValidationReason.InvalidTarget // Distill: a Poisoned unit, your cloud or water (Rulebook §16)
            : ability.Spell is { } refill
                && refill.Effects.Where(e => e is Magic.GainComponentEffect or Magic.DistillEffect)
                    .Any(e => !Magic.Chemistry.CanGain(
                        unit, e is Magic.GainComponentEffect g ? g.Component : Magic.PoolKind.Solvent))
                ? ValidationReason.NoEffect // Refine, Crystallize, Distill with that component full (Rulebook §16)
            : ability.Spell is { } strike && strike.Effects.Any(e => e is Magic.MomentumStrikeEffect or Magic.WeaponStrikeEffect or Magic.DashEffect)
                && OpportunityAttacks.MeleeWeaponAttack(unit, _state.Rules) is null ? ValidationReason.NoMeleeAttack
            : ability.Spell is { } juggernaut && juggernaut.Effects.OfType<Magic.ChargeEffect>().FirstOrDefault() is { } charge
                && Magic.SpellMoves.ChargePath(_state, unit, target, charge.Cells) is null
                ? ValidationReason.InvalidDestination // Juggernaut (Rulebook §10)
            : ability.Spell is { } dashing && dashing.Effects.OfType<Magic.DashEffect>().FirstOrDefault() is { } dash
                && (_state.UnitAt(target) is not { } struck
                    || Magic.SpellMoves.DashPath(_state, unit, struck, dash.Cells) is null)
                ? ValidationReason.InvalidDestination // Dash Strike: a straight, clear line (Rulebook §10)
            : ability.Spell is { ChoosesUnits: true }
                && Magic.CellChoices.ChosenUnits(_state, unit, ability, target, use.Chosen ?? []).Count == 0
                && use.Chosen is not { Count: > 0 }
                ? ValidationReason.NoEffect // Levitate, Drop: no enemy to affect and none chosen (Rulebook §11)
            : ability.Spell is { TargetCondition: not null } required && _state.UnitAt(target) is { } held
                && !Magic.Lightning.MeetsTargetCondition(required, held) ? ValidationReason.TargetLacksCondition
            : ability.Spell is { } siphon && siphon.Effects.Any(e => e is Magic.SiphonHeatEffect)
                && !CanSiphon(target) ? ValidationReason.InvalidTarget // Siphon Heat (Rulebook §12)
            : ability.Aid == AidKind.Stabilize && _state.UnitAt(target) is { IsStabilized: true }
                ? ValidationReason.AlreadyStabilized // Rulebook §3.3
            : ability.Aid == AidKind.Administer && CommandExecutor.BiggestSalve(unit) is null ? ValidationReason.NoSalve
            : ability.Spell is { } spell ? SecondTargetReason(unit, ability, spell, use) is var second
                && second != ValidationReason.None ? second
                : ChosenCellsReason(unit, ability, spell, use) is var chosen && chosen != ValidationReason.None ? chosen
                : Magic.Transmutation.Reason(_state, unit, ability, spell, target, use.Option, use.Chosen ?? []) is var
                    transmuted && transmuted != ValidationReason.None ? transmuted // Rulebook §17
                : spell.PlanCost(unit, _state, [], _state.UnitAt(target), Magic.Waves.AreaUnits(_state, ability, unit, target))
                    .Reason
            : use.Chosen is { Count: > 0 } ? ValidationReason.InvalidChosenCell
            : use.Option is not null ? ValidationReason.InvalidOption
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>
    /// A spell with a second target (Conduit Line, Forked Spark; Rulebook §14): it must be given, inside the map,
    /// another unit than the first, in range, matching the target rule, in the caster's sight, with the spell's target
    /// condition, within its pair range of the first (Forked Spark) and, for lightning, in sight of the first. <see cref="ValidationReason.None"/> for other spells.
    /// </summary>
    private ValidationReason SecondTargetReason(
        Unit unit, AbilityDefinition ability, Magic.SpellDefinition spell, UseAbilityCommand use)
    {
        if (Magic.SpellMoves.PicksDestination(spell))
        {
            // Arc Step (Rulebook §14): the landing picked beside the target
            return use.SecondTarget is not { } to ? ValidationReason.SecondTargetMissing
                : _state.UnitAt(use.Target) is not { } carried
                    || Magic.SpellMoves.Path(_state, unit, spell, carried, to) is null
                    ? ValidationReason.InvalidDestination
                : ValidationReason.None;
        }

        if (!spell.SecondTarget)
        {
            return ValidationReason.None;
        }

        if (use.SecondTarget is not { } second)
        {
            return ValidationReason.SecondTargetMissing;
        }

        return !_state.Map.Contains(second) ? ValidationReason.OutsideMap
            : second == use.Target ? ValidationReason.InvalidTarget
            : !AbilityTargeting.IsInRange(ability, unit.Position, second) ? ValidationReason.OutOfRange
            : !MatchesTargetRule(unit, ability.TargetRule, second) || _state.UnitAt(second) is not { } other
                ? ValidationReason.InvalidTarget
            : ability.RequiresLineOfSight && !LineOfSight.HasLineOfSight(_state.MapFor(ability.Delivery), unit.Position, second)
                ? ValidationReason.NoLineOfSight
            : Veiled(unit, ability, second) ? ValidationReason.TargetVeiled
            : !Magic.Lightning.MeetsTargetCondition(spell, other) ? ValidationReason.TargetLacksCondition
            : spell.PairRange > 0 && Octagonal.Distance(use.Target, second) > spell.PairRange ? ValidationReason.TargetsTooFar
            : spell.Conductor is not null && !LineOfSight.HasLineOfSight(_state.Map, use.Target, second)
                ? ValidationReason.TargetsOutOfSight
            : ValidationReason.None;
    }

    /// <summary>
    /// The cells a spell lets its caster pick (<see cref="Magic.CellChoices"/>: Flashpoint's wet cells to boil, Rulebook
    /// §12; Wind's clouds, §13; a Draw's Charged units, §9.7; Transmutation's cells, §17): at most <see cref="Magic.CellChoices.Max"/>,
    /// distinct, each one of <see cref="Magic.CellChoices.Cells"/>. None given is always fine; a spell without a choice
    /// takes none.
    /// </summary>
    private ValidationReason ChosenCellsReason(
        Unit unit, AbilityDefinition ability, Magic.SpellDefinition spell, UseAbilityCommand use)
    {
        if (use.Chosen is not { Count: > 0 } chosen)
        {
            return ValidationReason.None;
        }

        var cells = Magic.CellChoices.Cells(_state, unit, ability, use.Target, use.Option);
        return chosen.Count > Magic.CellChoices.Max(_state, unit, spell) || chosen.Distinct().Count() != chosen.Count
            || chosen.Any(c => !cells.Contains(c))
            ? ValidationReason.InvalidChosenCell
            : ValidationReason.None;
    }

    /// <summary>
    /// Collecting a drop (Rulebook §8.6, §18): only while exploring (<c>InCombat</c> during a combat), by a living hero, a
    /// drop still on the ground.
    /// </summary>
    private ValidationResult ValidateCollect(CollectDropCommand collect)
    {
        var reason = _state.Phase switch
        {
            BattlePhase.NotStarted => ValidationReason.BattleNotStarted,
            BattlePhase.Ended => ValidationReason.BattleOver,
            BattlePhase.InProgress => ValidationReason.InCombat,
            _ => ValidationReason.None,
        };
        reason = reason != ValidationReason.None ? reason
            : _state.FindUnit(collect.Unit) is not { } unit ? ValidationReason.UnknownUnit
            : !unit.IsAlive ? ValidationReason.UnitDefeated
            : unit.Faction != Faction.Player || unit.IsObject ? ValidationReason.NotInParty
            : _state.Drops.All(d => d.Id != collect.Drop) ? ValidationReason.NoSuchDrop
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>
    /// Why a hero can't trade now (Rulebook §8.1, §8.7): only while exploring — never during a combat — and only a living
    /// party member; <see cref="ValidationReason.None"/> when it can.
    /// </summary>
    private ValidationReason TraderReason(UnitId id, out Unit? unit)
    {
        unit = _state.FindUnit(id);
        return _state.Phase switch
        {
            BattlePhase.NotStarted => ValidationReason.BattleNotStarted,
            BattlePhase.Ended => ValidationReason.BattleOver,
            BattlePhase.InProgress => ValidationReason.InCombat,
            _ when unit is null => ValidationReason.UnknownUnit,
            _ when !unit.IsAlive => ValidationReason.UnitDefeated,
            _ when unit.Faction != Faction.Player || unit.IsObject => ValidationReason.NotInParty,
            _ => ValidationReason.None,
        };
    }

    /// <summary>A buy (Rulebook §8.7): a hero, a living vendor selling the item with stock left, enough gold.</summary>
    private ValidationResult ValidateBuy(BuyItemCommand buy)
    {
        var reason = TraderReason(buy.Unit, out var unit);
        var vendor = _state.FindUnit(buy.Vendor);
        var offer = vendor?.Definition.Shop.FirstOrDefault(o => o.Id == buy.ItemId);
        reason = reason != ValidationReason.None ? reason
            : vendor is not { IsVendor: true, IsAlive: true } ? ValidationReason.NotAVendor
            : offer is null ? ValidationReason.NotForSale
            : vendor.StockOf(offer.Id) < 1 ? ValidationReason.SoldOut
            : unit!.Inventory.Gold < offer.Price ? ValidationReason.NotEnoughGold
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>Why <paramref name="recipient"/> can't receive from <paramref name="giver"/>: another living hero only.</summary>
    private ValidationReason RecipientReason(UnitId giver, UnitId recipient) =>
        recipient == giver || _state.FindUnit(recipient) is not { IsAlive: true, IsObject: false, Faction: Faction.Player }
            ? ValidationReason.InvalidRecipient
            : ValidationReason.None;

    /// <summary>Handing a bag item to another hero (Rulebook §8.1): while exploring; the bag holds that many.</summary>
    private ValidationResult ValidateGive(GiveItemCommand give)
    {
        var reason = TraderReason(give.Unit, out var unit);
        reason = reason != ValidationReason.None ? reason
            : RecipientReason(give.Unit, give.Recipient) is var to and not ValidationReason.None ? to
            : unit!.Inventory.FindInBag(give.ItemId) is not { } stack
                ? unit.Inventory.SlotOf(give.ItemId) is null ? ValidationReason.ItemNotCarried : ValidationReason.AlreadyEquipped
            : give.Quantity < 1 || give.Quantity > stack.Quantity ? ValidationReason.InvalidAmount
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>Handing gold to another hero (Rulebook §8.1, §8.7): while exploring; at least 1, at most what it has.</summary>
    private ValidationResult ValidateGiveGold(GiveGoldCommand give)
    {
        var reason = TraderReason(give.Unit, out var unit);
        reason = reason != ValidationReason.None ? reason
            : RecipientReason(give.Unit, give.Recipient) is var to and not ValidationReason.None ? to
            : give.Amount < 1 ? ValidationReason.InvalidAmount
            : give.Amount > unit!.Inventory.Gold ? ValidationReason.NotEnoughGold
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    private ValidationResult ValidateEquip(EquipItemCommand equip)
    {
        var actor = ValidateItemActor(equip.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        if (equip.Component is { } component && !Unit.Components.Contains(component))
        {
            return ValidationResult.Fail(ValidationReason.InvalidTarget); // only a component can be raised (§8.9)
        }

        var inventory = unit.Inventory;
        if (inventory.FindInBag(equip.ItemId) is not { } stack)
        {
            return ValidationResult.Fail(inventory.SlotOf(equip.ItemId) is null
                ? ValidationReason.ItemNotCarried
                : ValidationReason.AlreadyEquipped);
        }

        var slot = inventory.SlotFor(stack.Item, equip.Slot);
        var reason = slot is not { } s || !stack.Item.Fits(s) ? ValidationReason.WrongSlot
            : inventory.IsBlocked(s) ? ValidationReason.HandBlocked
            : EquipCostReason(unit);
        return new ValidationResult(reason);
    }

    private ValidationResult ValidateUnequip(UnequipItemCommand unequip)
    {
        var actor = ValidateItemActor(unequip.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        return new ValidationResult(unit.Inventory.InSlot(unequip.Slot) is null
            ? ValidationReason.SlotEmpty
            : EquipCostReason(unit));
    }

    private ValidationResult ValidateUseItem(UseItemCommand use)
    {
        var actor = ValidateItemActor(use.Unit, out var unit);
        if (!actor.IsValid)
        {
            return actor;
        }

        var stack = unit.Inventory.FindInBag(use.ItemId);
        var rouse = stack?.Item is ConsumableDefinition { Effects: var effects } && effects.Any(e => e is RouseEffect);
        var reason = stack is null
            ? unit.Inventory.SlotOf(use.ItemId) is null ? ValidationReason.ItemNotCarried : ValidationReason.AlreadyEquipped
            : stack.Item is not ConsumableDefinition item ? ValidationReason.NotUsable
            : rouse && _state.Phase != BattlePhase.Exploring ? ValidationReason.InCombat // a draught: outside combat (§3.3)
            : item.Effects.Any(IsCombatOnly) && _state.Phase == BattlePhase.Exploring
                ? ValidationReason.NotInCombat // playstyle consumables (Rulebook §8.4)
            : rouse != use.Target.HasValue ? ValidationReason.InvalidTarget
            : rouse && !_state.Units.Any(u => u.Id == use.Target && u.IsUnconscious && u.Faction == unit.Faction)
                ? ValidationReason.InvalidTarget
            : PaysCosts && unit.Resources.FreeTokens < item.Cost.Tokens ? ValidationReason.NoTokensLeft
            : !rouse && !item.Effects.Any(e => WouldChange(unit, e)) ? ValidationReason.NoEffect
            : ValidationReason.None;
        return new ValidationResult(reason);
    }

    /// <summary>
    /// Whether the effect would change anything on the user now (a shard at full mana, a salve at full HP, a Kinetic Tonic
    /// for a unit without the Kinetic pool, Rulebook §9.2).
    /// </summary>
    private static bool WouldChange(Unit unit, ConsumableEffect effect) => effect switch
    {
        RestoreManaEffect => unit.Mana.Value < unit.Mana.Max,
        HealEffect => unit.Hp < unit.MaxHp,
        GainKineticEffect => unit.HasPool(Magic.PoolKind.Kinetic) && unit.Kinetic.Value < unit.Kinetic.Max,
        TemperEffect => unit.HasPool(Magic.PoolKind.Heat) && unit.Heat.Value < unit.Heat.Max,
        GainConditionEffect gain => !unit.HasCondition(gain.ConditionId),
        RouseEffect => false,
        _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, "Unknown consumable effect."),
    };

    /// <summary>
    /// Siphon Heat's cell (Rulebook §12): a Scorched or Overheated unit (not an object) stands on it, or it burns.
    /// </summary>
    private bool CanSiphon(GridPos cell)
    {
        var conditions = _state.Rules.Conditions;
        return _state.UnitAt(cell) is { IsObject: false } unit
            && (unit.HasCondition(conditions.Scorched.Id) || unit.HasCondition(conditions.Overheated.Id))
            || _state.Ground.Has(cell, Terrain.GroundState.Burning);
    }

    /// <summary>A playstyle consumable's effect (Rulebook §8.4): used only in combat.</summary>
    private static bool IsCombatOnly(ConsumableEffect effect) =>
        effect is GainKineticEffect or TemperEffect or GainConditionEffect;

    /// <summary>Whether the unit can pay <c>RulesConfig.EquipTokenCost</c> now (free while exploring).</summary>
    private ValidationReason EquipCostReason(Unit unit) =>
        PaysCosts && unit.Resources.FreeTokens < _state.Rules.EquipTokenCost ? ValidationReason.NoTokensLeft
            : ValidationReason.None;

    private bool MatchesTargetRule(Unit user, TargetRule rule, GridPos target)
    {
        var other = _state.UnitAt(target);
        if (other is { IsNeutralCharacter: true } or { IsUnconscious: true })
        {
            return false; // neutral characters (Rulebook §18) and the Unconscious (§3.3) are never targets
        }

        return rule switch
        {
            TargetRule.Enemy => other is not null && other.Faction != user.Faction,
            TargetRule.Ally => other is not null && other.Faction == user.Faction && other.Id != user.Id,
            TargetRule.Self => target == user.Position,
            TargetRule.AnyUnit => other is not null,
            TargetRule.Cell => true,
            TargetRule.OtherUnit => other is not null && other.Id != user.Id,
            TargetRule.SelfOrAlly => other is not null && other.Faction == user.Faction,
            TargetRule.DownedAlly => other is { IsDowned: true } && other.Faction == user.Faction && other.Id != user.Id,
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Unknown target rule."),
        };
    }
}
