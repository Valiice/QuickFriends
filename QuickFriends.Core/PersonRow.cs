namespace QuickFriends.Core;

public sealed record PersonRow
{
    public ulong ContentId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string HomeWorld { get; init; } = string.Empty;

    public string CurrentWorld { get; init; } = string.Empty;

    public string Place { get; init; } = string.Empty;

    public bool OnOtherWorld { get; init; }

    public string FreeCompany { get; init; } = string.Empty;

    public byte Job { get; init; }

    public string Level { get; init; } = string.Empty;

    public int Group { get; init; }

    public byte Languages { get; init; }

    public byte ClientLanguage { get; init; }

    public int Number { get; init; }

    public int Since { get; init; }

    public bool Online { get; init; }

    public uint StatusIcon { get; init; }

    public uint CompanyIcon { get; init; }

    public PersonAction Actions { get; init; }

    public string Note { get; init; } = string.Empty;

    public string OldNames { get; init; } = string.Empty;

    public long SeenAt { get; init; }

    public string LastSeen { get; init; } = string.Empty;

    public uint? Color { get; init; }

    public bool WantsToBeFriends { get; init; }
}
