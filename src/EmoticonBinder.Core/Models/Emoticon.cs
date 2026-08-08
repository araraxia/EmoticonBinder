namespace EmoticonBinder.Core.Models;

public sealed class Emoticon
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Text { get; set; }
    public List<string> Tags { get; set; } = new();
    public bool IsFavorite { get; set; }
    public int SortOrder { get; set; }
}
