using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>Builds a <see cref="BattleEngine"/> from an ASCII map whose letters are units (id = the letter).</summary>
public sealed class TestBattle
{
    private TestBattle(BattleEngine engine, ParsedMap parsed)
    {
        Engine = engine;
        Parsed = parsed;
    }

    /// <summary>The engine under test.</summary>
    public BattleEngine Engine { get; }

    /// <summary>The parsed map and its markers.</summary>
    public ParsedMap Parsed { get; }

    /// <summary>Shortcut for <c>Engine.State</c>.</summary>
    public IReadOnlyBattleState State => Engine.State;

    /// <summary>The unit id used for <paramref name="marker"/>.</summary>
    public static UnitId Id(char marker) => new(marker.ToString());

    /// <summary>Creates (not started) a battle; units are placed in argument order at their marker cells.</summary>
    public static TestBattle Create(
        string[] rows, IDiceRoller dice, params (char Marker, UnitDefinition Definition, Faction Faction)[] units) =>
        Create(rows, dice, null, units);

    /// <summary>Creates (not started) a battle with custom <paramref name="rules"/> (null = defaults).</summary>
    public static TestBattle Create(
        string[] rows,
        IDiceRoller dice,
        RulesConfig? rules,
        params (char Marker, UnitDefinition Definition, Faction Faction)[] units)
    {
        var parsed = TestMap.Parse(rows);
        var placements = units.Select(u => new UnitPlacement(Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker)));
        return new TestBattle(new BattleEngine(new BattleSetup(parsed.Map, placements.ToList(), rules), dice), parsed);
    }

    /// <summary>Creates and starts a battle (consumes one initiative roll per unit, in argument order).</summary>
    public static TestBattle Started(
        string[] rows, IDiceRoller dice, params (char Marker, UnitDefinition Definition, Faction Faction)[] units) =>
        Started(rows, dice, null, units);

    /// <summary>Creates and starts a battle with custom <paramref name="rules"/> (null = defaults).</summary>
    public static TestBattle Started(
        string[] rows,
        IDiceRoller dice,
        RulesConfig? rules,
        params (char Marker, UnitDefinition Definition, Faction Faction)[] units)
    {
        var battle = Create(rows, dice, rules, units);
        battle.Engine.Start();
        return battle;
    }

    /// <summary>The unit for <paramref name="marker"/>.</summary>
    public Unit UnitOf(char marker) => State.GetUnit(Id(marker));

    /// <summary>Executes a move.</summary>
    public CommandResult Move(char marker, GridPos destination) =>
        Engine.Execute(new MoveCommand(Id(marker), destination));

    /// <summary>Executes an ability on the current cell of the unit <paramref name="target"/>.</summary>
    public CommandResult Use(char marker, AbilityDefinition ability, char target) =>
        Use(marker, ability, UnitOf(target).Position);

    /// <summary>Executes an ability on a cell.</summary>
    public CommandResult Use(char marker, AbilityDefinition ability, GridPos target) =>
        Engine.Execute(new UseAbilityCommand(Id(marker), ability.Id, target));

    /// <summary>Ends the unit's turn.</summary>
    public CommandResult EndTurn(char marker) => Engine.Execute(new EndTurnCommand(Id(marker)));
}
