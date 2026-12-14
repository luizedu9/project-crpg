using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>Small state changes shared by weapon attacks and spells, each recording its event.</summary>
internal static class StateOps
{
    /// <summary>Adds <paramref name="delta"/> to a pool (clamped); records <see cref="ResourceChanged"/> only if it changed.</summary>
    internal static void ChangePool(
        Unit unit, PoolKind pool, int delta, ResourceChangeCause cause, List<IBattleEvent> events)
    {
        var before = unit.Pool(pool);
        SetPool(unit, pool, before.Add(delta), cause, events);
    }

    /// <summary>
    /// Kinetic gained by play (Strides, weapon attacks, damage absorbed while Braced; cause <c>Gain</c>), stopping at the
    /// maximum. A unit whose kinetic reaches its maximum with it becomes Charged (Rulebook §9.4). A unit without the
    /// Kinetic pool gains nothing, so it never becomes Charged this way (Rulebook §9.2).
    /// </summary>
    internal static void GainKinetic(BattleState state, Unit unit, int delta, List<IBattleEvent> events)
    {
        if (!unit.HasPool(PoolKind.Kinetic))
        {
            return;
        }

        var before = unit.Kinetic.Value;
        ChangePool(unit, PoolKind.Kinetic, delta, ResourceChangeCause.Gain, events);
        if (!unit.IsObject && before < unit.Kinetic.Max && unit.Kinetic.Value == unit.Kinetic.Max)
        {
            ApplyCondition(state, unit, state.Rules.Conditions.Charged, null, events);
        }
    }

    /// <summary>
    /// Heat gained (Rulebook §9.5: cold spells, Frost Tip, Cryo Snap, Siphon Heat; a Tempering Draught with
    /// <paramref name="cause"/> <c>Item</c>), stopping at the maximum. A unit without the Heat pool gains nothing
    /// (Rulebook §9.2); no self-overload.
    /// </summary>
    internal static void GainHeat(
        Unit unit, int amount, List<IBattleEvent> events, ResourceChangeCause cause = ResourceChangeCause.Gain)
    {
        if (amount > 0 && unit.HasPool(PoolKind.Heat))
        {
            ChangePool(unit, PoolKind.Heat, amount, cause, events);
        }
    }

    /// <summary>
    /// Pays a spell's cost <paramref name="plan"/> (Rulebook §9.2): the Charged units drawn lose it (in god mode too), then each pool change
    /// (cause <c>Cost</c>). Casting with HP (Rulebook §9.3): the caster gains 1 Corruption, then pays
    /// <see cref="CostPlan.Hp"/> (<see cref="HpSpent"/>; the plan was made before the new stack, with it counted).
    /// Spending <see cref="MagicRules.ChargedKineticSpent"/> or more kinetic makes the caster Charged (Rulebook §9.4).
    /// </summary>
    internal static void PayCost(BattleState state, Unit caster, CostPlan plan, List<IBattleEvent> events)
    {
        foreach (var charge in plan.SpentConditions)
        {
            var unit = state.GetUnit(charge.Unit);
            if (unit.Conditions.FirstOrDefault(c => c.Definition.Id == charge.ConditionId) is { } held)
            {
                unit.RemoveCondition(charge.ConditionId); // a Draw: one Charged from each payer (Rulebook §9.7)
                events.Add(new ConditionRemoved(unit.Id, held.Definition.Id, held.Definition.Name));
            }
        }

        if (caster.GodMode)
        {
            return; // the god-mode cheat (PROJECT_SPEC §4.12): the charges go, but no pool or HP is taken
        }

        foreach (var change in plan.Changes)
        {
            ChangePool(caster, change.Pool, change.Delta, ResourceChangeCause.Cost, events);
        }

        if (plan.Hp > 0)
        {
            ApplyCondition(state, caster, state.Rules.Conditions.Corruption, null, events);
            caster.Hp -= plan.Hp;
            events.Add(new HpSpent(caster.Id, plan.Hp, caster.Hp));
        }

        var kinetic = -plan.Changes.Where(c => c.Pool == PoolKind.Kinetic).Sum(c => c.Delta);
        if (kinetic >= state.Rules.Magic.ChargedKineticSpent && !caster.IsObject)
        {
            ApplyCondition(state, caster, state.Rules.Conditions.Charged, null, events);
        }
    }

    /// <summary>Sets a pool (clamped); records <see cref="ResourceChanged"/> only if it changed.</summary>
    internal static void SetPool(
        Unit unit, PoolKind pool, ResourcePool after, ResourceChangeCause cause, List<IBattleEvent> events)
    {
        var before = unit.Pool(pool).Value;
        unit.SetPool(pool, after);
        if (after.Value != before)
        {
            events.Add(new ResourceChanged(unit.Id, pool, before, after.Value, cause));
        }
    }

