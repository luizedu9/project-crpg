using Crpg.Core.Units;

namespace Crpg.Game.Presentation.Units;

/// <summary>Unit views by <see cref="UnitId"/> — identity across layers is the id, never node references (PROJECT_SPEC §3.3).</summary>
public sealed class UnitViewRegistry
{
    private readonly Dictionary<UnitId, UnitView> _views = new();

    /// <summary>All registered views.</summary>
    public IEnumerable<UnitView> All => _views.Values;

    /// <summary>Registers <paramref name="view"/>; throws on a duplicate id.</summary>
    public void Add(UnitView view) => _views.Add(view.Id, view);

    /// <summary>The view for <paramref name="id"/>; throws if missing.</summary>
    /// <summary>The view of <paramref name="id"/>, or null when it has none.</summary>
    public UnitView? Find(UnitId id) => _views.GetValueOrDefault(id);

    /// <summary>The view of <paramref name="id"/>; throws when it has none.</summary>
    public UnitView Get(UnitId id) =>
        _views.TryGetValue(id, out var view) ? view : throw new KeyNotFoundException($"No view for unit '{id}'.");
}
