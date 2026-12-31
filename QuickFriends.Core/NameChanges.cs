namespace QuickFriends.Core;

public static class NameChanges
{
    public static Dictionary<(string Name, uint World), string> OldNames(IEnumerable<((string Name, uint World) Now, (string Name, uint World)[] Before)> histories)
    {
        var oldNames = new Dictionary<(string Name, uint World), string>();
        foreach (var (now, before) in histories)
        {
            var names = string.Join(", ", before.Select(old => old.Name).Distinct().Where(name => name != now.Name));
            if (names.Length > 0)
                oldNames[now] = names;
        }

        return oldNames;
    }
}
