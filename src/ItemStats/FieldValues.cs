using System.Text.Json;
using System.Text.Json.Nodes;
using RealismCommonLib.Schema;

namespace RealismCommonLib.Server.ItemStats;

public static class FieldValues
{
    public static bool TryConvert(JsonNode? node, FieldValueType type, out object? value)
    {
        value = null;
        if (node == null) return false;

        switch (type)
        {
            case FieldValueType.Bool:
                if (node.GetValueKind() is JsonValueKind.True or JsonValueKind.False)
                {
                    value = node.GetValue<bool>();
                    return true;
                }
                return false;
            case FieldValueType.Int:
                if (node.GetValueKind() == JsonValueKind.Number && node is JsonValue v && v.TryGetValue(out int i))
                {
                    value = i;
                    return true;
                }
                return false;
            case FieldValueType.StringList:
                if (TryStringList(node, out List<string>? list))
                {
                    value = list;
                    return true;
                }
                return false;
            case FieldValueType.StringListMap:
                if (node is not JsonObject obj) return false;
                var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                foreach ((string key, JsonNode? entry) in obj)
                {
                    if (!TryStringList(entry, out List<string>? entries)) return false;
                    map[key] = entries;
                }
                value = map;
                return true;
            default:
                return false;
        }
    }

    private static bool TryStringList(JsonNode? node, out List<string> list)
    {
        list = [];
        if (node is not JsonArray array) return false;
        foreach (JsonNode? element in array)
        {
            if (element is not JsonValue v || !v.TryGetValue(out string? s)) return false;
            list.Add(s);
        }
        return true;
    }
}
