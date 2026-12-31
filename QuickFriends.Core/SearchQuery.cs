namespace QuickFriends.Core;

public sealed class SearchQuery
{
    public const int LowestLevel = 1;
    public const int HighestLevel = 100;
    private const ulong OnlineStatus = 1ul << 47;
    private const byte Every = 0xFF;

    public string Name { get; set; } = string.Empty;

    public bool ByLastName { get; set; }

    public ulong Jobs { get; set; }

    public int LevelMin { get; set; } = LowestLevel;

    public int LevelMax { get; set; } = HighestLevel;

    public HashSet<ushort> Locations { get; } = [];

    public ulong Statuses { get; set; }

    public byte Companies { get; set; }

    public byte Languages { get; set; }

    // The game marks a last name search with a space in front of the name.
    public string NameToSend
    {
        get
        {
            var name = this.Name.Trim();
            return this.ByLastName && name.Length > 0 ? " " + name : name;
        }
    }

    public ulong JobsToSend => this.Jobs == 0 ? ulong.MaxValue : this.Jobs;

    public ulong StatusesToSend => this.Statuses == 0 ? OnlineStatus : this.Statuses;

    public byte CompaniesToSend => this.Companies == 0 ? Every : this.Companies;

    public byte LanguagesToSend => this.Languages == 0 ? Every : this.Languages;

    public (ushort Min, ushort Max) LevelsToSend
    {
        get
        {
            var min = (ushort)Math.Clamp(this.LevelMin, LowestLevel, HighestLevel);
            var max = (ushort)Math.Clamp(this.LevelMax, LowestLevel, HighestLevel);
            return min <= max ? (min, max) : (max, min);
        }
    }

    // The server finds nobody when no location is listed, so everywhere has to be spelled out.
    public IReadOnlyCollection<ushort> LocationsToSend(IReadOnlyCollection<ushort> everywhere) => this.Locations.Count == 0 ? everywhere : this.Locations;
}
