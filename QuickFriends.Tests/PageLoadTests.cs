using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class PageLoadTests
{
    private const byte RequestId = 5;

    [Fact]
    public void AsksForThePagesAfterTheGamesOwnFollowUp() => Assert.Equal<ushort>([20, 30, 40], Load(remembered: 45).Extra);

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(20)]
    public void AsksForNothingExtraOnShortLists(int remembered) => Assert.Empty(Load(remembered).Extra);

    [Fact]
    public void NeverAsksBeyondTheLargestPossibleList() => Assert.Equal(190, Load(remembered: 5000).Extra[^1]);

    [Fact]
    public void ASinglePageListIsFinishedAtOnce()
    {
        var load = new PageLoad(Page(0, 0), 200);

        Assert.True(load.Finished);
        Assert.Empty(load.Extra);
    }

    [Fact]
    public void EveryArrivalOrderDeliversEachPageOnceAndInOrder()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var load = Load(remembered: 200);
            var pages = Enumerable.Range(1, 19).Select(i => Page(i * 10, i == 19 ? 0 : (i + 1) * 10)).ToArray();
            new Random(seed).Shuffle(pages);

            var delivered = pages.SelectMany(page => Receive(load, page)).ToList();

            Assert.Equal(Enumerable.Range(1, 19).Select(i => i * 10), delivered);
            Assert.True(load.Finished);
        }
    }

    [Fact]
    public void ARepeatedPageIsDropped()
    {
        var load = Load(remembered: 50);
        Receive(load, Page(10, 20));

        Assert.Equal(PageAction.Drop, load.Accept(Page(10, 20), Bytes(Page(10, 20))));
        Assert.Equal(PageAction.Drop, load.Accept(Page(0, 10), Bytes(Page(0, 10))));
    }

    [Fact]
    public void AListShorterThanRememberedEndsAtItsRealLastPage()
    {
        var load = Load(remembered: 200);
        Receive(load, Page(10, 20));
        Receive(load, Page(20, 0));

        Assert.True(load.Finished);
        Assert.Equal(PageAction.Drop, load.Accept(Page(30, 0), Bytes(Page(30, 0))));
    }

    [Fact]
    public void AListLongerThanRememberedLeavesTheRestToTheGame()
    {
        var load = Load(remembered: 30);

        Assert.True(load.WasRequested(20));
        Assert.False(load.WasRequested(30));
        Assert.Equal([10, 20, 30, 40], new[] { Page(10, 20), Page(20, 30), Page(30, 40), Page(40, 0) }.SelectMany(p => Receive(load, p)));
    }

    [Fact]
    public void APageOfAnotherRequestIsNotOurs()
    {
        var stale = Page(10, 20) with { RequestId = 4 };

        Assert.Equal(PageAction.NotOurs, Load(remembered: 50).Accept(stale, Bytes(stale)));
    }

    [Fact]
    public void AfterFallingBackTheGameAsksForWhatIsStillMissing()
    {
        var load = Load(remembered: 50);
        Receive(load, Page(30, 40));

        load.FallBack();

        Assert.False(load.WasRequested(20));
        Assert.True(load.WasRequested(30));
        Assert.Equal([10, 20, 30], new[] { Page(10, 20), Page(20, 30) }.SelectMany(p => Receive(load, p)));
    }

    private static PageLoad Load(int remembered) => new(Page(0, 10), remembered);

    private static PageHeader Page(int start, int next) => new(7, (ushort)next, (ushort)start, 2, RequestId, 0);

    private static byte[] Bytes(PageHeader page)
    {
        var bytes = new byte[PageHeader.PageBytes];
        BitConverter.TryWriteBytes(bytes.AsSpan(0x08), page.NextIndex);
        BitConverter.TryWriteBytes(bytes.AsSpan(0x0A), page.StartIndex);
        bytes[0x0C] = page.Kind;
        bytes[0x0D] = page.RequestId;
        return bytes;
    }

    private static List<int> Receive(PageLoad load, PageHeader page)
    {
        var delivered = new List<int>();
        if (load.Accept(page, Bytes(page)) != PageAction.Deliver)
            return delivered;

        load.Delivered(page);
        delivered.Add(page.StartIndex);
        while (load.TryTakeHeld(out var held))
        {
            var next = PageHeader.Read(held);
            load.Delivered(next);
            delivered.Add(next.StartIndex);
        }

        return delivered;
    }
}
