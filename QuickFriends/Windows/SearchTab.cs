using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using QuickFriends.Core;

namespace QuickFriends.Windows;

internal sealed class SearchTab(PlayerSearch search, Func<SearchChoices> loadChoices, RowMenu menu)
{
    private const int MaxNameBytes = 15;
    private const float FieldWidth = 140;
    private const float LevelDragSpeed = 0.3f;
    private const int JobColumns = 4;

    private readonly PersonTable table = new("search", PersonTable.SearchButtons, search.Run, found => menu.Open(PersonList.Search, found.ContentId));
    private readonly CachedText<(int Total, int Shown)> foundText = new(k => StatusText.Found(k.Total, k.Shown));
    private SearchQuery query = new();
    private Fields? fields;

    public void Draw()
    {
        this.fields ??= new Fields(loadChoices());
        search.Update();
        var start = this.DrawPerson();
        this.DrawPlace(this.fields);

        var canSearch = !search.IsWaiting && !GameActions.IsInDuty;
        ImGui.BeginDisabled(!canSearch);
        start |= Theme.PrimaryButton("Search now");
        ImGui.EndDisabled();
        if (start && canSearch)
            search.Start(this.query, this.fields.Choices.Everywhere);
        ImGui.SameLine();
        if (ImGui.Button("Reset"))
            this.query = new SearchQuery();
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Muted, this.ResultText());

        ImGui.Spacing();
        this.table.Draw(search.Results, ImGui.GetContentRegionAvail().Y);
    }

    public void Leave() => search.Leave();

    private string ResultText()
    {
        if (GameActions.IsInDuty)
            return "Search does not work inside a duty.";
        if (search.TimedOut || search.Refused)
            return "The game did not answer. Try again in a moment.";
        return search.Started ? this.foundText.For((search.Total, search.Results.Count)) : "Finds players on your current world, up to 200.";
    }

    private bool DrawPerson()
    {
        var width = FieldWidth * ImGuiHelpers.GlobalScale;
        var name = this.query.Name;
        ImGui.SetNextItemWidth(width);
        if (ImGui.InputTextWithHint("##name", "Name", ref name, MaxNameBytes))
            this.query.Name = name;
        var entered = Theme.Entered();

        NextField(1);
        var half = (width - ImGui.GetStyle().ItemSpacing.X) / 2;
        if (Theme.Toggle("First", !this.query.ByLastName, half))
            this.query.ByLastName = false;
        ImGui.SameLine();
        if (Theme.Toggle("Last", this.query.ByLastName, half))
            this.query.ByLastName = true;

        NextField(2);
        this.DrawLevels(width);
        NextField(3);
        this.query.Languages = LanguageToggles.Draw("search", this.query.Languages, "Only players with this language") ?? this.query.Languages;
        return entered;
    }

    private static void NextField(int column)
    {
        var style = ImGui.GetStyle();
        ImGui.SameLine(style.WindowPadding.X + (column * ((FieldWidth * ImGuiHelpers.GlobalScale) + style.ItemSpacing.X)));
    }

    private void DrawLevels(float width)
    {
        var (min, max) = (this.query.LevelMin, this.query.LevelMax);
        ImGui.SetNextItemWidth(width);
        ImGui.DragIntRange2("##levels", ref min, ref max, LevelDragSpeed, SearchQuery.LowestLevel, SearchQuery.HighestLevel, "Lv %d", "Lv %d", ImGuiSliderFlags.AlwaysClamp);
        Theme.ResetOnRightClick(ref min, SearchQuery.LowestLevel);
        Theme.ResetOnRightClick(ref max, SearchQuery.HighestLevel);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Lowest and highest level. Drag to change, double click to type, right click to reset.");
        (this.query.LevelMin, this.query.LevelMax) = (min, max);
    }

    private void DrawPlace(Fields inputs)
    {
        var width = FieldWidth * ImGuiHelpers.GlobalScale;
        this.query.Jobs = inputs.Jobs.Draw(this.query.Jobs, width);
        NextField(1);
        inputs.Locations.Draw(this.query.Locations, width);
        NextField(2);
        this.query.Statuses = inputs.Statuses.Draw(this.query.Statuses, width);
        NextField(3);
        this.query.Companies = (byte)inputs.Companies.Draw(this.query.Companies, width);
    }

    private sealed class Fields(SearchChoices choices)
    {
        public SearchChoices Choices => choices;

        public ChoiceCombo Jobs { get; } = new("##jobs", "Any job", "jobs", choices.Jobs, JobColumns);

        public LocationCombo Locations { get; } = new(choices.Regions);

        public ChoiceCombo Statuses { get; } = new("##statuses", "Any status", "statuses", choices.Statuses);

        public ChoiceCombo Companies { get; } = new("##companies", "Any company", "companies", choices.Companies);
    }
}
