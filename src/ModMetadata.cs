using SPTarkov.Server.Core.Models.Spt.Mod;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;

namespace RealismCommonLib.Server;

public sealed class ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.fontaine.spt-realism-common-lib-server";
    public string Name { get; init; } = "spt-realism-common-lib-server";
    public string Author { get; init; } = "Fontaine";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new("1.0.0");
    public Range SptVersion { get; init; } = new("~4.1.0");
    // SPT's server-side enum prepatch definitions (user/patchers/{ModGuid}), unrelated to our BepInEx prepatcher.
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "CC BY-NC-ND 4.0";
}
