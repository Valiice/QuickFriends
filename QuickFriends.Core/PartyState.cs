namespace QuickFriends.Core;

[Flags]
public enum PartyCommand
{
    None = 0,
    Leave = 1,
    Disband = 2,
    Sort = 4,
    Convert = 8,
}

public readonly record struct PartyState
{
    public int Members { get; init; }

    public bool IsLeader { get; init; }

    public bool IsCrossWorld { get; init; }

    public PartyCommand Commands
    {
        get
        {
            if (this.Members < 2)
                return PartyCommand.None;
            var commands = PartyCommand.Leave;
            if (this.Members > 2)
                commands |= PartyCommand.Sort;
            if (this.IsLeader)
                commands |= PartyCommand.Disband;
            if (this.IsLeader && this.IsCrossWorld)
                commands |= PartyCommand.Convert;
            return commands;
        }
    }
}
