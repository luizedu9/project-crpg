using System.Globalization;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;

namespace Crpg.Game.Battle;

/// <summary>
/// Who and where a cheat line applies (PROJECT_SPEC §4.12), fixed when F2 opens the console: <paramref name="Target"/> —
/// the unit under the mouse, else <paramref name="Self"/>; <paramref name="Self"/> — the hero acting now, else the
/// exploring leader (it is the one <c>tp</c> moves); <paramref name="Cell"/> — the cell under the mouse.
/// </summary>
public sealed record CheatContext(UnitId? Target, UnitId? Self, GridPos? Cell);

/// <summary>What a cheat line gives: a command to send, or text to print (help, lists, a mistake).</summary>
public sealed record CheatLine(CheatCommand? Command, string? Reply)
{
    /// <summary>Text only.</summary>
    public static CheatLine Text(string reply) => new(null, reply);
}

/// <summary>
/// Turns a line typed in the cheat console (PROJECT_SPEC §4.12) into a <see cref="CheatCommand"/>. Words are
/// case-insensitive; a missing number takes the cheat's default.
/// </summary>
public static class CheatParser
{
    /// <summary>Every cheat: usage and what it does (the <c>help</c> text).</summary>
    public static IReadOnlyList<(string Usage, string Does)> Help { get; } =
    [
        ("help", "this list"),
        ("clear", "empty the console"),
        ("level <1-12>", "set the whole party's level (up or down)"),
        ("xp <n>", "give every hero n XP"),
        ("hp [n]", "heal n HP (full without n); a Downed or Unconscious hero gets up"),
        ("damage <n>", "deal n plain damage"),
        ("kill", "take the target to 0 HP (a Downed hero falls Unconscious)"),
        ("killall", "defeat every enemy on the map"),
        ("remove", "take the target out of play for this map (no drops, no XP)"),
        ("mana [n]", "set Mana (full without n); also kinetic, heat (or thermal), catalyst, solvent, precipitate"),
        ("magic", "fill every pool the target has"),
        ("tokens [n]", "set the acting unit's action tokens (the turn's count without n)"),
        ("reaction", "give the reaction back"),
        ("gold <n>", "add gold (negative takes)"),
        ("item <id> [qty]", "put an item in the bag"),
        ("items [text]", "list item ids (those containing text)"),
        ("cond <id>", "give a condition"),
        ("conds", "list condition ids"),
        ("cleanse", "remove every condition"),
        ("tp", "teleport the acting hero / leader to the cell under the mouse"),
        ("full", "full HP, pools, tokens, reaction, no conditions"),
        ("god", "toggle god mode: no tokens or pools spent, a spell any number of times a turn"),
    ];

