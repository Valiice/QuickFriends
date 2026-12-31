using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class SimpleTweaksColorsTests
{
    [Fact]
    public void ReadsNamesWorldsAndColors()
    {
        var colors = SimpleTweaksColors.Read("""{"ForcedColours":[{"ColourKey":0,"Color":{"X":1.0,"Y":0.5,"Z":0.0},"PlayerName":"Ada Lace","WorldName":"Lich"}]}""");

        Assert.Equal([new ImportedColor("Ada Lace", "Lich", 1f, 0.5f, 0f)], colors);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"ForcedColours":[]}""")]
    [InlineData("""{"ForcedColours":[{"PlayerName":"Ada Lace","WorldName":"Lich"}]}""")]
    [InlineData("""{"ForcedColours":[{"Color":{"X":1,"Y":1,"Z":1}}]}""")]
    [InlineData("not json")]
    public void SkipsWhatItCannotUse(string json) => Assert.Empty(SimpleTweaksColors.Read(json));
}
