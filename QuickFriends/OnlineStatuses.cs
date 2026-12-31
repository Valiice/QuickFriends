using Lumina.Excel.Sheets;

namespace QuickFriends;

internal sealed class OnlineStatuses
{
    public const int Busy = 12;
    public const int Away = 17;
    public const int LookingToMeld = 21;
    public const int RolePlaying = 22;
    public const int LookingForParty = 23;
    public const int Mentor = 27;
    public const int BattleMentor = 28;
    public const int TradeMentor = 29;
    public const int NewAdventurer = 32;
    public const int Online = 47;
    private const int Offline = 10;
    private const int Count = 48;

    private readonly (string Name, uint Icon)[] all;
    private readonly int[] byPriority;

    public OnlineStatuses()
    {
        var rows = Services.DataManager.GetExcelSheet<OnlineStatus>().Where(row => row.RowId < Count).ToArray();
        this.all = rows.Select(row => (row.Name.ExtractText(), row.Icon)).ToArray();
        // The game shows the listed status with the lowest priority number, and 0 means least important.
        this.byPriority = rows
            .Where(row => row.List)
            .OrderBy(row => row.Priority == 0 ? int.MaxValue : row.Priority)
            .Select(row => (int)row.RowId)
            .ToArray();
    }

    public (string Name, uint Icon) this[int id] => this.all[id];

    public int Shown(ulong state)
    {
        foreach (var id in this.byPriority)
        {
            if ((state & (1ul << id)) != 0)
                return id;
        }

        return Offline;
    }
}
