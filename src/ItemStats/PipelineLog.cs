namespace RealismCommonLib.Server.ItemStats;

public enum PipelineLevel
{
    Debug,
    Warning,
    Error,
}

// Collects everything the pipeline reports, so the pure pipeline code needs no SPT types. The loader forwards it to
// the SPT logger. No Info level: SPT asks mods to log only warnings and errors by default.
public sealed class PipelineLog
{
    public List<(PipelineLevel Level, string Message)> Lines { get; } = [];
    public int Warnings { get; private set; }
    public int Errors { get; private set; }

    public void Debug(string message) => Lines.Add((PipelineLevel.Debug, message));

    public void Warn(string message)
    {
        Warnings++;
        Lines.Add((PipelineLevel.Warning, message));
    }

    public void Error(string message)
    {
        Errors++;
        Lines.Add((PipelineLevel.Error, message));
    }
}
