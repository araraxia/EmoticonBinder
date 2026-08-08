using EmoticonBinder.Core.Models;

namespace EmoticonBinder.App;

/// <summary>DataGrid-friendly view of an Emoticon (Tags as a single editable string).</summary>
public sealed class EmoticonRow
{
    public required Guid Id { get; init; }
    public required string Text { get; set; }
    public string TagsText { get; set; } = string.Empty;
    public bool IsFavorite { get; set; }
    public int SortOrder { get; set; }

    public static EmoticonRow FromEmoticon(Emoticon emoticon) => new()
    {
        Id = emoticon.Id,
        Text = emoticon.Text,
        TagsText = string.Join(", ", emoticon.Tags),
        IsFavorite = emoticon.IsFavorite,
        SortOrder = emoticon.SortOrder,
    };

    public Emoticon ToEmoticon() => new()
    {
        Id = Id,
        Text = Text,
        Tags = TagsText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        IsFavorite = IsFavorite,
        SortOrder = SortOrder,
    };
}
