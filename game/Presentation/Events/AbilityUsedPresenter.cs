using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Game.Presentation.Board;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;

namespace Crpg.Game.Presentation.Events;

/// <summary>
/// Plays the user's ability animation toward the target — the swing for weapon and innate abilities, the effect's motion
/// (cast, raise, sweep) for spells — then the ability's effect (projectile, area, beam…), toward both targets at once for
/// a two-target spell (Forked Spark).
/// </summary>
public sealed class AbilityUsedPresenter(UnitViewRegistry units, GridLayout layout, FeedbackLayer feedback)
    : IEventPresenter<AbilityUsed>
{
    /// <inheritdoc />
    public async Task PresentAsync(AbilityUsed battleEvent)
    {
        var user = units.Get(battleEvent.User);
        var target = layout.CellCenter(battleEvent.Target);
        user.Visual.SetFacing(target - user.GlobalPosition);
        var effect = feedback.CreateEffect(battleEvent.VisualId);
        var motion = battleEvent.Source == AbilitySource.Spell ? effect.Motion : AbilityMotion.Strike;
        await user.Visual.PlayAbilityAsync(motion, target, battleEvent.Source == AbilitySource.Weapon);
        if (battleEvent.SecondTarget is not { } second)
        {
            await feedback.PlayEffectAsync(effect, user.GlobalPosition, target);
            return;
        }

        await Task.WhenAll(
            feedback.PlayEffectAsync(effect, user.GlobalPosition, target),
            feedback.PlayEffectAsync(battleEvent.VisualId, user.GlobalPosition, layout.CellCenter(second)));
    }
}
