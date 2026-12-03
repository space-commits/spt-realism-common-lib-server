using System.Text.Json.Nodes;
using RealismCommonLib.Schema;

namespace RealismCommonLib.Server.ItemStats;

public static class ReskinResolver
{
    // Runs after selection, so the result doesn't depend on file order. A reskin (TemplateID set) starts from its
    // base's resolved fields and its own fields win. Chains work. Returns the items plus an order in which every base
    // comes before its reskins, since applying a reskin reads the base item's final values.
    public static (Dictionary<string, ResolvedItem> Items, List<string> ApplyOrder) Resolve(Dictionary<string, ResolvedItem> selected, PipelineLog log)
    {
        var resolved = new Dictionary<string, ResolvedItem>(StringComparer.Ordinal);
        var order = new List<string>();
        var visiting = new HashSet<string>(StringComparer.Ordinal);

        foreach (string id in selected.Keys) Visit(id);
        return (resolved, order);

        ResolvedItem Visit(string id)
        {
            if (resolved.TryGetValue(id, out ResolvedItem? done)) return done;

            ResolvedItem item = selected[id];
            string? baseId = item.TemplateId;
            if (baseId == null) return Finish(item);

            if (baseId == id || visiting.Contains(baseId))
            {
                log.Warn($"{id}: reskin cycle through {baseId}; resolved without inheriting.");
                return Finish(WithoutTemplateId(item));
            }
            if (!selected.ContainsKey(baseId))
            {
                log.Warn($"{id}: reskin base {baseId} has no template; resolved without inheriting.");
                return Finish(WithoutTemplateId(item));
            }

            visiting.Add(id);
            ResolvedItem baseItem = Visit(baseId);
            visiting.Remove(id);

            // The cycle check above may have finished this item while the base chain was being walked.
            if (resolved.TryGetValue(id, out done)) return done;

            if (baseItem.Schema != item.Schema) log.Warn($"{id}: $type {item.Schema} differs from its base {baseId} ({baseItem.Schema}); using {item.Schema}.");

            var merged = (JsonObject)baseItem.Data.DeepClone();
            merged.Remove(ItemSchemas.TemplateIdKey);
            foreach ((string key, JsonNode? value) in item.Data)
            {
                if (key != ItemSchemas.TemplateIdKey) merged[key] = value?.DeepClone();
            }

            var result = new ResolvedItem(id, item.Schema, merged) { BaseId = baseId, HasProjectEntry = item.HasProjectEntry };
            result.History.AddRange(item.History);
            result.History.Add($"reskin of {baseId}");
            log.Debug($"{id}: reskin of {baseId}, own fields [{string.Join(", ", item.Data.Select(kv => kv.Key).Where(k => k != ItemSchemas.TemplateIdKey))}].");
            return Finish(result);
        }

        ResolvedItem Finish(ResolvedItem item)
        {
            resolved[item.Id] = item;
            order.Add(item.Id);
            return item;
        }
    }

    private static ResolvedItem WithoutTemplateId(ResolvedItem item)
    {
        var data = (JsonObject)item.Data.DeepClone();
        data.Remove(ItemSchemas.TemplateIdKey);
        var copy = new ResolvedItem(item.Id, item.Schema, data) { HasProjectEntry = item.HasProjectEntry };
        copy.History.AddRange(item.History);
        return copy;
    }
}
