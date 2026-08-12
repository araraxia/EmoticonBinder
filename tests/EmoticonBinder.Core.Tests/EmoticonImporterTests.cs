using EmoticonBinder.Core.Import;
using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Storage;

namespace EmoticonBinder.Core.Tests;

public class EmoticonImporterTests : IDisposable
{
    private readonly string _dataDirectory;

    public EmoticonImporterTests()
    {
        _dataDirectory = Path.Combine(Path.GetTempPath(), "EmoticonBinderTests_" + Guid.NewGuid());
    }

    public void Dispose()
    {
        if (Directory.Exists(_dataDirectory))
        {
            Directory.Delete(_dataDirectory, recursive: true);
        }
    }

    [Fact]
    public void Merge_SkipsCandidatesMatchingExistingText()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        repo.Add(new Emoticon { Text = "already here", SortOrder = 0 });

        var result = EmoticonImporter.Merge(repo, new[]
        {
            new Emoticon { Text = "already here", Tags = { "ignored" } },
            new Emoticon { Text = "new one" },
        });

        Assert.Equal(1, result.Added);
        Assert.Equal(1, result.Skipped);
        Assert.Single(repo.GetAll(), e => e.Text == "new one");
    }

    [Fact]
    public void Merge_PreservesTagsAndFavoriteFromCandidate()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);

        EmoticonImporter.Merge(repo, new[]
        {
            new Emoticon { Text = "tagged", Tags = { "a", "b" }, IsFavorite = true },
        });

        var added = repo.GetAll().Single(e => e.Text == "tagged");
        Assert.Equal(new[] { "a", "b" }, added.Tags);
        Assert.True(added.IsFavorite);
    }

    [Fact]
    public void Merge_AssignsSortOrderContinuingFromCurrentMax()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        repo.Add(new Emoticon { Text = "first", SortOrder = 5 });

        EmoticonImporter.Merge(repo, new[] { new Emoticon { Text = "second" } });

        var added = repo.GetAll().Single(e => e.Text == "second");
        Assert.Equal(6, added.SortOrder);
    }

    [Fact]
    public void FindNew_ReturnsOnlyCandidatesNotAlreadyInRepository()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        repo.Add(new Emoticon { Text = "existing" });

        var newOnes = EmoticonImporter.FindNew(repo, new[]
        {
            new Emoticon { Text = "existing" },
            new Emoticon { Text = "fresh" },
        });

        Assert.Single(newOnes);
        Assert.Equal("fresh", newOnes[0].Text);
    }

    [Fact]
    public void FindNew_DoesNotModifyRepository()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        repo.Add(new Emoticon { Text = "existing" });

        EmoticonImporter.FindNew(repo, new[] { new Emoticon { Text = "fresh" } });

        Assert.Single(repo.GetAll());
    }
}