    private static readonly Dictionary<string, PoolKind> Pools = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mana"] = PoolKind.Mana,
        ["kinetic"] = PoolKind.Kinetic,
        ["heat"] = PoolKind.Heat,
        ["thermal"] = PoolKind.Heat,
        ["catalyst"] = PoolKind.Catalyst,
        ["solvent"] = PoolKind.Solvent,
        ["precipitate"] = PoolKind.Precipitate,
    };

    /// <summary>
    /// The cheat <paramref name="line"/> asks for in <paramref name="context"/>; <paramref name="state"/> lists the
    /// conditions, <paramref name="findItem"/> / <paramref name="items"/> find and list the items. <c>clear</c> is
    /// left to the console (an empty reply).
    /// </summary>
    public static CheatLine Parse(
        string line,
        CheatContext context,
        IReadOnlyBattleState state,
        Func<string, ItemDefinition?> findItem,
        Func<IReadOnlyList<ItemDefinition>> items)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(state);
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return CheatLine.Text("");
        }

        var verb = words[0].ToLowerInvariant();
        var target = context.Target ?? context.Self;
        int? number = null;
        if (words.Length > 1 && verb is not ("item" or "items" or "cond"))
        {
            if (!int.TryParse(words[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
            {
                return CheatLine.Text($"'{words[1]}' is not a number.");
            }

            number = parsed;
        }

        CheatLine On(CheatKind kind, int? amount = null, PoolKind? pool = null, ItemStack? item = null, string? condition = null) =>
            target is { } unit
                ? new CheatLine(new CheatCommand(unit, kind, amount, pool, Item: item, ConditionId: condition), null)
                : CheatLine.Text("No target: hover a unit, or open the console on a hero's turn or while exploring.");

        // the party levels together (Rulebook §3.4): any hero can carry it, no target needed
        CheatLine OnParty(CheatKind kind, int? amount) =>
            (target ?? state.Units.FirstOrDefault(u => u.IsHero)?.Id) is { } carrier
                ? new CheatLine(new CheatCommand(carrier, kind, amount), null)
                : CheatLine.Text("No hero in this battle.");

        CheatLine Needs(string usage) => CheatLine.Text($"Usage: {usage}");

        switch (verb)
        {
            case "help" or "?":
                return CheatLine.Text(string.Join("\n", Help.Select(h => $"  {h.Usage,-18} {h.Does}")));
            case "clear":
                return CheatLine.Text("");
            case "level" or "lvl":
                return number is null ? Needs("level <1-12>") : OnParty(CheatKind.Level, number);
            case "xp":
                return number is null ? Needs("xp <n>") : OnParty(CheatKind.Xp, number);
            case "hp" or "heal" or "life":
                return On(CheatKind.Heal, number);
            case "damage" or "dmg" or "hurt":
                return number is null ? Needs("damage <n>") : On(CheatKind.Damage, number);
            case "kill":
                return On(CheatKind.Kill);
            case "killall":
                return (context.Self ?? target) is { } killer
                    ? new CheatLine(new CheatCommand(killer, CheatKind.KillEnemies), null)
                    : On(CheatKind.KillEnemies);
            case "remove" or "bench":
                return On(CheatKind.Remove);
            case var name when Pools.TryGetValue(name, out var pool):
                return On(CheatKind.Pool, number, pool);
            case "magic" or "pools":
                return On(CheatKind.FillPools);
            case "tokens" or "ap":
                return context.Self is { } actor
                    ? new CheatLine(new CheatCommand(actor, CheatKind.Tokens, number), null)
                    : CheatLine.Text("Tokens only on a hero's turn.");
            case "reaction":
                return On(CheatKind.Reaction);
            case "gold":
                return number is null ? Needs("gold <n>") : On(CheatKind.Gold, number);
            case "item" or "give":
                return Item(words, findItem, On, Needs);
            case "items":
                var filter = words.Length > 1 ? words[1] : "";
                var found = items().Where(i => i.Id.Contains(filter, StringComparison.OrdinalIgnoreCase)
                    || i.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
                return CheatLine.Text(found.Count == 0
                    ? "No item matches."
                    : string.Join("\n", found.Select(i => $"  {i.Id,-28} {i.Name}")));
            case "cond" or "condition":
                if (words.Length < 2)
                {
                    return Needs("cond <id> (conds lists them)");
                }

                var id = words[1].ToLowerInvariant();
                return state.Rules.Conditions.All.Any(c => c.Id == id)
                    ? On(CheatKind.Condition, condition: id)
                    : CheatLine.Text($"No condition '{id}' (conds lists them).");
            case "conds" or "conditions":
                return CheatLine.Text(string.Join("\n", state.Rules.Conditions.All.Select(c => $"  {c.Id,-20} {c.Name}")));
            case "cleanse":
                return On(CheatKind.Cleanse);
            case "tp" or "teleport":
                return context.Self is not { } mover ? CheatLine.Text("No hero to move: open the console on a hero's turn or while exploring.")
                    : context.Cell is not { } cell ? CheatLine.Text("Hover the destination cell, then press F2.")
                    : new CheatLine(new CheatCommand(mover, CheatKind.Teleport, Cell: cell), null);
            case "full" or "restore":
                return On(CheatKind.Restore);
            case "god" or "godmode":
                return On(CheatKind.God);
            default:
                return CheatLine.Text($"Unknown cheat '{verb}' — type help.");
        }
    }

    private static CheatLine Item(
        string[] words,
        Func<string, ItemDefinition?> findItem,
        Func<CheatKind, int?, PoolKind?, ItemStack?, string?, CheatLine> on,
        Func<string, CheatLine> needs)
    {
        if (words.Length < 2)
        {
            return needs("item <id> [qty] (items lists them)");
        }

        if (findItem(words[1]) is not { } item)
        {
            return CheatLine.Text($"No item '{words[1]}' (items lists them).");
        }

        var quantity = 1;
        if (words.Length > 2
            && (!int.TryParse(words[2], NumberStyles.None, CultureInfo.InvariantCulture, out quantity) || quantity < 1))
        {
            return CheatLine.Text($"'{words[2]}' is not a quantity.");
        }

        return on(CheatKind.Item, null, null, new ItemStack(item, quantity), null);
    }
}
