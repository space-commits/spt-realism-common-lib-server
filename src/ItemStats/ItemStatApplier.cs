using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using RealismCommonLib.Schema;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace RealismCommonLib.Server.ItemStats;

// One item a template was applied to.
public sealed class AppliedItem
{
    public required string Id { get; init; }
    // Module fields: kept for their owner module (ItemTemplateData), not written into the item.
    public Dictionary<string, object> ModuleData { get; set; } = new(StringComparer.Ordinal);
}

public sealed class ItemStatApplier
{
    // Vanilla _props JSON name -> TemplateItemProperties property, built once.
    private readonly Dictionary<string, PropertyInfo> _vanilla = typeof(TemplateItemProperties)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.CanWrite)
        .GroupBy(p => p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? p.Name, StringComparer.Ordinal)
        .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

    private static readonly string StockKindWireName =
        ItemSchemas.ClassRules.First(r => r.Name == ItemSchemas.Rules.VanillaStockKind).WireName;

    public int MissingItems { get; private set; }

    public List<AppliedItem> Apply(Dictionary<string, ResolvedItem> resolved, List<string> order, Dictionary<MongoId, TemplateItem> db, PipelineLog log)
    {
        var applied = new List<AppliedItem>();

        foreach (string id in order)
        {
            ResolvedItem res = resolved[id];
            if (!MongoId.IsValidMongoId(id))
            {
                log.Warn($"{id}: not a valid item id, skipped.");
                continue;
            }
            if (!db.TryGetValue(new MongoId(id), out TemplateItem? item) || item.Properties == null)
            {
                MissingItems++;
                log.Debug($"{id}: not in the item database, skipped ({res.History[0]}).");
                continue;
            }

            var record = new AppliedItem { Id = id, ModuleData = ModuleFields.Read(res, log) };

            foreach (FieldSpec spec in res.Schema.Fields)
            {
                if (spec.Kind is SpecKind.Known or SpecKind.Module) continue;

                if (spec.Kind == SpecKind.Derived)
                {
                    res.Data.TryGetPropertyValue(spec.LegacyKey, out JsonNode? input);
                    // Only non-default results go on the wire; the client field already starts at the default.
                    if (SchemaRules.TryDerive(spec, input, id, log, out object? derived) && !Equals(derived, spec.Default))
                    {
                        Write(item.Properties, spec, derived, log, id);
                    }
                    continue;
                }

                if (res.Data.TryGetPropertyValue(spec.LegacyKey, out JsonNode? node) && node != null)
                {
                    if (!FieldValues.TryConvert(node, spec.Type, out object? value))
                    {
                        log.Warn($"{id}: {spec.LegacyKey} = {node.ToJsonString()} is not a {spec.Type}; ignored.");
                        continue;
                    }
                    Write(item.Properties, spec, value, log, id);
                }
                else if (spec.Kind == SpecKind.Vanilla && res.BaseId != null)
                {
                    CopyFromBase(item, res.BaseId, spec, db, log);
                }
            }

            applied.Add(record);
        }

        return applied;
    }

    // Class rules run over every item in the database, after templates are applied. hasTemplate holds every item id
    // that has a resolved template entry. Returns how many items they set.
    public int ApplyClassRules(Dictionary<MongoId, TemplateItem> db, HashSet<string> hasTemplate, PipelineLog log)
    {
        int total = 0;
        foreach (ClassRuleSpec rule in ItemSchemas.ClassRules)
        {
            if (!SchemaRules.IsImplementedClassRule(rule.Name))
            {
                log.Error($"class rule \"{rule.Name}\" isn't implemented.");
                continue;
            }

            int count = 0;
            if (rule.Name == ItemSchemas.Rules.VanillaStockKind)
            {
                var stockClass = new MongoId(StockKinds.VanillaStockClassId);
                foreach ((MongoId id, TemplateItem item) in db)
                {
                    if (item.Properties == null || !item.Parent.Equals(stockClass) || hasTemplate.Contains(id.ToString())) continue;

                    (item.Properties.ExtensionData ??= new())[rule.WireName] = (int)StockKind.VanillaStock;
                    count++;
                    log.Debug($"{id} ({item.Name}): no template, vanilla Stock class -> {rule.WireName} = VanillaStock.");
                }
            }
            else if (rule.Name == ItemSchemas.Rules.IntegralStock)
            {
                count = ApplyIntegralStock(rule, db, log);
            }
            log.Debug($"{rule}: {count} item(s).");
            total += count;
        }
        return total;
    }

    private static int ApplyIntegralStock(ClassRuleSpec rule, Dictionary<MongoId, TemplateItem> db, PipelineLog log)
    {
        int count = 0;
        foreach ((MongoId id, TemplateItem item) in db)
        {
            TemplateItemProperties? props = item.Properties;
            if (props == null || string.IsNullOrEmpty(props.WeapClass)) continue;
            // A template value always wins.
            if (props.ExtensionData?.ContainsKey(rule.WireName) == true) continue;

            // Only true goes on the wire; the client field already starts at false.
            if (!IntegralStockRule.HasIntegralStock(id, item.Parent.ToString(), props.WeapClass, props.Width ?? 0, i => SlotItems(db, i), i => GivesShoulderContact(db, i))) continue;

            (props.ExtensionData ??= new())[rule.WireName] = true;
            count++;
            log.Debug($"{id} ({item.Name}): no template value, no stock can be attached -> {rule.WireName} = true.");
        }
        return count;
    }

    private static IEnumerable<MongoId> SlotItems(Dictionary<MongoId, TemplateItem> db, MongoId id)
    {
        if (!db.TryGetValue(id, out TemplateItem? item) || item.Properties?.Slots == null) return [];
        return item.Properties.Slots
            .SelectMany(s => s.Properties?.Filters ?? [])
            .SelectMany(f => f.Filter ?? []);
    }

    // Same test as the client: a shoulder stock kind whose HasShoulderContact is true.
    private static bool GivesShoulderContact(Dictionary<MongoId, TemplateItem> db, MongoId id) =>
        db.TryGetValue(id, out TemplateItem? item) &&
        item.Properties is { HasShoulderContact: true, ExtensionData: not null } props &&
        props.ExtensionData.TryGetValue(StockKindWireName, out object? kind) &&
        kind is int value && ((StockKind)value).IsShoulderStock();

    private bool Write(TemplateItemProperties props, FieldSpec spec, object? value, PipelineLog log, string id)
    {
        if (spec.Kind is SpecKind.Realism or SpecKind.Derived)
        {
            // SPT's Cecil-added [JsonExtensionData] dictionary: serialised into _props next to the vanilla keys.
            (props.ExtensionData ??= new())[spec.WireName!] = value!;
            return true;
        }

        if (!_vanilla.TryGetValue(spec.VanillaName!, out PropertyInfo? prop))
        {
            log.Error($"{id}: schema maps {spec.LegacyKey} to vanilla {spec.VanillaName}, which TemplateItemProperties doesn't have.");
            return false;
        }
        prop.SetValue(props, value);
        return true;
    }

    // Legacy's gear pusher fell back to the base item's values for a reskin; here that covers every vanilla-mapped
    // field the resolved entry leaves out. Bases are applied first, so this reads their final value.
    private void CopyFromBase(TemplateItem item, string baseId, FieldSpec spec, Dictionary<MongoId, TemplateItem> db, PipelineLog log)
    {
        if (!_vanilla.TryGetValue(spec.VanillaName!, out PropertyInfo? prop)) return;
        if (!MongoId.IsValidMongoId(baseId) || !db.TryGetValue(new MongoId(baseId), out TemplateItem? baseItem) || baseItem.Properties == null)
        {
            log.Debug($"{item.Id}: reskin base {baseId} not in the item database; no vanilla fallback for {spec.VanillaName}.");
            return;
        }

        prop.SetValue(item.Properties, prop.GetValue(baseItem.Properties));
    }
}
