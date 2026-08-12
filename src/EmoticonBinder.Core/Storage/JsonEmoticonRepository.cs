using System.Text.Json;
using EmoticonBinder.Core.Models;

namespace EmoticonBinder.Core.Storage;

/// <summary>
/// Reads and writes a single JSON file. Every operation reloads from disk
/// first rather than trusting a long-held in-memory copy — the app is
/// commonly edited externally (hand-editing the data file, a second process,
/// etc.) while a long-running instance stays open, and a cached copy would
/// silently clobber those changes the next time anything here saved. The
/// file is small enough that re-reading on every call is not a real cost.
/// </summary>
public sealed class JsonEmoticonRepository : IEmoticonRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly string _filePath;
    private readonly object _lock = new();

    public JsonEmoticonRepository(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _filePath = Path.Combine(dataDirectory, "emoticons.json");
    }

    public IReadOnlyList<Emoticon> GetAll()
    {
        lock (_lock)
        {
            return Load().OrderBy(e => e.SortOrder).ToList();
        }
    }

    public Emoticon? GetById(Guid id)
    {
        lock (_lock)
        {
            return Load().FirstOrDefault(e => e.Id == id);
        }
    }

    public void Add(Emoticon emoticon)
    {
        lock (_lock)
        {
            var emoticons = Load();
            emoticons.Add(emoticon);
            Save(emoticons);
        }
    }

    public void Update(Emoticon emoticon)
    {
        lock (_lock)
        {
            var emoticons = Load();
            var index = emoticons.FindIndex(e => e.Id == emoticon.Id);
            if (index < 0)
            {
                throw new KeyNotFoundException($"No emoticon with id {emoticon.Id}.");
            }

            emoticons[index] = emoticon;
            Save(emoticons);
        }
    }

    public void Delete(Guid id)
    {
        lock (_lock)
        {
            var emoticons = Load();
            emoticons.RemoveAll(e => e.Id == id);
            Save(emoticons);
        }
    }

    private List<Emoticon> Load()
    {
        if (!File.Exists(_filePath))
        {
            return new List<Emoticon>();
        }

        var json = File.ReadAllText(_filePath);
        return JsonSerializer.Deserialize<List<Emoticon>>(json, SerializerOptions) ?? new List<Emoticon>();
    }

    private void Save(List<Emoticon> emoticons)
    {
        var json = JsonSerializer.Serialize(emoticons, SerializerOptions);
        File.WriteAllText(_filePath, json);
    }
}
