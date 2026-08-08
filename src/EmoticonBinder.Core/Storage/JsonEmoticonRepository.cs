using System.Text.Json;
using EmoticonBinder.Core.Models;

namespace EmoticonBinder.Core.Storage;

/// <summary>
/// Keeps the full emoticon set in memory and persists it as a single JSON
/// file. Fine as long as the collection is small enough to fit in memory
/// (the expected case for a personal emoticon set); a larger/shared data
/// set would need a different backing store behind IEmoticonRepository.
/// </summary>
public sealed class JsonEmoticonRepository : IEmoticonRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly string _filePath;
    private readonly object _lock = new();
    private readonly List<Emoticon> _emoticons;

    public JsonEmoticonRepository(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _filePath = Path.Combine(dataDirectory, "emoticons.json");
        _emoticons = Load(_filePath);
    }

    public IReadOnlyList<Emoticon> GetAll()
    {
        lock (_lock)
        {
            return _emoticons.OrderBy(e => e.SortOrder).ToList();
        }
    }

    public Emoticon? GetById(Guid id)
    {
        lock (_lock)
        {
            return _emoticons.FirstOrDefault(e => e.Id == id);
        }
    }

    public void Add(Emoticon emoticon)
    {
        lock (_lock)
        {
            _emoticons.Add(emoticon);
            Save();
        }
    }

    public void Update(Emoticon emoticon)
    {
        lock (_lock)
        {
            var index = _emoticons.FindIndex(e => e.Id == emoticon.Id);
            if (index < 0)
            {
                throw new KeyNotFoundException($"No emoticon with id {emoticon.Id}.");
            }

            _emoticons[index] = emoticon;
            Save();
        }
    }

    public void Delete(Guid id)
    {
        lock (_lock)
        {
            _emoticons.RemoveAll(e => e.Id == id);
            Save();
        }
    }

    private static List<Emoticon> Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new List<Emoticon>();
        }

        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<List<Emoticon>>(json, SerializerOptions) ?? new List<Emoticon>();
    }

    private void Save()
    {
        var json = JsonSerializer.Serialize(_emoticons, SerializerOptions);
        File.WriteAllText(_filePath, json);
    }
}
