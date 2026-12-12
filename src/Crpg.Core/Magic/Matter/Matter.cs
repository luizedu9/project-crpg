using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Matter (Rulebook §17): its options, its cell choices, its own validation and the spells that need no roll
/// (Transmute, Transpose, Solidify), Diffusion's and Fusion's inputs, and the chemical-state bookkeeping of Fixation and
/// Chain Reaction.
/// </summary>
internal static class Matter
{
    /// <summary>Transpose's option ids and the ground state each moves.</summary>
    private static readonly (string Id, string Label, GroundState State)[] Fields =
    [
        ("water", "Water", GroundState.Water),
        ("oil", "Oil", GroundState.Oil),
        ("ice", "Ice", GroundState.Ice),
    ];

    /// <summary>The choices the spell offers at <paramref name="target"/> (<see cref="SpellOptions"/>).</summary>
    internal static IReadOnlyList<SpellOption> Options(
        IReadOnlyBattleState state, Unit caster, AbilityDefinition ability, SpellDefinition spell, GridPos target)
    {
        var options = new List<SpellOption>();
        if (spell.Effects.Any(e => e is TransmuteEffect))
        {
            if (state.Ground.Has(target, GroundState.Water))
            {
                options.Add(new("water_oil", "Water → Oil"));
                options.Add(new("water_ice", "Water → Ice"));
            }

            if (state.Ground.Has(target, GroundState.Oil))
            {
                options.Add(new("oil_water", "Oil → Water"));
            }

            if (state.Ground.Has(target, GroundState.Ice))
            {
                options.Add(new("ice_water", "Ice → Water"));
            }

            if (state.AreaEffects.Has(target, AreaEffect.Steam))
            {
                options.Add(new("steam_toxic", "Steam → Toxic Cloud"));
            }

            if (state.AreaEffects.Has(target, AreaEffect.ToxicCloud))
            {
                options.Add(new("toxic_steam", "Toxic Cloud → Steam"));
            }
        }
        else if (spell.Effects.Any(e => e is TransposeEffect))
        {
            options.AddRange(Fields.Where(f => state.Ground.Has(target, f.State)).Select(f => new SpellOption(f.Id, f.Label)));
        }

        return options;
    }

    /// <summary>
    /// The cells the caster may pick for a Matter spell (<see cref="CellChoices"/>), row by row: Transpose's
    /// destinations, Solidify's further cells. Null for other spells.
    /// </summary>
    internal static IReadOnlyList<GridPos>? Choices(
        IReadOnlyBattleState state, Unit caster, AbilityDefinition ability, SpellDefinition spell, GridPos target,
        string? option)
    {
        IEnumerable<GridPos>? cells = null;
        if (spell.Effects.OfType<TransposeEffect>().FirstOrDefault() is { } transpose)
        {
            cells = FieldOf(state, ability, caster, target, option) is { } kind
                ? Board(state).Where(c => Octagonal.Distance(caster.Position, c) <= transpose.Reach
                    && state.Map.IsWalkable(c) && state.UnitAt(c) is not { IsObject: true } && Takes(state, c, kind))
                : [];
        }
        else if (spell.Effects.Any(e => e is SolidifyEffect))
        {
            cells = Board(state).Where(c => c != target && Solidifies(state, c)
                && AbilityTargeting.IsInRange(ability, caster.Position, c));
        }

        return cells?.Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
    }

