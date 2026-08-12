using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Storage;

namespace EmoticonBinder.Core.Tests;

public class JsonEmoticonRepositoryTests : IDisposable
{
    private readonly string _dataDirectory;

    public JsonEmoticonRepositoryTests()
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
    public void AddThenReload_PersistsAcrossInstances()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        var shrug = new Emoticon { Text = @"¯\_(ツ)_/¯", Tags = { "shrug" } };
        repo.Add(shrug);

        var reloaded = new JsonEmoticonRepository(_dataDirectory);

        var found = reloaded.GetById(shrug.Id);
        Assert.NotNull(found);
        Assert.Equal(shrug.Text, found!.Text);
    }

    [Fact]
    public void Update_ReplacesExistingEntry()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        var emoticon = new Emoticon { Text = "old" };
        repo.Add(emoticon);

        emoticon.Text = "new";
        repo.Update(emoticon);

        Assert.Equal("new", repo.GetById(emoticon.Id)!.Text);
    }

    [Fact]
    public void Delete_RemovesEntry()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        var emoticon = new Emoticon { Text = "temp" };
        repo.Add(emoticon);

        repo.Delete(emoticon.Id);

        Assert.Null(repo.GetById(emoticon.Id));
    }

    [Fact]
    public void GetAll_OrdersBySortOrder()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        repo.Add(new Emoticon { Text = "second", SortOrder = 1 });
        repo.Add(new Emoticon { Text = "first", SortOrder = 0 });

        var all = repo.GetAll();

        Assert.Equal("first", all[0].Text);
        Assert.Equal("second", all[1].Text);
    }

    // A long-lived repository instance (e.g. an app left running for a while)
    // must not clobber entries written by something else — a second process,
    // or the data file being hand-edited — in between its own operations.

    [Fact]
    public void Add_DoesNotClobberEntriesWrittenExternallyInTheMeantime()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        repo.Add(new Emoticon { Text = "first" });

        new JsonEmoticonRepository(_dataDirectory).Add(new Emoticon { Text = "external" });

        repo.Add(new Emoticon { Text = "second" });

        var all = repo.GetAll();
        Assert.Equal(3, all.Count);
        Assert.Contains(all, e => e.Text == "external");
    }

    [Fact]
    public void Delete_DoesNotClobberEntriesWrittenExternallyInTheMeantime()
    {
        var repo = new JsonEmoticonRepository(_dataDirectory);
        var toDelete = new Emoticon { Text = "delete-me" };
        repo.Add(toDelete);

        new JsonEmoticonRepository(_dataDirectory).Add(new Emoticon { Text = "external" });

        repo.Delete(toDelete.Id);

        var all = repo.GetAll();
        Assert.Single(all);
        Assert.Equal("external", all[0].Text);
    }
}
