using System.Text.Json;
using System.Text.Json.Nodes;
using RealismCommonLib.Schema;

namespace RealismCommonLib.Server.ItemStats;

public static class TemplateReader
{
    // Hand-edited user files often have comments or trailing commas; legacy (Node JSON.parse) rejected both, so this
    // is only more forgiving.
    private static readonly JsonDocumentOptions ParseOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    // Depth-first, each directory's entries sorted by name with files and folders interleaved, as legacy readdir did on
    // NTFS. Only .json files count.
    public static IEnumerable<string> EnumerateFiles(string root)
    {
        if (!Directory.Exists(root)) yield break;

        foreach (string entry in Directory.EnumerateFileSystemEntries(root).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
        {
            if (Directory.Exists(entry))
            {
                foreach (string nested in EnumerateFiles(entry)) yield return nested;
            }
            else if (entry.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                yield return entry;
            }
        }
    }

    public static List<TemplateEntry> ReadFile(string path, string displayName, TemplateSource source, PipelineLog log)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex)
        {
            log.Error($"{displayName}: could not read file: {ex.Message}");
            return [];
        }
        return ReadText(text, displayName, source, log);
    }

    public static List<TemplateEntry> ReadText(string json, string displayName, TemplateSource source, PipelineLog log)
    {
        var entries = new List<TemplateEntry>();

        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json, documentOptions: ParseOptions);
        }
        catch (JsonException ex)
        {
            log.Error($"{displayName}: invalid JSON, file skipped: {ex.Message}");
            return entries;
        }

        if (root is not JsonObject rootObject)
        {
            log.Error($"{displayName}: top level must be an object keyed by item id, file skipped.");
            return entries;
        }

        foreach ((string key, JsonNode? node) in rootObject)
        {
            string where = $"{displayName} [{key}]";
            if (node is not JsonObject entry)
            {
                log.Warn($"{where}: not an object, skipped.");
                continue;
            }

            string? typeValue = GetString(entry, ItemSchemas.TypeKey);
            if (!ItemSchemas.TryGetByType(typeValue, out TypeSchema? schema))
            {
                log.Warn($"{where}: {(typeValue == null ? "no $type" : $"unknown $type \"{typeValue}\"")}, skipped.");
                continue;
            }

            string id = GetString(entry, ItemSchemas.ItemIdKey) ?? key;
            if (id != key) log.Warn($"{where}: ItemID {id} differs from the key; using ItemID.");

            bool isOverride = false;
            if (entry.TryGetPropertyValue(ItemSchemas.OverrideKey, out JsonNode? overrideNode))
            {
                if (overrideNode is JsonValue ov && ov.TryGetValue(out bool b)) isOverride = b;
                else log.Warn($"{where}: {ItemSchemas.OverrideKey} must be true or false; treated as false.");
            }

            var data = new JsonObject();
            foreach ((string field, JsonNode? value) in entry)
            {
                if (field is ItemSchemas.TypeKey or ItemSchemas.ItemIdKey or ItemSchemas.OverrideKey) continue;
                if (field != ItemSchemas.TemplateIdKey)
                {
                    if (!schema!.TryGet(field, out FieldSpec? spec))
                    {
                        log.Warn($"{where}: unknown key \"{field}\" for {schema.LegacyType}, ignored.");
                        continue;
                    }
                    // Checked here rather than when applying, so a bad value in an $override can't wipe an earlier good one.
                    // Derived rules check their own input (its type differs from the client field's).
                    if (spec.Kind is SpecKind.Vanilla or SpecKind.Realism or SpecKind.Module && !FieldValues.TryConvert(value, spec.Type, out _))
                    {
                        log.Warn($"{where}: {field} = {value?.ToJsonString() ?? "null"} is not a {spec.Type}, ignored.");
                        continue;
                    }
                }
                data[field] = value?.DeepClone();
            }

            entries.Add(new TemplateEntry(id, displayName, source, schema!, data, isOverride));
        }

        log.Debug($"{displayName}: {entries.Count} entr{(entries.Count == 1 ? "y" : "ies")} read ({source}).");
        return entries;
    }

    private static string? GetString(JsonObject obj, string key) =>
        obj[key] is JsonValue v && v.TryGetValue(out string? s) && !string.IsNullOrWhiteSpace(s) ? s : null;
}