    /// <summary>
    /// What makes a Matter cast illegal beyond the shared checks (Rulebook §17: every spell needs an input): no
    /// option at the target or an unknown one, no state for Fixation, Transpose with nothing chosen, a target cell Solidify
    /// can't use, Transpose's or Solidify's cells not one connected group, Diffusion with no chemical condition on its
    /// target or no enemy to take one, Fusion's target neither Wet nor on water.
    /// </summary>
    internal static ValidationReason Reason(
        IReadOnlyBattleState state, Unit caster, AbilityDefinition ability, SpellDefinition spell, GridPos target,
        string? option, IReadOnlyList<GridPos> chosen)
    {
        if (SpellOptions.Offers(ability))
        {
            var options = Options(state, caster, ability, spell, target);
            if (options.Count == 0)
            {
                return ValidationReason.InvalidTarget; // nothing to convert, move or exchange there
            }

            if (SpellOptions.Pick(options, option) is null)
            {
                return ValidationReason.InvalidOption;
            }
        }
        else if (option is not null)
        {
            return ValidationReason.InvalidOption;
        }

        if (spell.Effects.Any(e => e is FixationEffect))
        {
            return FixationCells(state, ability, caster, target).Count == 0
                ? ValidationReason.NoEffect
                : ValidationReason.None;
        }

        if (spell.Effects.Any(e => e is TransposeEffect))
        {
            return chosen.Count == 0 ? ValidationReason.NothingChosen
                : chosen.Count > Field(state, target, FieldOf(state, ability, caster, target, option)!.Value).Count
                    ? ValidationReason.InvalidChosenCell
                : !Connected(chosen) ? ValidationReason.NotConnected
                : ValidationReason.None;
        }

        if (spell.Effects.Any(e => e is SolidifyEffect))
        {
            return !Solidifies(state, target) ? ValidationReason.InvalidTarget
                : !Connected([target, .. chosen]) ? ValidationReason.NotConnected
                : ValidationReason.None;
        }

        if (spell.Effects.OfType<DiffusionEffect>().FirstOrDefault() is { } diffusion)
        {
            return state.UnitAt(target) is not { IsPresent: true, IsObject: false } source
                    || !source.Conditions.Any(c => c.Definition.Chemical) ? ValidationReason.TargetLacksCondition
                : DiffusionReceivers(state, caster, source, diffusion).Count == 0 ? ValidationReason.NoEffect
                : ValidationReason.None;
        }

        if (spell.Effects.OfType<FusionEffect>().FirstOrDefault() is { } fusion)
        {
            return state.UnitAt(target) is { IsObject: false } fuel && Fuelled(state, fuel, fusion)
                ? ValidationReason.None
                : ValidationReason.TargetLacksCondition;
        }

        return ValidationReason.None;
    }

