using System.Text.Json.Nodes;

namespace RealismCommonLib.Server.ItemStats;

public static class EntrySelector
{
    // Entries must be in load order (project templates, then user templates). For each item only the last full entry
    // counts; an entry marked $override instead copies its own fields onto what came before it.
    public static Dictionary<string, ResolvedItem> Select(IEnumerable<TemplateEntry> entries, PipelineLog log)
    {
        var items = new Dictionary<string, ResolvedItem>(StringComparer.Ordinal);

        foreach (TemplateEntry e in entries)
        {
            if (!items.TryGetValue(e.Id, out ResolvedItem? current))
            {
                if (e.IsOverride) log.Warn($"{e}: $override but no earlier entry for this item; treated as a full entry.");
                current = new ResolvedItem(e.Id, e.Schema, (JsonObject)e.Data.DeepClone());
                current.HasProjectEntry = e.Source == TemplateSource.Project;
                current.History.Add($"{(e.IsOverride ? "override (as full)" : "full")}: {e.Source}/{e.File}");
                items.Add(e.Id, current);
                continue;
            }

            if (e.Source == TemplateSource.Project && current.HasProjectEntry)
            {
                log.Error($"{e}: duplicate entry in the project templates (one entry per item); the later one wins.");
            }

            if (e.IsOverride)
            {
                if (e.Schema != current.Schema) log.Warn($"{e}: $type {e.Schema} differs from the earlier entry's {current.Schema}; keeping {current.Schema}.");

                var overlaid = (JsonObject)current.Data.DeepClone();
                foreach ((string key, JsonNode? value) in e.Data) overlaid[key] = value?.DeepClone();
                current.Data = overlaid;
                current.History.Add($"override: {e.Source}/{e.File} [{string.Join(", ", e.Data.Select(kv => kv.Key))}]");
                log.Debug($"{e}: override applied, fields {string.Join(", ", e.Data.Select(kv => kv.Key))}.");
            }
            else
            {
                log.Debug($"{e.Id}: entry from {current.History[^1]} replaced by {e.Source}/{e.File}.");
                current.Data = (JsonObject)e.Data.DeepClone();
                current.Schema = e.Schema;
                current.History.Add($"full (replaces earlier): {e.Source}/{e.File}");
            }

            if (e.Source == TemplateSource.Project) current.HasProjectEntry = true;
        }

        return items;
    }
}
