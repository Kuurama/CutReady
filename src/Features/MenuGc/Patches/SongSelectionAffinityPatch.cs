using HMUI;
using SiraUtil.Affinity;

namespace CutReady.Features.MenuGc.Patches;

/// <summary>
/// Start before the table dispatches song previews and detail updates to subscribers.
/// </summary>
internal sealed class SongSelectionAffinityPatch(MenuCollection collection) : IAffinity
{
    [AffinityPrefix]
    [AffinityPatch(typeof(LevelCollectionTableView), nameof(LevelCollectionTableView.HandleDidSelectCellWithIndex))]
    private void SelectCellPrefix(TableView tableView) => collection.OnSelection(tableView);
}
