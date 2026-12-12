using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// Debug cheats (<see cref="CheatCommand"/>, PROJECT_SPEC §4.12): outside the rules, for testing. Each records
/// <see cref="CheatUsed"/> first, then the ordinary events of what it changed, so the HUD and the board follow as usual.
/// </summary>
internal static class Cheats
{
    /// <summary>Why <paramref name="cheat"/> can't be used now; <see cref="ValidationReason.None"/> when it can.</summary>
    internal static ValidationReason Validate(BattleState state, CheatCommand cheat)
    {
        if (state.Phase == BattlePhase.NotStarted)
        {
            return ValidationReason.BattleNotStarted;
        }

        if (state.Phase == BattlePhase.Ended)
        {
            return ValidationReason.BattleOver;
        }

        if (state.FindUnit(cheat.Unit) is not { } unit)
        {
            return ValidationReason.UnknownUnit;
        }

        if (!unit.IsAlive && !unit.IsHero && cheat.Kind != CheatKind.KillEnemies)
        {
            return ValidationReason.UnitDefeated; // a defeated enemy or object is gone for good
        }

        return cheat.Kind switch
        {
            CheatKind.Level => cheat.Amount is not { } level || level < 1 || level > state.Rules.Levels.MaxLevel
                    ? ValidationReason.InvalidAmount
                : Party(state).All(h => h.Level == level) ? ValidationReason.NoEffect
                : ValidationReason.None,
            CheatKind.Xp => cheat.Amount is not > 0 ? ValidationReason.InvalidAmount
                : !Party(state).Any() ? ValidationReason.NoEffect
                : ValidationReason.None,
            CheatKind.Heal => unit.IsObject ? ValidationReason.InvalidTarget
                : cheat.Amount is <= 0 ? ValidationReason.InvalidAmount
                : unit.Hp >= unit.MaxHp ? ValidationReason.NoEffect
                : ValidationReason.None,
            CheatKind.Damage => cheat.Amount is not > 0 ? ValidationReason.InvalidAmount
                : unit.IsUnconscious ? ValidationReason.UnitDefeated
                : ValidationReason.None,
            CheatKind.Kill => unit.IsUnconscious ? ValidationReason.UnitDefeated : ValidationReason.None,
            CheatKind.KillEnemies => LivingEnemies(state).Any() ? ValidationReason.None : ValidationReason.NoEffect,
            CheatKind.Pool => cheat.Pool is not { } pool || unit.IsObject || !unit.HasPool(pool)
                    ? ValidationReason.InvalidTarget
                : cheat.Amount is < 0 ? ValidationReason.InvalidAmount
                : ValidationReason.None,
            CheatKind.FillPools => unit.IsObject ? ValidationReason.InvalidTarget : ValidationReason.None,
            CheatKind.Tokens => state.Phase != BattlePhase.InProgress || state.ActiveUnit != unit.Id
                    ? ValidationReason.NotYourTurn
                : cheat.Amount is < 0 ? ValidationReason.InvalidAmount
                : ValidationReason.None,
            CheatKind.Reaction => unit.IsObject ? ValidationReason.InvalidTarget
                : unit.HasReaction ? ValidationReason.NoEffect
                : ValidationReason.None,
            CheatKind.Gold => unit.IsObject ? ValidationReason.InvalidTarget
                : cheat.Amount is null or 0 ? ValidationReason.InvalidAmount
                : ValidationReason.None,
            CheatKind.Item => unit.IsObject ? ValidationReason.InvalidTarget
                : cheat.Item is not { Quantity: > 0 } ? ValidationReason.InvalidAmount
                : ValidationReason.None,
            CheatKind.Condition => unit.IsObject
                    || !state.Rules.Conditions.All.Any(c => c.Id == cheat.ConditionId)
                    ? ValidationReason.InvalidTarget
                : !unit.IsAlive ? ValidationReason.UnitDefeated
                : ValidationReason.None,
            CheatKind.Cleanse => unit.Conditions.Count == 0 ? ValidationReason.NoEffect : ValidationReason.None,
            CheatKind.Teleport => unit.IsObject || !unit.IsOnBoard ? ValidationReason.InvalidTarget
                : cheat.Cell is not { } cell || !state.Map.IsWalkable(cell) ? ValidationReason.NotWalkable
                : cell == unit.Position ? ValidationReason.AlreadyThere
                : state.UnitAt(cell) is not null ? ValidationReason.Occupied
                : ValidationReason.None,
            CheatKind.Restore => unit.IsObject ? ValidationReason.InvalidTarget : ValidationReason.None,
            CheatKind.Remove => unit.IsObject ? ValidationReason.InvalidTarget
                : !unit.IsOnBoard ? ValidationReason.UnitDefeated
                : ValidationReason.None,
            CheatKind.God => unit.IsObject ? ValidationReason.InvalidTarget : ValidationReason.None,
            _ => ValidationReason.InvalidTarget,
        };
    }

