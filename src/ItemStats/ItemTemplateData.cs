using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;

namespace RealismCommonLib.Server.ItemStats;

// Module fields (SpecKind.Module) of every templated item in the database, after selection, overrides and reskins.
// Filled by ItemStatsLoader at PostLoad + 100; module server code reads it at PostLoad + 200 or later
// (docs/Module-Load-Order.md) and declares ModDependencies on the common-lib server.
[Injectable(InjectionType.Singleton)]
public sealed class ItemTemplateData
{
    private readonly Dictionary<string, Dictionary<string, object>> _items = new(StringComparer.Ordinal);

    // False until the pipeline has run, e.g. when read too early.
    public bool IsLoaded { get; private set; }

    public bool TryGetStringList(MongoId itemId, string key, out IReadOnlyList<string> value)
    {
        value = [];
        if (!TryGet(itemId, key, out object? raw) || raw is not List<string> list) return false;
        value = list;
        return true;
    }

    public bool TryGetStringListMap(MongoId itemId, string key, out IReadOnlyDictionary<string, List<string>> value)
    {
        value = new Dictionary<string, List<string>>();
        if (!TryGet(itemId, key, out object? raw) || raw is not Dictionary<string, List<string>> map) return false;
        value = map;
        return true;
    }

    // Every item that has the field.
    public IEnumerable<MongoId> ItemsWith(string key) =>
        _items.Where(kv => kv.Value.ContainsKey(key)).Select(kv => new MongoId(kv.Key));

    private bool TryGet(MongoId itemId, string key, out object? value)
    {
        value = null;
        return _items.TryGetValue(itemId.ToString(), out var fields) && fields.TryGetValue(key, out value);
    }

    internal void Load(IEnumerable<(string Id, Dictionary<string, object> Fields)> items)
    {
        _items.Clear();
        foreach ((string id, Dictionary<string, object> fields) in items)
            if (fields.Count > 0) _items[id] = fields;
        IsLoaded = true;
    }
}