    /// <summary>Runs a Matter spell that needs no roll; false for other spells.</summary>
    internal static bool Cast(
        BattleState state,
        Unit caster,
        AbilityDefinition ability,
        SpellDefinition spell,
        GridPos target,
        string? option,
        IReadOnlyList<GridPos> chosen,
        Dice.IDiceRoller dice,
        List<IBattleEvent> events)
    {
        if (spell.Effects.OfType<TransmuteEffect>().FirstOrDefault() is { } transmute)
        {
            Transmute(state, caster, ability, spell, transmute, target, option, events);
        }
        else if (spell.Effects.Any(e => e is TransposeEffect))
        {
            Transpose(state, ability, caster, target, option, chosen, events);
        }
        else if (spell.Effects.OfType<SolidifyEffect>().FirstOrDefault() is { } solidify)
        {
            Solidify(state, solidify, [target, .. chosen], events);
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Fixation's cells (row by row): those of its area holding oil, a Toxic Cloud, or the caster or an ally with a
    /// chemical condition (Rulebook §17; enemies keep theirs).
    /// </summary>
    internal static IReadOnlyList<GridPos> FixationCells(
        IReadOnlyBattleState state, AbilityDefinition ability, Unit caster, GridPos target)
    {
        if (ability.Spell?.Area is not { } area)
        {
            return [];
        }

        return area.Cells(state.AreaMapFor(ability), caster.Position, target)
            .Where(c => state.Ground.Has(c, GroundState.Oil) || state.AreaEffects.Has(c, AreaEffect.ToxicCloud)
                || FixationHolder(state.UnitAt(c), caster))
            .Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
    }

    /// <summary>Whether Fixation takes chemical conditions from <paramref name="unit"/>: the caster's side, with one.</summary>
    internal static bool FixationHolder(Unit? unit, Unit caster) =>
        unit is { IsPresent: true, IsObject: false } u && u.Faction == caster.Faction
        && u.Conditions.Any(h => h.Definition.Chemical);

    /// <summary>
    /// The chemical states on <paramref name="unit"/> for Chain Reaction (Rulebook §17): its chemical conditions (Poisoned,
    /// Corroded, Radiated…), oil under it, a Toxic Cloud on its cell.
    /// </summary>
    internal static int ChemicalStates(IReadOnlyBattleState state, Unit unit) =>
        unit.Conditions.Count(c => c.Definition.Chemical)
        + (state.Ground.Has(unit.Position, GroundState.Oil) ? 1 : 0)
        + (state.AreaEffects.Has(unit.Position, AreaEffect.ToxicCloud) ? 1 : 0);

    /// <summary>
    /// Chain Reaction's end (Rulebook §17): every chemical state on <paramref name="cells"/> is consumed — the chemical conditions
    /// of the units there, the oil, the Toxic Cloud cells.
    /// </summary>
    internal static void Consume(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        foreach (var unit in cells.Select(state.UnitAt).OfType<Unit>().Distinct()
                     .Where(u => !u.IsObject).OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList())
        {
            foreach (var held in unit.Conditions.Where(c => c.Definition.Chemical).ToList())
            {
                unit.RemoveCondition(held.Definition.Id);
                events.Add(new ConditionRemoved(unit.Id, held.Definition.Id, held.Definition.Name));
            }
        }

        RemoveOil(state, cells, events);
        var cleared = Sorted(cells.Where(c => state.AreaEffects.Remove(c, AreaEffect.ToxicCloud)));
        if (cleared.Count > 0)
        {
            events.Add(new AreaEffectChanged(AreaEffect.ToxicCloud, [], cleared));
        }
    }

    /// <summary>
    /// Diffusion's receivers (Rulebook §17), row by row: the present enemies of <paramref name="caster"/> within the
    /// radius of <paramref name="source"/> lacking one of its chemical conditions.
    /// </summary>
    internal static IReadOnlyList<Unit> DiffusionReceivers(
        IReadOnlyBattleState state, Unit caster, Unit source, DiffusionEffect diffusion)
    {
        var spread = source.Conditions.Where(c => c.Definition.Chemical).Select(c => c.Definition.Id).ToList();
        return state.Units
            .Where(u => u.IsPresent && !u.IsObject && u.Id != source.Id && u.Faction != caster.Faction
                && u.Cells.Any(c => Octagonal.Distance(c, source.Position) <= diffusion.Radius)
                && spread.Any(id => !u.HasCondition(id)))
            .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList();
    }

    /// <summary>
    /// The cells within Fusion's or Diffusion's radius of the unit at <paramref name="target"/> (its own cells left out),
    /// row by row; empty for other spells or an empty cell.
    /// </summary>
    internal static IReadOnlyList<GridPos> ReachCells(IReadOnlyBattleState state, AbilityDefinition ability, GridPos target)
    {
        var radius = ability.Spell?.Effects
            .Select(e => e switch { FusionEffect f => f.Radius, DiffusionEffect d => d.Radius, _ => -1 })
            .DefaultIfEmpty(-1).Max() ?? -1;
        if (radius < 0 || state.UnitAt(target) is not { } unit)
        {
            return [];
        }

        return Board(state)
            .Where(c => !unit.Cells.Contains(c) && unit.Cells.Any(u => Octagonal.Distance(c, u) <= radius))
            .ToList();
    }

    /// <summary>Whether <paramref name="unit"/> holds Fusion's fuel (Rulebook §17): Wet, or water under it.</summary>
    internal static bool Fuelled(IReadOnlyBattleState state, Unit unit, FusionEffect fusion) =>
        unit.HasCondition(fusion.WetCondition) || unit.Cells.Any(state.IsWet);

    /// <summary>The oil on <paramref name="cells"/> is gone (<c>GroundChanged(Oil, Transmuted)</c>); returns how many.</summary>
    internal static int RemoveOil(BattleState state, IEnumerable<GridPos> cells, List<IBattleEvent> events)
    {
        var removed = Sorted(cells.Where(c => state.Ground.Remove(c, GroundState.Oil)));
        if (removed.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Oil, [], removed, GroundChangeCause.Transmuted));
        }

        return removed.Count;
    }

