using System.Globalization;
using Lumina.Excel.Sheets;

namespace QuickFriends;

internal sealed record Choice(string Name, uint Icon, ulong Bit);

internal sealed record Place(ushort Id, string Name);

internal sealed record Region(string Name, IReadOnlyList<Place> Places);

internal sealed class SearchChoices
{
    private const uint FirstJobIcon = 62000;

    // The statuses the game's own search window offers, in its order.
    private static readonly int[] SearchedStatuses = [47, 26, 23, 36, 21, 17, 43, 15, 12, 32, 31, 27, 28, 29, 30, 22];

    public SearchChoices(OnlineStatuses statuses)
    {
        this.Jobs = Services.DataManager.GetExcelSheet<ClassJob>()
            .Where(job => job.UIPriority > 0)
            .OrderBy(job => job.UIPriority)
            .Select(job => new Choice(CultureInfo.InvariantCulture.TextInfo.ToTitleCase(job.Name.ExtractText()), FirstJobIcon + job.RowId, 1ul << (int)(job.RowId - 1)))
            .ToArray();
        this.Regions = Services.DataManager.GetExcelSheet<PlayerSearchSubLocation>()
            .Where(place => place.PlaceName.RowId != 0 && place.Location.IsValid)
            .OrderBy(place => place.SortKey)
            .GroupBy(place => place.Location.RowId)
            .OrderBy(region => region.First().Location.Value.SortKey)
            .Select(region => new Region(
                region.First().Location.Value.Name.ExtractText(),
                region.Select(place => new Place((ushort)place.PlaceName.RowId, place.PlaceName.Value.Name.ExtractText())).ToArray()))
            .ToArray();
        this.Everywhere = this.Regions.SelectMany(region => region.Places).Select(place => place.Id).ToArray();
        this.Statuses = SearchedStatuses.Select(id => new Choice(statuses[id].Name, statuses[id].Icon, 1ul << id)).ToArray();
        this.Companies = Services.DataManager.GetExcelSheet<GrandCompany>()
            .Where(company => company.RowId != 0)
            .Select(company => new Choice(company.Name.ExtractText(), RowBuilder.FirstCompanyIcon + company.RowId, 1ul << (int)company.RowId))
            .ToArray();
    }

    public IReadOnlyList<Choice> Jobs { get; }

    public IReadOnlyList<Region> Regions { get; }

    public IReadOnlyCollection<ushort> Everywhere { get; }

    public IReadOnlyList<Choice> Statuses { get; }

    public IReadOnlyList<Choice> Companies { get; }
}
