namespace FileRipple.Models;

/// <summary>
/// Aggregated statistics produced at the end of a propagation run.
/// Returned by <see cref="Services.FilePropagatorService.Propagate"/>.
/// </summary>
public sealed class PropagationResult
{
    /// <summary>Total number of directories visited (root + all descendants).</summary>
    public int TotalFolders { get; set; }

    /// <summary>Number of folders where the file was newly created.</summary>
    public int Copied { get; set; }

    /// <summary>
    /// Number of folders where an identical file already existed and was
    /// therefore left untouched.
    /// </summary>
    public int Skipped { get; set; }

    /// <summary>
    /// Number of folders where a file with the same name but different
    /// content was replaced.
    /// </summary>
    public int Overwritten { get; set; }

    /// <summary>Number of folders where an error prevented file creation.</summary>
    public int Errors { get; set; }

    /// <summary>Wall-clock time elapsed for the entire propagation run.</summary>
    public TimeSpan Elapsed { get; set; }
}
