using EmoticonBinder.Core.Models;
using EmoticonBinder.Core.Storage;

namespace EmoticonBinder.Core.Import;

public readonly record struct ImportResult(int Added, int Skipped);

public static class EmoticonImporter
{
    // Matched by Text only — candidate IDs aren't trusted (a re-imported export or
    // the update-time seed file would otherwise collide with what's already here),
    // so every genuinely new entry gets a fresh Id and a SortOrder appended after
    // the current list. Tags and favorite status come through from the candidate.
    public static ImportResult Merge(IEmoticonRepository repository, IEnumerable<Emoticon> candidates)
    {
        var existing = repository.GetAll();
        var existingTexts = new HashSet<string>(existing.Select(e => e.Text), StringComparer.Ordinal);
        var nextSortOrder = existing.Count == 0 ? 0 : existing.Max(e => e.SortOrder) + 1;

        var added = 0;
        var skipped = 0;
        foreach (var candidate in candidates)
        {
            if (!existingTexts.Add(candidate.Text))
            {
                skipped++;
                continue;
            }

            repository.Add(new Emoticon
            {
                Text = candidate.Text,
                Tags = candidate.Tags.ToList(),
                IsFavorite = candidate.IsFavorite,
                SortOrder = nextSortOrder++,
            });
            added++;
        }

        return new ImportResult(added, skipped);
    }

    /// <summary>Texts present in <paramref name="candidates"/> but not already in the repository, in order.</summary>
    public static List<Emoticon> FindNew(IEmoticonRepository repository, IEnumerable<Emoticon> candidates)
    {
        var existingTexts = new HashSet<string>(repository.GetAll().Select(e => e.Text), StringComparer.Ordinal);
        return candidates.Where(c => !existingTexts.Contains(c.Text)).ToList();
    }
}
