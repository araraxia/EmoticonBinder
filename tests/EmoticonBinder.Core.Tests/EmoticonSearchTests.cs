using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Search;

namespace EmoticonBinder.Core.Tests;

public class EmoticonSearchTests
{
    private static Emoticon Make(string text, params string[] tags) =>
        new() { Text = text, Tags = tags.ToList() };

    [Fact]
    public void FilterByTags_RequiresAllGivenTags()
    {
        var shrug = Make(@"¯\_(ツ)_/¯", "shrug", "unicode");
        var lenny = Make("( ͡° ͜ʖ ͡°)", "lenny", "unicode");
        var source = new[] { shrug, lenny };

        var result = EmoticonSearch.FilterByTags(source, new[] { "shrug" }).ToList();

        Assert.Single(result);
        Assert.Same(shrug, result[0]);
    }

    [Fact]
    public void FilterByTags_EmptyTagListReturnsAll()
    {
        var source = new[] { Make("a", "x"), Make("b", "y") };

        var result = EmoticonSearch.FilterByTags(source, Array.Empty<string>());

        Assert.Equal(2, result.Count());
    }

    [Fact]
    public void SearchByText_MatchesTextOrTags()
    {
        var shrug = Make(@"¯\_(ツ)_/¯", "shrug", "unicode");
        var source = new[] { shrug };

        Assert.Single(EmoticonSearch.SearchByText(source, "shrug"));
        Assert.Single(EmoticonSearch.SearchByText(source, "ツ"));
        Assert.Empty(EmoticonSearch.SearchByText(source, "nope"));
    }

    [Fact]
    public void DistinctTags_IsCaseInsensitiveAndSorted()
    {
        var source = new[] { Make("a", "Shrug"), Make("b", "shrug", "Unicode") };

        var tags = EmoticonSearch.DistinctTags(source);

        Assert.Equal(new[] { "Shrug", "Unicode" }, tags);
    }
}
