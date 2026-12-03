namespace RealismCommonLib.Server.ItemStats;

public enum PipelineLevel
{
    Debug,
    Info,
    Warning,
    Error,
}

// Collects everything the pipeline reports. The loader forwards Info and above to the SPT console and writes the
// full list (Debug included) to the debug log file, so the pure pipeline code needs no SPT types.
public sealed class PipelineLog
{
    public List<(PipelineLevel Level, string Message)> Lines { get; } = [];
    public int Warnings { get; private set; }
    public int Errors { get; private set; }

    public void Debug(string message) => Lines.Add((PipelineLevel.Debug, message));
    public void Info(string message) => Lines.Add((PipelineLevel.Info, message));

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
