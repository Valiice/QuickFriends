namespace QuickFriends.Core;

public readonly record struct PartyBonus(int Percent, string Roles)
{
    private static readonly string[] RoleNames = ["Tank", "Healer", "Melee", "Physical ranged", "Magical ranged"];

    private const byte Melee = 3;
    private const byte MeleeJobRole = 2;

    // The game's bonus column groups jobs by main stat, which puts Ninja and Viper with the physical ranged jobs.
    public static byte RoleOf(byte partyBonus, byte jobRole) => jobRole == MeleeJobRole ? Melee : partyBonus;

    // Roles are numbered from 1 in the game's data, and 0 means the job gives no bonus.
    public static PartyBonus For(ReadOnlySpan<byte> roles)
    {
        Span<int> counts = stackalloc int[RoleNames.Length];
        foreach (var role in roles)
        {
            if (role > 0 && role <= counts.Length)
                counts[role - 1]++;
        }

        var different = counts.Length - counts.Count(0);
        var text = new string[RoleNames.Length];
        for (var i = 0; i < text.Length; i++)
            text[i] = $"{RoleNames[i]} {counts[i]}";
        return new PartyBonus(roles.Length > 1 ? different : 0, string.Join("   ", text));
    }
}
