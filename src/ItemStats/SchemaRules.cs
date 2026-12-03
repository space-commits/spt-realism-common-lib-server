using System.Text.Json;
using System.Text.Json.Nodes;
using RealismCommonLib.Schema;

namespace RealismCommonLib.Server.ItemStats;

// Implementations of the named rules in ItemSchemas.Rules. Each one is approved in the stat handling register
// (Realism/docs/Item-Stats-Architecture.md §5); don't add or change rules without that.
public static class SchemaRules
{
    // Derived rules: legacy value (may be null when the entry lacks the key) -> client value.
    private static readonly Dictionary<string, Func<JsonNode?, string, PipelineLog, object?>> Derived = new(StringComparer.Ordinal)
    {
        [ItemSchemas.Rules.StockKind] = StockKindFromModType,
    };

    public static bool TryDerive(FieldSpec spec, JsonNode? legacyValue, string itemId, PipelineLog log, out object? value)
    {
        value = null;
        if (spec.RuleName == null || !Derived.TryGetValue(spec.RuleName, out var rule))
        {
            log.Error($"{itemId}: schema rule \"{spec.RuleName}\" for {spec.LegacyKey} isn't implemented.");
            return false;
        }
        value = rule(legacyValue, itemId, log);
        return true;
    }

    public static bool IsImplementedClassRule(string name) => name == ItemSchemas.Rules.VanillaStockKind;

    private static object? StockKindFromModType(JsonNode? node, string itemId, PipelineLog log)
    {
        string? modType = null;
        if (node != null)
        {
            if (node.GetValueKind() == JsonValueKind.String) modType = node.GetValue<string>();
            else log.Warn($"{itemId}: ModType = {node.ToJsonString()} is not a string; treated as no stock kind.");
        }
        return (int)StockKinds.FromModType(modType);
    }
}
