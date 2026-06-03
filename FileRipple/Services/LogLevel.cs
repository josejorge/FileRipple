namespace FileRipple.Services;

/// <summary>
/// Severity / category of a single log entry produced by
/// <see cref="FilePropagatorService"/> during a propagation run.
/// Used by the UI to apply per-entry colour coding in the activity log.
/// </summary>
public enum LogLevel
{
    /// <summary>Neutral informational message (headings, counters).</summary>
    Info,

    /// <summary>A file was successfully created (copy, hard link, or symlink).</summary>
    Success,

    /// <summary>A non-fatal warning (e.g. partial enumeration failure).</summary>
    Warning,

    /// <summary>An error that prevented file creation in a specific folder.</summary>
    Error,

    /// <summary>An identical file already existed — no action was taken.</summary>
    Skip,

    /// <summary>An existing file with the same name was replaced.</summary>
    Overwrite
}
