using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// The named choices a spell offers at a target (<c>UseAbilityCommand.Option</c>; Rulebook §17): Transmute's conversions
/// of the cell's states, Transpose's field when the cell holds several, Exchange's conditions held in its area. Empty for
/// other spells; a spell that offers choices but has none at a target can't be cast there.
/// </summary>
public static class SpellOptions
{
    /// <summary>The choices <paramref name="caster"/>'s <paramref name="ability"/> offers at <paramref name="target"/>.</summary>
    public static IReadOnlyList<SpellOption> For(
        IReadOnlyBattleState state, Unit caster, AbilityDefinition ability, GridPos target)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(ability);
        return ability.Spell is { } spell ? Transmutation.Options(state, caster, ability, spell, target) : [];
    }

    /// <summary>Whether <paramref name="ability"/>'s spell offers named choices.</summary>
    public static bool Offers(AbilityDefinition ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        return ability.Spell?.Effects.Any(e => e is TransmuteEffect or TransposeEffect or ExchangeEffect) == true;
    }

    /// <summary>The option <paramref name="id"/> names among <paramref name="options"/> (null: the first); null when none.</summary>
    public static SpellOption? Pick(IReadOnlyList<SpellOption> options, string? id)
    {
        ArgumentNullException.ThrowIfNull(options);
        return id is null ? options.FirstOrDefault() : options.FirstOrDefault(o => o.Id == id);
    }
}
