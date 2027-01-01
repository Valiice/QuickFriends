namespace QuickFriends.Core;

public enum FriendSort
{
    Oldest,
    Newest,
    Name,
    HomeWorld,
    CurrentWorld,
    Location,
    Company,
    Job,
    Group,
    Color,
}

public sealed class FriendFilter
{
    public const int AllGroups = 0xFF;

    public string Search { get; set; } = string.Empty;

    public int Groups { get; set; } = AllGroups;

    public FriendSort Sort { get; set; } = FriendSort.Name;

    public bool OnlineFirst { get; set; } = true;

    public bool GroupsFirst { get; set; }

    public void Apply(IReadOnlyList<PersonRow> all, List<PersonRow> visible)
    {
        var search = this.Search.Trim();
        visible.Clear();
        foreach (var friend in all)
        {
            if ((friend.WantsToBeFriends || (this.Groups & (1 << friend.Group)) != 0) && Matches(friend, search))
                visible.Add(friend);
        }

        visible.Sort(this.Compare);
    }

    private static bool Matches(PersonRow friend, string search) =>
        search.Length == 0
        || friend.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || friend.Note.Contains(search, StringComparison.OrdinalIgnoreCase)
        || friend.OldNames.Contains(search, StringComparison.OrdinalIgnoreCase)
        || friend.HomeWorld.Contains(search, StringComparison.OrdinalIgnoreCase);

    private static int BlankLast(string a, string b) =>
        a.Length == 0 || b.Length == 0 ? b.Length.CompareTo(a.Length) : string.Compare(a, b, StringComparison.OrdinalIgnoreCase);

    private static int ZeroLast(uint a, uint b) => a == 0 || b == 0 ? b.CompareTo(a) : a.CompareTo(b);

    private int Compare(PersonRow a, PersonRow b)
    {
        if (a.WantsToBeFriends != b.WantsToBeFriends)
            return a.WantsToBeFriends ? -1 : 1;
        if (this.OnlineFirst && a.Online != b.Online)
            return a.Online ? -1 : 1;
        if (this.GroupsFirst && a.Group != b.Group)
            return ZeroLast((uint)a.Group, (uint)b.Group);

        var order = this.Sort switch
        {
            FriendSort.Oldest => a.Since.CompareTo(b.Since),
            FriendSort.Newest => b.Since.CompareTo(a.Since),
            FriendSort.HomeWorld => BlankLast(a.HomeWorld, b.HomeWorld),
            FriendSort.CurrentWorld => BlankLast(a.CurrentWorld, b.CurrentWorld),
            FriendSort.Location => BlankLast(a.Place, b.Place),
            FriendSort.Company => BlankLast(a.FreeCompany, b.FreeCompany),
            FriendSort.Job => ZeroLast(a.Job, b.Job),
            FriendSort.Group => ZeroLast((uint)a.Group, (uint)b.Group),
            FriendSort.Color => ZeroLast(a.Color ?? 0, b.Color ?? 0),
            _ => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase),
        };
        return order != 0 ? order : a.Number.CompareTo(b.Number);
    }
}