    /// <summary>Applies a validated <paramref name="cheat"/> to <paramref name="unit"/>.</summary>
    internal static void Apply(BattleState state, Unit unit, CheatCommand cheat, List<IBattleEvent> events)
    {
        switch (cheat.Kind)
        {
            case CheatKind.Level:
                var level = cheat.Amount!.Value;
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"party level → {level}"));
                foreach (var hero in Party(state).Where(h => h.Level != level).ToList())
                {
                    SetLevel(state, hero, level, events); // the party levels together (Rulebook §3.4)
                }

                break;
            case CheatKind.Xp:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"party +{cheat.Amount} XP"));
                foreach (var hero in Party(state).ToList())
                {
                    StateOps.AddXp(hero, cheat.Amount!.Value, events);
                }

                break;
            case CheatKind.Heal:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, cheat.Amount is { } heal ? $"heal {heal}" : "full HP"));
                Heal(unit, cheat.Amount, events);
                break;
            case CheatKind.Damage:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"{cheat.Amount} damage"));
                Hurt(state, unit, cheat.Amount!.Value, events);
                break;
            case CheatKind.Kill:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, "kill"));
                Kill(state, unit, events);
                break;
            case CheatKind.KillEnemies:
                var enemies = LivingEnemies(state).ToList();
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"kill every enemy ({enemies.Count})"));
                foreach (var enemy in enemies)
                {
                    Kill(state, enemy, events);
                }

                break;
            case CheatKind.Pool:
                var kind = cheat.Pool!.Value;
                var pool = unit.Pool(kind);
                var value = cheat.Amount ?? pool.Max;
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"{kind} {pool.Value} → {Math.Clamp(value, pool.Min, pool.Max)}"));
                StateOps.SetPool(unit, kind, pool.WithValue(value), ResourceChangeCause.Cheat, events);
                break;
            case CheatKind.FillPools:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, "every pool full"));
                FillPools(unit, events);
                break;
            case CheatKind.Tokens:
                var tokens = cheat.Amount ?? state.Rules.TokensPerTurn;
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"tokens {unit.Resources.Tokens} → {tokens}"));
                SetTokens(unit, tokens);
                break;
            case CheatKind.Reaction:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, "reaction back"));
                unit.HasReaction = true;
                break;
            case CheatKind.Gold:
                var gold = Math.Max(-unit.Inventory.Gold, cheat.Amount!.Value);
                var after = unit.Inventory.ChangeGold(gold);
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"{(gold >= 0 ? "+" : "")}{gold} gold ({after})"));
                break;
            case CheatKind.Item:
                var stack = cheat.Item!;
                var total = unit.Inventory.Add(stack);
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"+{stack.Quantity} {stack.Item.Name} ({total})"));
                break;
            case CheatKind.Condition:
                var condition = state.Rules.Conditions.Get(cheat.ConditionId!);
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"gains {condition.Name}"));
                StateOps.ApplyCondition(state, unit, condition, null, events);
                break;
            case CheatKind.Cleanse:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, "no conditions"));
                Cleanse(unit, events);
                break;
            case CheatKind.Teleport:
                var from = unit.Position;
                var to = cheat.Cell!.Value;
                events.Add(new CheatUsed(unit.Id, cheat.Kind, $"teleport to ({to.X}, {to.Y})"));
                unit.Position = to;
                events.Add(new UnitTeleported(unit.Id, from, to));
                break;
            case CheatKind.Restore:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, "full restore"));
                if (unit.Hp < unit.MaxHp)
                {
                    Heal(unit, null, events);
                }

                FillPools(unit, events);
                if (state.Phase == BattlePhase.InProgress && state.ActiveUnit == unit.Id)
                {
                    SetTokens(unit, state.Rules.TokensPerTurn);
                }

                unit.HasReaction = true;
                Cleanse(unit, events);
                break;
            case CheatKind.Remove:
                events.Add(new CheatUsed(unit.Id, cheat.Kind, "removed from play"));
                Remove(unit, events);
                break;
            case CheatKind.God:
                unit.GodMode = !unit.GodMode;
                events.Add(new CheatUsed(unit.Id, cheat.Kind, unit.GodMode ? "god mode on" : "god mode off"));
                if (unit.GodMode)
                {
                    FillPools(unit, events); // full pools that nothing drains: every cost stays affordable
                    if (state.Phase == BattlePhase.InProgress && state.ActiveUnit == unit.Id)
                    {
                        SetTokens(unit, state.Rules.TokensPerTurn);
                    }
                }

                break;
            default:
                throw new ArgumentException($"Unknown cheat {cheat.Kind}.", nameof(cheat));
        }
    }

    private static IEnumerable<Unit> LivingEnemies(BattleState state) =>
        state.Units.Where(u => u.Faction == Faction.Enemy && u.IsAlive && !u.IsObject);

    /// <summary>
    /// Up: XP to the level's threshold and each level's growth (<see cref="StateOps.AddXp"/>). Down: XP to the
    /// threshold, the Mana pool's maximum loses each level's Mana, HP is capped at the new max.
    /// </summary>
    private static void SetLevel(BattleState state, Unit hero, int level, List<IBattleEvent> events)
    {
        var levels = state.Rules.Levels;
        var threshold = levels.Thresholds[level - 1];
        if (level > hero.Level)
        {
            StateOps.AddXp(hero, threshold - hero.Xp, events);
            return;
        }

        var lostMana = (hero.Level - level) * levels.ManaPerLevel;
        hero.Xp = threshold;
        var mana = hero.Mana;
        hero.Mana = ResourcePool.Create(mana.Min, Math.Max(mana.Min, mana.Max - lostMana), mana.Value);
        hero.Hp = Math.Min(hero.Hp, hero.MaxHp);
        events.Add(new LevelReached(hero.Id, level, hero.Hp, hero.MaxHp, hero.Mana.Max));
    }

    /// <summary>Every hero of the party, the ones who share XP (Rulebook §3.4): Downed and Unconscious ones too.</summary>
    private static IEnumerable<Unit> Party(BattleState state) =>
        state.Units.Where(u => u.IsHero && !u.Definition.NeverActs);

    /// <summary>Heals <paramref name="amount"/> (null = to full); a Downed or Unconscious hero gets up.</summary>
    private static void Heal(Unit unit, int? amount, List<IBattleEvent> events)
    {
        var hpAfter = Math.Min(unit.MaxHp, unit.Hp + (amount ?? unit.MaxHp));
        events.Add(new UnitHealed(unit.Id, hpAfter - unit.Hp, hpAfter));
        unit.Hp = hpAfter;
        if (unit.IsUnconscious)
        {
            StateOps.StandUp(unit);
            events.Add(new UnitGotUp(unit.Id, unit.Position, unit.Hp));
        }
        else
        {
            StateOps.GetUpIfHealed(unit, events);
        }
    }

    /// <summary>Plain damage: no roll, no Resistance; going down or defeat as usual.</summary>
    private static void Hurt(BattleState state, Unit unit, int amount, List<IBattleEvent> events)
    {
        unit.Hp = Math.Max(0, unit.Hp - amount);
        events.Add(new DamageDealt(unit.Id, amount, DamageType.Physical, unit.Hp));
        StateOps.ResolveDefeats(state, [unit], events);
    }

    /// <summary>Standing: to 0 HP (a hero goes Downed). Downed: out of Bleeding (Unconscious).</summary>
    private static void Kill(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        if (unit.IsDowned)
        {
            unit.Bleeding = 0;
            events.Add(new BleedingChanged(unit.Id, 0, FromDamage: false));
            StateOps.ResolveDefeats(state, [unit], events);
            return;
        }

        Hurt(state, unit, unit.Hp, events);
    }

    /// <summary>
    /// Out of play: 0 HP without Downed or Unconscious, so it is off the board — no turns, its cell free, not carried to
    /// the next map, not counted for victory. Keeps its items; drops nothing and gives no XP.
    /// </summary>
    private static void Remove(Unit unit, List<IBattleEvent> events)
    {
        Cleanse(unit, events);
        unit.Hp = 0;
        unit.IsDowned = false;
        unit.IsUnconscious = false;
        unit.IsStabilized = false;
        unit.Bleeding = 0;
        unit.Resources = TurnResources.None;
        events.Add(new UnitDefeated(unit.Id));
    }

    private static void FillPools(Unit unit, List<IBattleEvent> events)
    {
        foreach (var kind in Enum.GetValues<PoolKind>().Where(unit.HasPool))
        {
            var pool = unit.Pool(kind);
            StateOps.SetPool(unit, kind, pool.WithValue(pool.Max), ResourceChangeCause.Cheat, events);
        }
    }

    private static void SetTokens(Unit unit, int tokens) =>
        unit.Resources = unit.Resources with { Tokens = tokens, Restored = Math.Min(unit.Resources.Restored, tokens) };

    private static void Cleanse(Unit unit, List<IBattleEvent> events)
    {
        foreach (var condition in unit.Conditions.ToList())
        {
            unit.RemoveCondition(condition.Definition.Id);
            events.Add(new ConditionRemoved(unit.Id, condition.Definition.Id, condition.Definition.Name));
        }
    }
}
