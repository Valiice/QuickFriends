using System.Buffers.Binary;

namespace QuickFriends.Core;

public readonly record struct PageHeader(ulong Owner, ushort NextIndex, ushort StartIndex, byte Kind, byte RequestId, byte Flag)
{
    public const int FriendsPerPage = 10;
    public const int PageBytes = HeaderBytes + (FriendsPerPage * FriendBytes);

    private const int HeaderBytes = 0x10;
    private const int FriendBytes = 0x70;

    public bool IsLast => this.NextIndex == 0;

    public static PageHeader Read(ReadOnlySpan<byte> page) => new(
        BinaryPrimitives.ReadUInt64LittleEndian(page),
        BinaryPrimitives.ReadUInt16LittleEndian(page[0x08..]),
        BinaryPrimitives.ReadUInt16LittleEndian(page[0x0A..]),
        page[0x0C],
        page[0x0D],
        page[0x0E]);
}
