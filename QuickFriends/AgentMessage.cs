using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace QuickFriends;

internal static unsafe class AgentMessage
{
    public static void Send(AgentInterface* agent, ReadOnlySpan<int> numbers)
    {
        var values = stackalloc AtkValue[numbers.Length];
        for (var i = 0; i < numbers.Length; i++)
            values[i].SetInt(numbers[i]);
        AtkValue result = default;
        agent->ReceiveEvent(&result, values, (uint)numbers.Length, 0);
    }
}