    /// <summary>
    /// Transmute: the option's conversion — a ground state on its connected cells within reach, or a whole cloud.
    /// </summary>
    private static void Transmute(
        BattleState state,
        Unit caster,
        AbilityDefinition ability,
        SpellDefinition spell,
        TransmuteEffect transmute,
        GridPos target,
        string? option,
        List<IBattleEvent> events)
    {
        var picked = SpellOptions.Pick(Options(state, caster, ability, spell, target), option)
            ?? throw new InvalidOperationException($"Validated Transmute at {target} has no option.");
        switch (picked.Id)
        {
            case "steam_toxic":
                SwapCloud(state, target, AreaEffect.Steam, AreaEffect.ToxicCloud, events);
                return;
            case "toxic_steam":
                SwapCloud(state, target, AreaEffect.ToxicCloud, AreaEffect.Steam, events);
                return;
        }

        var (from, to) = picked.Id switch
        {
            "water_oil" => (GroundState.Water, GroundState.Oil),
            "water_ice" => (GroundState.Water, GroundState.Ice),
            "oil_water" => (GroundState.Oil, GroundState.Water),
            _ => (GroundState.Ice, GroundState.Water),
        };
        var cells = Field(state, target, from).Where(c => Octagonal.Distance(target, c) <= transmute.Reach).ToList();
        Lift(state, cells, from, events);
        Lay(state, cells, to, events);
    }

    /// <summary>Transpose: as many field cells as chosen, nearest the target first, move onto the chosen cells.</summary>
    private static void Transpose(
        BattleState state,
        AbilityDefinition ability,
        Unit caster,
        GridPos target,
        string? option,
        IReadOnlyList<GridPos> chosen,
        List<IBattleEvent> events)
    {
        var kind = FieldOf(state, ability, caster, target, option)
            ?? throw new InvalidOperationException($"Validated Transpose at {target} has no field.");
        var lifted = Field(state, target, kind).Take(chosen.Count).ToList();
        Lift(state, lifted, kind, events);
        Lay(state, chosen, kind, events);
    }

    /// <summary>Solidify: the cells become stone wall sections, each its own object, in pick order.</summary>
    private static void Solidify(
        BattleState state, SolidifyEffect solidify, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        foreach (var section in cells.Chunk(solidify.SectionCells))
        {
            var hp = section.Length == solidify.SectionCells
                ? solidify.SectionHp
                : section.Length * solidify.SectionHp / solidify.SectionCells;
            var definition = WallRaiser.ObjectDefinition(solidify.Id, solidify.Name, hp,
                new BattleObject { LastsAfterCombat = true });
            var id = state.NextObjectId(solidify.Id);
            var wall = new Unit(id, definition, Faction.Neutral, section[0], state.Rules, section);
            state.AddObject(wall);
            events.Add(new ObjectCreated(id, solidify.Name, section, wall.Hp));
            TerrainEffects.Place(state, section, events); // the stone replaces the ground (Rulebook §4.8)
        }
    }

    /// <summary>The connected cloud of <paramref name="from"/> at <paramref name="target"/> becomes <paramref name="to"/>.</summary>
    private static void SwapCloud(
        BattleState state, GridPos target, AreaEffect from, AreaEffect to, List<IBattleEvent> events)
    {
        var cloud = Connected(target, c => state.AreaEffects.Has(c, from));
        var rounds = cloud.ToDictionary(c => c, c => state.AreaEffects.RoundsLeft(c, from));
        foreach (var cell in cloud)
        {
            state.AreaEffects.Remove(cell, from);
        }

        var sorted = Sorted(cloud);
        events.Add(new AreaEffectChanged(from, [], sorted));
        var added = Sorted(cloud.Where(c => state.AreaEffects.Add(c, to, rounds[c])));
        if (added.Count > 0)
        {
            events.Add(new AreaEffectChanged(to, added, []));
        }

        Water.UpdateBlind(state, events); // steam blinds, a Toxic Cloud doesn't
    }

    /// <summary><paramref name="kind"/> leaves <paramref name="cells"/> (<c>GroundChanged(kind, Transmuted)</c>).</summary>
    private static void Lift(BattleState state, IEnumerable<GridPos> cells, GroundState kind, List<IBattleEvent> events)
    {
        var removed = Sorted(cells.Where(c => state.Ground.Remove(c, kind)));
        if (removed.Count > 0)
        {
            events.Add(new GroundChanged(kind, [], removed, GroundChangeCause.Transmuted));
        }
    }

