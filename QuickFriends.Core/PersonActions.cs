namespace QuickFriends.Core;

[Flags]
public enum PersonAction
{
    None = 0,
    Estate = 1,
    Invite = 2,
    PartyFinder = 4,
    Tell = 8,
    Plate = 16,
    SearchInfo = 32,
    Recheck = 64,
    MoveUp = 128,
    MoveDown = 256,
    Promote = 512,
    Kick = 1024,
    Answer = 2048,
    Accept = 4096,
}

public readonly record struct PersonSituation
{
    public bool Pending { get; init; }

    public bool CanAnswer { get; init; }

    public bool HasName { get; init; }

    public bool Online { get; init; }

    public bool Busy { get; init; }

    public bool InParty { get; init; }

    public bool Recruiting { get; init; }

    public bool OnMyWorld { get; init; }

    public bool OnMyDataCenter { get; init; }

    public bool LivesOnMyWorld { get; init; }

    public bool IsFriend { get; init; }

    public bool ShownFromOtherWorld { get; init; }

    public bool CanInvite { get; init; }
}

public static class PersonActions
{
    public static PersonAction For(PersonSituation person)
    {
        if (person.Pending && !person.CanAnswer)
            return PersonAction.None;
        if (person.Pending)
            return person.HasName ? PersonAction.Answer | PersonAction.Accept : PersonAction.Answer;

        var reachable = person.Online && person.OnMyDataCenter;
        var actions = PersonAction.None;
        if (person.IsFriend && person.LivesOnMyWorld)
            actions |= PersonAction.Estate;
        if (reachable && person.Recruiting)
            actions |= PersonAction.PartyFinder;
        else if (reachable && person.CanInvite && !person.InParty && !person.Busy)
            actions |= PersonAction.Invite;
        if (reachable && !person.Busy)
            actions |= PersonAction.Tell;
        if (person.OnMyDataCenter)
            actions |= PersonAction.Plate;
        if (person.OnMyWorld)
            actions |= PersonAction.SearchInfo;
        if (person.IsFriend && person.ShownFromOtherWorld)
            actions |= PersonAction.Recheck;
        return actions;
    }

    public static PersonAction ForPartyMember(PersonSituation member, PartyState party, int position, bool isMe)
    {
        var actions = For(member);
        if (isMe)
            actions &= ~PersonAction.Tell;
        if (party.Members < 2)
            return actions;

        // The game always keeps you at the top of your own party list.
        if (position > 1)
            actions |= PersonAction.MoveUp;
        if (position > 0 && position < party.Members - 1)
            actions |= PersonAction.MoveDown;
        if (party.IsLeader && !isMe)
            actions |= PersonAction.Promote | PersonAction.Kick;
        return actions;
    }
}
