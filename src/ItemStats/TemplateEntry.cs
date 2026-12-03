using System.Text.Json.Nodes;
using RealismCommonLib.Schema;

namespace RealismCommonLib.Server.ItemStats;

public enum TemplateSource
{
    Project,
    User,
}

// One item entry as read from a template file. Data holds the stat keys plus TemplateID; the entry-level keys
// ($type, ItemID, $override) are taken out into the properties.
public sealed class TemplateEntry(string id, string file, TemplateSource source, TypeSchema schema, JsonObject data, bool isOverride)
{
    public string Id { get; } = id;
    public string File { get; } = file;
    public TemplateSource Source { get; } = source;
    public TypeSchema Schema { get; } = schema;
    public JsonObject Data { get; } = data;
    public bool IsOverride { get; } = isOverride;

    public override string ToString() => $"{Id} ({Source}: {File})";
}

// An item's final entry after selection and reskin resolution. History records which entries shaped it.
public sealed class ResolvedItem(string id, TypeSchema schema, JsonObject data)
{
    public string Id { get; } = id;
    public TypeSchema Schema { get; set; } = schema;
    public JsonObject Data { get; set; } = data;
    public string? BaseId { get; set; }
    public bool HasProjectEntry { get; set; }
    public List<string> History { get; } = [];

    public string? TemplateId => Data[ItemSchemas.TemplateIdKey] is JsonValue v && v.TryGetValue(out string? s) && !string.IsNullOrWhiteSpace(s) ? s : null;
}