    /// <summary>
    /// <paramref name="kind"/> appears on <paramref name="cells"/> with its normal effects: water soaks and boils on fire,
    /// oil on a burning cell ignites, ice lasts its rounds.
    /// </summary>
    private static void Lay(BattleState state, IEnumerable<GridPos> cells, GroundState kind, List<IBattleEvent> events)
    {
        if (kind == GroundState.Water)
        {
            Water.Add(state, cells, GroundChangeCause.Transmuted, events);
            return;
        }

        var added = Sorted(cells.Where(c => state.Ground.Add(c, kind, TerrainEffects.RoundsFor(state, kind))));
        if (added.Count == 0)
        {
            return;
        }

        events.Add(new GroundChanged(kind, added, [], GroundChangeCause.Transmuted));
        if (kind == GroundState.Oil)
        {
            TerrainEffects.Ignite(state, added.Where(c => state.Ground.Has(c, GroundState.Burning)), events);
        }
    }

    /// <summary>Transpose's field at the target: the option's state, or the first the cell holds.</summary>
    private static GroundState? FieldOf(
        IReadOnlyBattleState state, AbilityDefinition ability, Unit caster, GridPos target, string? option)
    {
        var picked = SpellOptions.Pick(
            ability.Spell is { } spell ? Options(state, caster, ability, spell, target) : [], option);
        return picked is null ? null : Fields.First(f => f.Id == picked.Id).State;
    }

    /// <summary>Whether <paramref name="kind"/> may be laid on <paramref name="cell"/>: water and ice need a dry, unfrozen cell.</summary>
    private static bool Takes(IReadOnlyBattleState state, GridPos cell, GroundState kind) =>
        kind == GroundState.Oil ? !state.Ground.Has(cell, GroundState.Oil) : Water.IsDry(state, cell);

    /// <summary>Whether Solidify can turn <paramref name="cell"/> to stone: walkable, empty, with water, ice or oil.</summary>
    private static bool Solidifies(IReadOnlyBattleState state, GridPos cell) =>
        state.Map.Contains(cell) && state.Map.IsWalkable(cell) && state.UnitAt(cell) is null
        && (state.Ground.Has(cell, GroundState.Water) || state.Ground.Has(cell, GroundState.Ice)
            || state.Ground.Has(cell, GroundState.Oil));

    /// <summary>The cells connected (8 directions) to <paramref name="start"/> holding <paramref name="kind"/>, nearest first.</summary>
    private static List<GridPos> Field(IReadOnlyBattleState state, GridPos start, GroundState kind) =>
        Connected(start, c => state.Ground.Has(c, kind));

    /// <summary>A breadth-first walk (8 directions) from <paramref name="start"/> over the cells that pass <paramref name="holds"/>.</summary>
    private static List<GridPos> Connected(GridPos start, Func<GridPos, bool> holds)
    {
        if (!holds(start))
        {
            return [];
        }

        var seen = new HashSet<GridPos> { start };
        var order = new List<GridPos>();
        var open = new Queue<GridPos>([start]);
        while (open.TryDequeue(out var cell))
        {
            order.Add(cell);
            foreach (var next in TerrainEffects.Neighbours(cell).Where(n => holds(n) && seen.Add(n)))
            {
                open.Enqueue(next);
            }
        }

        return order;
    }

    /// <summary>Whether <paramref name="cells"/> form one group, each touching another (8 directions).</summary>
    private static bool Connected(IReadOnlyList<GridPos> cells)
    {
        var set = cells.ToHashSet();
        return cells.Count == 0 || Connected(cells[0], set.Contains).Count == set.Count;
    }

    private static IEnumerable<GridPos> Board(IReadOnlyBattleState state)
    {
        for (var y = 0; y < state.Map.Height; y++)
        {
            for (var x = 0; x < state.Map.Width; x++)
            {
                yield return new GridPos(x, y);
            }
        }
    }

    private static List<GridPos> Sorted(IEnumerable<GridPos> cells) =>
        cells.Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
}