    /// <summary>
    /// Gives <paramref name="unit"/> <paramref name="condition"/> (Rulebook §7) and records <see cref="ConditionApplied"/>.
    /// Its clock — whose turns count it down — is <paramref name="source"/> (the caster) when the unit casts it on itself
    /// or an ally's spell is <paramref name="aimed"/> at it, and always for a <see cref="ConditionDefinition.CasterClock"/>
    /// condition (Levitated); otherwise — and always for a <see cref="ConditionDefinition.BearerClock"/> condition — the
    /// unit itself. Gained during its clock's turn, that turn doesn't count. Gaining it again refreshes it, or adds a stack (<see cref="ConditionDefinition.Stacks"/>);
    /// a condition it <see cref="ConditionDefinition.Cancels"/> ends first.
    /// </summary>
    internal static void ApplyCondition(
        BattleState state,
        Unit unit,
        ConditionDefinition condition,
        Unit? source,
        List<IBattleEvent> events,
        bool aimed = false,
        int diceSteps = 0)
    {
        if (condition.Cancels is { } cancelled && unit.Conditions.FirstOrDefault(c => c.Definition.Id == cancelled) is
            { } other)
        {
            unit.RemoveCondition(cancelled);
            events.Add(new ConditionRemoved(unit.Id, other.Definition.Id, other.Definition.Name));
        }

        var clock = !condition.BearerClock && source is not null
            && (condition.CasterClock || source.Id == unit.Id || (aimed && source.Faction == unit.Faction))
            ? source.Id
            : unit.Id;
        var held = unit.Conditions.FirstOrDefault(c => c.Definition.Id == condition.Id);
        var stacks = condition.Stacks && held is not null ? held.Stacks + 1 : 1;
        if (condition.MaxStacks > 0)
        {
            stacks = Math.Min(stacks, condition.MaxStacks);
        }

        unit.SetCondition(new ActiveCondition(condition, condition.DurationTurns, state.ActiveUnit == clock)
        {
            Clock = clock,
            Stacks = stacks,
            SourceMight = source?.Attributes.Might ?? 0,
            DiceSteps = source?.DiceSteps ?? diceSteps,
        });
        events.Add(new ConditionApplied(unit.Id, condition.Id, condition.Name, condition.DurationTurns, clock, stacks));
    }

    /// <summary>
    /// The start of <paramref name="unit"/>'s turn: its conditions that last until then
    /// (<see cref="ConditionDefinition.EndsAtTurnStart"/>: Braced, Rulebook §7) end, before anything else.
    /// </summary>
    internal static void EndAtTurnStart(Unit unit, List<IBattleEvent> events)
    {
        foreach (var condition in unit.Conditions.Where(c => c.Definition.EndsAtTurnStart).ToList())
        {
            unit.RemoveCondition(condition.Definition.Id);
            events.Add(new ConditionRemoved(unit.Id, condition.Definition.Id, condition.Definition.Name));
        }
    }

    /// <summary>
    /// End of <paramref name="ending"/>'s turn (Rulebook §7): every condition it is the clock of — on any unit — counts
    /// down, and so do the unit's own conditions whose clock (a caster) is no longer in the fight; expired ones end at
    /// the end of their last turn. Conditions that last until the combat ends don't count.
    /// </summary>
    internal static void TickConditions(BattleState state, Unit ending, List<IBattleEvent> events)
    {
        foreach (var unit in state.Units.Where(u => u.IsPresent))
        {
            foreach (var condition in unit.Conditions.ToList())
            {
                var clock = condition.Clock == default ? unit.Id : condition.Clock;
                var counts = clock == ending.Id
                    || (unit.Id == ending.Id && !(state.GetUnit(clock).IsPresent && state.IsCombatant(clock)));
                if (!counts || condition.Definition.UntilCombatEnds)
                {
                    continue;
                }

                if (condition.AppliedThisTurn && condition.TurnsLeft > 0)
                {
                    unit.SetCondition(condition with { AppliedThisTurn = false });
                }
                else if (!condition.AppliedThisTurn && condition.TurnsLeft > 1)
                {
                    unit.SetCondition(condition with { TurnsLeft = condition.TurnsLeft - 1 });
                }
                else
                {
                    unit.RemoveCondition(condition.Definition.Id);
                    events.Add(new ConditionRemoved(unit.Id, condition.Definition.Id, condition.Definition.Name));
                }
            }
        }
    }

