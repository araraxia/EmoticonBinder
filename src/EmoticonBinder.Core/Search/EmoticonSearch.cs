using EmoticonBinder.Core.Models;

namespace EmoticonBinder.Core.Search;

public static class EmoticonSearch
{
    /// <summary>Keeps only emoticons carrying every tag in <paramref name="tags"/>.</summary>
    public static IEnumerable<Emoticon> FilterByTags(IEnumerable<Emoticon> source, IEnumerable<string> tags)
    {
        var required = tags.Select(t => t.Trim()).Where(t => t.Length > 0).ToList();
        if (required.Count == 0)
        {
            return source;
        }

        return source.Where(e => required.All(tag => e.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)));
    }

    /// <summary>Matches free-text search against an emoticon's text and its tags.</summary>
    public static IEnumerable<Emoticon> SearchByText(IEnumerable<Emoticon> source, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return source;
        }

        return source.Where(e =>
            e.Text.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            e.Tags.Any(tag => tag.Contains(query, StringComparison.OrdinalIgnoreCase)));
    }

    public static IReadOnlyList<string> DistinctTags(IEnumerable<Emoticon> source) =>
        source.SelectMany(e => e.Tags)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// Orders results for picker display. With no active filter, favorites are
    /// pinned to the top (each group still respecting SortOrder); once a
    /// search/tag filter narrows the results, favorite status stops affecting
    /// order and results are shown purely by SortOrder.
    /// </summary>
    public static IEnumerable<Emoticon> OrderForPicker(IEnumerable<Emoticon> source, bool anyFilterActive)
    {
        return anyFilterActive
            ? source.OrderBy(e => e.SortOrder)
            : source.OrderByDescending(e => e.IsFavorite).ThenBy(e => e.SortOrder);
    }
}
