using System.Buffers.Binary;

namespace QuickFriends.Core;

public static class PageRequest
{
    public const int Bytes = 0x40;
    public const int RequestIdOffset = 0x2B;

    private const uint Type = 0x184;
    private const ulong PayloadLength = 0x20;
    private const int StartIndexOffset = 0x28;

    public static bool IsPageRequest(ReadOnlySpan<byte> packet) => BinaryPrimitives.ReadUInt32LittleEndian(packet) == Type;

    public static bool IsFollowUp(ReadOnlySpan<byte> packet, PageHeader page) =>
        IsPageRequest(packet)
        && BinaryPrimitives.ReadUInt64LittleEndian(packet[0x08..]) == PayloadLength
        && BinaryPrimitives.ReadUInt64LittleEndian(packet[0x20..]) == page.Owner
        && StartIndex(packet) == page.NextIndex
        && packet[0x2A] == page.Kind
        && packet[RequestIdOffset] == page.RequestId
        && packet[0x2C] == page.Flag;

    public static ushort StartIndex(ReadOnlySpan<byte> packet) => BinaryPrimitives.ReadUInt16LittleEndian(packet[StartIndexOffset..]);

    public static void SetStartIndex(Span<byte> packet, ushort index) => BinaryPrimitives.WriteUInt16LittleEndian(packet[StartIndexOffset..], index);
}