    /// <summary>
    /// Removes HP (floor 0) and records <see cref="DamageDealt"/>; a Downed hero hit for 1 or more loses 1 Bleeding
    /// (Rulebook §3.3). Defeat, going down and falling are announced by <see cref="ResolveDefeats"/>.
    /// <paramref name="ignoresResistance"/>: a Resistance counts as 0, a Vulnerability still applies (Alkahest, §16).
    /// </summary>
    internal static void Damage(
        Unit unit, int amount, DamageType type, List<IBattleEvent> events, bool ignoresResistance = false)
    {
        if (unit.IsUnconscious)
        {
            return; // can't be hurt any more (Rulebook §3.3): a collision with its body only stops the mover
        }

        // Resistance / Vulnerability (Rulebook §2.3): after the outcome and conditions, never below 0
        var incoming = amount;
        var resistance = unit.Resistance(type); // its own plus Corroded's (Rulebook §7)
        amount = Math.Max(0, amount - (ignoresResistance ? Math.Min(0, resistance) : resistance));
        unit.Hp = Math.Max(0, unit.Hp - amount);
        events.Add(new DamageDealt(unit.Id, amount, type, unit.Hp, amount - incoming));
        if (unit.IsDowned && amount > 0 && unit.Bleeding > 0)
        {
            unit.Bleeding--;
            events.Add(new BleedingChanged(unit.Id, unit.Bleeding, FromDamage: true));
        }
    }

    /// <summary>
    /// A Downed hero's turn start (Rulebook §3.3): unless stabilized, its Bleeding drops by 1; at 0 it falls.
    /// </summary>
    internal static void Bleed(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        if (!unit.IsDowned || unit.IsStabilized || unit.Bleeding <= 0)
        {
            return;
        }

        unit.Bleeding--;
        events.Add(new BleedingChanged(unit.Id, unit.Bleeding, FromDamage: false));
        ResolveDefeats(state, [unit], events);
    }

    /// <summary>
    /// Healing on a Downed hero (Rulebook §3.3): once it has HP again it gets up on its cell — no longer Downed, Bleeding
    /// and stabilization cleared — and <see cref="UnitGotUp"/> is recorded. Call after setting its HP.
    /// </summary>
    internal static void GetUpIfHealed(Unit unit, List<IBattleEvent> events)
    {
        if (!unit.IsDowned || unit.Hp <= 0)
        {
            return;
        }

        StandUp(unit);
        events.Add(new UnitGotUp(unit.Id, unit.Position, unit.Hp));
    }

    /// <summary>
    /// A hero going Downed loses every condition and its Heat and Kinetic go to 0 (Rulebook §3.3, §9.4, §9.5):
    /// <see cref="ConditionRemoved"/> and <see cref="ResourceChanged"/> (cause <c>Decay</c>) as they change.
    /// </summary>
    private static void ClearBody(Unit unit, List<IBattleEvent> events)
    {
        foreach (var condition in unit.Conditions.ToList())
        {
            unit.RemoveCondition(condition.Definition.Id);
            events.Add(new ConditionRemoved(unit.Id, condition.Definition.Id, condition.Definition.Name));
        }

        SetPool(unit, PoolKind.Heat, unit.Heat.WithValue(0), ResourceChangeCause.Decay, events);
        SetPool(unit, PoolKind.Kinetic, unit.Kinetic.WithValue(0), ResourceChangeCause.Decay, events);
    }

    /// <summary>
    /// A Downed hero runs out of Bleeding (Rulebook §3.3): Unconscious — it lies on its cell with its items, takes no turns
    /// and can't be hurt.
    /// </summary>
    internal static void KnockOut(Unit unit, List<IBattleEvent> events)
    {
        unit.IsDowned = false;
        unit.IsStabilized = false;
        unit.Bleeding = 0;
        unit.IsUnconscious = true;
        unit.Resources = TurnResources.None;
        events.Add(new UnitUnconscious(unit.Id));
    }

    /// <summary>Clears the Downed and Unconscious state (Rulebook §3.3); the caller sets HP.</summary>
    internal static void StandUp(Unit unit)
    {
        unit.IsDowned = false;
        unit.IsUnconscious = false;
        unit.IsStabilized = false;
        unit.Bleeding = 0;
    }

