using System.Text.Json.Nodes;
using RealismCommonLib.Schema;

namespace RealismCommonLib.Server.ItemStats;

public static class ModuleFields
{
    // The Module fields of a resolved entry, converted (List<string>, Dictionary<string, List<string>>, ...). Values
    // were type-checked when read, so a failed conversion here is a bug.
    public static Dictionary<string, object> Read(ResolvedItem res, PipelineLog log)
    {
        var fields = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (FieldSpec spec in res.Schema.Fields)
        {
            if (spec.Kind != SpecKind.Module || !res.Data.TryGetPropertyValue(spec.LegacyKey, out JsonNode? node) || node == null) continue;

            if (FieldValues.TryConvert(node, spec.Type, out object? value) && value != null) fields[spec.LegacyKey] = value;
            else log.Error($"{res.Id}: {spec.LegacyKey} = {node.ToJsonString()} is not a {spec.Type} after reading; ignored.");
        }
        return fields;
    }
}
