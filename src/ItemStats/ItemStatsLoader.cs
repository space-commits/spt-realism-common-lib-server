using System.Diagnostics;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace RealismCommonLib.Server.ItemStats;

// Loads the Realism item templates and applies them to the item database. Slot from docs/Module-Load-Order.md:
// after PostLoad so other mods' items exist, before module server code (PostLoad + 200 and up).
[Injectable(TypePriority = OnLoadOrder.PostLoad + 100)]
public class ItemStatsLoader(ISptLogger<ItemStatsLoader> logger, TemplateTable templates, ItemTemplateData templateData) : IOnLoad
{
    private const string Prefix = "Realism Common Lib:";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var timer = Stopwatch.StartNew();
        string modDir = Path.GetDirectoryName(typeof(ItemStatsLoader).Assembly.Location)!;
        var log = new PipelineLog();

        var entries = new List<TemplateEntry>();
        int files = 0;
        foreach ((string folder, TemplateSource source) in new[] { ("templates", TemplateSource.Project), ("user_templates", TemplateSource.User) })
        {
            string root = Path.Combine(modDir, folder);
            if (!Directory.Exists(root))
            {
                log.Warn($"{folder}/ not found at {root}.");
                continue;
            }
            foreach (string file in TemplateReader.EnumerateFiles(root))
            {
                files++;
                string display = Path.GetRelativePath(modDir, file).Replace('\\', '/');
                entries.AddRange(TemplateReader.ReadFile(file, display, source, log));
            }
        }

        Dictionary<string, ResolvedItem> selected = EntrySelector.Select(entries, log);
        (Dictionary<string, ResolvedItem> resolved, List<string> order) = ReskinResolver.Resolve(selected, log);

        var applier = new ItemStatApplier();
        List<AppliedItem> applied = applier.Apply(resolved, order, templates.Items, log);
        int fromClassRules = applier.ApplyClassRules(templates.Items, new HashSet<string>(resolved.Keys, StringComparer.Ordinal), log);
        templateData.Load(applied.Select(a => (a.Id, a.ModuleData)));
        int withModuleData = applied.Count(a => a.ModuleData.Count > 0);

        int overrides = entries.Count(e => e.IsOverride);
        int reskins = resolved.Values.Count(r => r.BaseId != null);
        string summary = $"{Prefix} item templates: {files} files, {entries.Count} entries ({entries.Count(e => e.Source == TemplateSource.User)} user, {overrides} overrides), " +
                         $"{selected.Count} items, {reskins} reskins, {applied.Count} applied, {fromClassRules} set by class rules, {withModuleData} with module data, {applier.MissingItems} not in the item database, " +
                         $"{log.Warnings} warnings, {log.Errors} errors ({timer.ElapsedMilliseconds} ms).";
        log.Info(summary);

        foreach ((PipelineLevel level, string message) in log.Lines)
        {
            string text = message.StartsWith(Prefix) ? message : $"{Prefix} {message}";
            switch (level)
            {
                case PipelineLevel.Error: logger.Error(text); break;
                case PipelineLevel.Warning: logger.Warning(text); break;
                case PipelineLevel.Info: logger.Info(text); break;
                default: logger.Debug(text); break;
            }
        }

        return Task.CompletedTask;
    }
}
