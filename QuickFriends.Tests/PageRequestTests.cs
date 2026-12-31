using System.Buffers.Binary;
using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class PageRequestTests
{
    private static readonly PageHeader FirstPage = new(Owner: 7, NextIndex: 10, StartIndex: 0, Kind: 2, RequestId: 5, Flag: 0);

    [Fact]
    public void AcceptsTheGamesOwnFollowUp() => Assert.True(PageRequest.IsFollowUp(GameRequest(), FirstPage));

    [Theory]
    [InlineData(0x00)]
    [InlineData(0x08)]
    [InlineData(0x20)]
    [InlineData(0x28)]
    [InlineData(0x2A)]
    [InlineData(0x2B)]
    [InlineData(0x2C)]
    public void RejectsARequestWithAnyFieldChanged(int offset)
    {
        var packet = GameRequest();
        packet[offset]++;

        Assert.False(PageRequest.IsFollowUp(packet, FirstPage));
    }

    [Fact]
    public void ChangingTheStartIndexLeavesEveryOtherByteAlone()
    {
        var packet = GameRequest();
        PageRequest.SetStartIndex(packet, 300);

        Assert.Equal(300, PageRequest.StartIndex(packet));
        PageRequest.SetStartIndex(packet, 10);
        Assert.Equal(GameRequest(), packet);
    }

    [Fact]
    public void ReadsAPageHeader()
    {
        var page = new byte[PageHeader.PageBytes];
        BinaryPrimitives.WriteUInt64LittleEndian(page, 0x1122334455667788);
        BinaryPrimitives.WriteUInt16LittleEndian(page.AsSpan(0x08), 300);
        BinaryPrimitives.WriteUInt16LittleEndian(page.AsSpan(0x0A), 290);
        page[0x0C] = 2;
        page[0x0D] = 5;
        page[0x0E] = 1;

        Assert.Equal(new PageHeader(0x1122334455667788, 300, 290, 2, 5, 1), PageHeader.Read(page));
    }

    private static byte[] GameRequest()
    {
        var packet = new byte[PageRequest.Bytes];
        packet[0x00] = 0x84;
        packet[0x01] = 0x01;
        packet[0x08] = 0x20;
        packet[0x20] = 7;
        packet[0x28] = 10;
        packet[0x2A] = 2;
        packet[0x2B] = 5;
        return packet;
    }
}
