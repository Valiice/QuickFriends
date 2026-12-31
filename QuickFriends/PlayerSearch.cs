using FFXIVClientStructs.FFXIV.Client.UI.Info;
using QuickFriends.Core;
using CharacterData = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData;
using StatusFlag = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData.OnlineStatus;

namespace QuickFriends;

internal sealed unsafe class PlayerSearch(RowBuilder builder)
{
    // Not named in ClientStructs: how many players the server found, sent before the players themselves.
    private const int TotalOffset = 0x188;
    private const int AnswerTimeoutMs = 10_000;

    private readonly ChangeCheck changes = new();
    private readonly List<PersonRow> results = [];
    private SearchProgress progress = new();
    private CharacterData[] found = [];
    private int[] levels = [];
    private long startedAt;

    public IReadOnlyList<PersonRow> Results => this.results;

    public int Total => this.progress.Total;

    public bool Started { get; private set; }

    public bool Refused { get; private set; }

    public bool TimedOut => this.Started && this.Total == SearchProgress.NoAnswerYet && Environment.TickCount64 - this.startedAt > AnswerTimeoutMs;

    public bool IsWaiting => this.Started && this.Total == SearchProgress.NoAnswerYet && !this.TimedOut;

    public void Start(SearchQuery query, IReadOnlyCollection<ushort> everywhere)
    {
        var search = InfoProxySearch.Instance();
        // The game leaves the end of a longer old name behind a shorter new one.
        search->Name.Clear();
        search->NameString = query.NameToSend;
        search->JobMask = query.JobsToSend;
        (search->LevelMin, search->LevelMax) = query.LevelsToSend;
        search->GrandCompanyMask = query.CompaniesToSend;
        search->LanguageMask = query.LanguagesToSend;
        search->OnlineStatusMask = query.StatusesToSend;
        search->LocationIDs.Clear();
        byte count = 0;
        foreach (var location in query.LocationsToSend(everywhere).Take(search->LocationIDs.Length))
            search->LocationIDs[count++] = location;
        search->LocationCount = count;

        this.results.Clear();
        this.found = [];
        this.changes.Reset();
        this.progress = new SearchProgress();
        this.startedAt = Environment.TickCount64;
        if (GameVersion.IsTested)
            *TotalField = SearchProgress.NoAnswerYet;
        search->ClearData();
        this.Started = search->RequestData();
        this.Refused = !this.Started;
        Diagnostics.Event($"search sent {this.Started}, {count} locations, jobs {query.JobsToSend:X}, levels {search->LevelMin} to {search->LevelMax}, statuses {query.StatusesToSend:X}, companies {query.CompaniesToSend:X}, languages {query.LanguagesToSend:X}, last name {query.ByLastName}");
    }

    public void Update()
    {
        if (this.Started && this.changes.IsDue())
            this.CheckResults();
    }

    public void Run(PersonAction action, PersonRow row)
    {
        var index = Array.FindIndex(this.found, person => person.ContentId == row.ContentId);
        if (index < 0)
            return;
        fixed (CharacterData* person = &this.found[index])
            GameActions.RunFor(action, row, person);
    }

    // Nobody watches the game's list while another tab is open, so what arrives then could be from someone else's search.
    public void Leave()
    {
        this.progress.Stop();
        if (this.Total == SearchProgress.NoAnswerYet)
            this.Clear();
    }

    public void Clear()
    {
        this.results.Clear();
        this.found = [];
        this.Started = false;
        this.Refused = false;
    }

    private static int* TotalField => (int*)((byte*)InfoProxySearch.Instance() + TotalOffset);

    private void CheckResults()
    {
        var search = InfoProxySearch.Instance();
        int? total = GameVersion.IsTested ? *TotalField : null;
        if (this.progress.Accept(total, search->CharDataSpan.Length))
        {
            this.found = search->CharDataSpan.ToArray();
            this.levels = new int[this.found.Length];
            for (var i = 0; i < this.levels.Length; i++)
                this.levels[i] = RowBuilder.Level(&search->InfoProxyCommonList, i);
        }

        var here = Surroundings.Now();
        if (!this.changes.HasChanged(this.found, HashCode.Combine(here, this.Total)))
            return;

        this.results.Clear();
        for (var i = 0; i < this.found.Length; i++)
            this.results.Add(builder.Build(this.found[i], PersonActions.For(RowBuilder.Situation(this.found[i], here)), this.levels[i]));
        if (Diagnostics.Enabled)
            Diagnostics.Event($"search has {this.found.Length} of {this.Total} players");
    }
}