    /// <summary>
    /// Announces what 0 HP means for each of <paramref name="units"/> (Rulebook §3.3): a hero not yet down goes Downed
    /// (<see cref="UnitDowned"/>; it keeps its cell, items and turns), a Downed hero out of Bleeding falls
    /// (<see cref="UnitUnconscious"/>; out of the fight, items kept); any other unit not yet defeated is defeated
    /// (<see cref="UnitDefeated"/>; it drops its items). Turn resources are cleared; then the battle ends if one faction
    /// remains standing.
    /// </summary>
    internal static void ResolveDefeats(BattleState state, IEnumerable<Unit> units, List<IBattleEvent> events)
    {
        var any = false;
        foreach (var unit in units.Distinct())
        {
            if (unit.IsAlive || unit.IsUnconscious)
            {
                continue;
            }

            if (unit.IsHero)
            {
                if (!unit.IsDowned)
                {
                    unit.Resources = TurnResources.None;
                    unit.IsDowned = true;
                    unit.IsStabilized = false;
                    unit.Bleeding = state.Rules.DownedBleeding;
                    events.Add(new UnitDowned(unit.Id, unit.Bleeding));
                    ClearBody(unit, events); // conditions, Heat and Kinetic are lost (Rulebook §3.3, §9.5)
                    any = true;
                }
                else if (unit.Bleeding <= 0)
                {
                    KnockOut(unit, events);
                    any = true;
                }

                continue;
            }

            if (events.OfType<UnitDefeated>().Any(d => d.Unit == unit.Id))
            {
                continue;
            }

            unit.Resources = TurnResources.None;
            events.Add(new UnitDefeated(unit.Id));
            if (unit.IsObject)
            {
                TerrainEffects.LeaveTerrain(state, unit, events); // Rulebook §4.8
            }
            else
            {
                DropAll(state, unit, events);
                GrantExperience(state, unit, events);
            }

            any = true;
        }

        if (any)
        {
            CheckVictory(state, events);
        }
    }

    /// <summary>
    /// A defeated enemy gives every hero of the party its XP reward (Rulebook §3.4) — Downed and Unconscious ones too —
    /// then each hero that crosses a threshold reaches its new level(s), each one raising its HP and Mana
    /// (<see cref="Unit.GrowOneLevel"/>). Nothing is recorded for a reward of 0.
    /// </summary>
    private static void GrantExperience(BattleState state, Unit defeated, List<IBattleEvent> events)
    {
        var amount = defeated.Definition.XpReward;
        if (defeated.Faction != Faction.Enemy || amount <= 0)
        {
            return;
        }

        events.Add(new ExperienceGained(defeated.Id, amount));
        foreach (var hero in state.Units.Where(u => u.IsHero && !u.Definition.NeverActs))
        {
            AddXp(hero, amount, events);
        }
    }

    /// <summary>
    /// Adds <paramref name="amount"/> XP to <paramref name="hero"/>; each level it reaches grows it
    /// (<see cref="Unit.GrowOneLevel"/>) and records <see cref="LevelReached"/> (Rulebook §3.4).
    /// </summary>
    internal static void AddXp(Unit hero, int amount, List<IBattleEvent> events)
    {
        var before = hero.Level;
        hero.Xp += amount;
        for (var level = before + 1; level <= hero.Level; level++)
        {
            hero.GrowOneLevel();
            events.Add(new LevelReached(hero.Id, level, hero.Hp, hero.MaxHpAt(level), hero.Mana.Max));
        }
    }

    /// <summary>
    /// A defeated unit drops everything it carries on its cell (Rulebook §3.3, §8.6): its equipment, then its bag; what it
    /// spent in the fight (ammunition, a thrown Javelin) is already gone. Nothing is recorded when it carries nothing.
    /// </summary>
    private static void DropAll(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        var stacks = unit.Inventory.TakeAll();
        if (stacks.Count == 0)
        {
            return;
        }

        var drops = stacks.Select(s => state.AddDrop(unit.Position, unit.Id, s)).ToList();
        events.Add(new ItemsDropped(unit.Id, unit.Position, drops));
    }

    /// <summary>
    /// Ends the battle when only one faction has living units (objects and neutral characters don't count, Rulebook §18).
    /// On a campaign map the party's victory ends only the combat (the executor's combat end); its defeat ends all.
    /// </summary>
    internal static void CheckVictory(BattleState state, List<IBattleEvent> events)
    {
        if (state.Phase == BattlePhase.Ended)
        {
            return;
        }

        var standing = state.Units.Where(u => u.IsAlive && !u.IsObject && !u.IsNeutralCharacter)
            .Select(u => u.Faction).Distinct().ToList();
        if (standing.Count != 1 || (state.Campaign && standing[0] == Faction.Player))
        {
            return;
        }

        state.Phase = BattlePhase.Ended;
        state.Winner = standing[0];
        events.Add(new BattleEnded(standing[0]));
    }
}
