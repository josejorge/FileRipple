namespace FileRipple.Models;

/// <summary>
/// Specifies how the file will be placed into each sub-folder during a
/// propagation run. Each mode has different trade-offs for disk space,
/// portability, and OS privilege requirements.
/// </summary>
public enum PropagationMode
{
    /// <summary>
    /// Creates an independent binary copy of the source file in every folder.
    /// Changes to the original do not affect the copies.  Works across drives.
    /// </summary>
    FullCopy,

    /// <summary>
    /// Creates a hard link — an additional directory entry that points to the
    /// exact same on-disk data as the source file.  Editing one entry edits all
    /// of them.  Both entries must reside on the same NTFS volume.
    /// </summary>
    HardLink,

    /// <summary>
    /// Creates a symbolic link (soft link) — a path alias that transparently
    /// redirects reads and writes to the original file.  Works across drives.
    /// Requires administrator privileges or Windows Developer Mode to be enabled.
    /// </summary>
    SymbolicLink
}

/// <summary>
/// Carries all user-selected settings that govern a single propagation run.
/// Instances are immutable after construction (init-only properties).
/// </summary>
public sealed class PropagationOptions
{
    /// <summary>
    /// Absolute path to the root folder.  The chosen file will be placed here
    /// and in every descendent directory.
    /// </summary>
    public required string TargetFolder { get; init; }

    /// <summary>Full path of the file to propagate into the folder tree.</summary>
    public required string SourceFile { get; init; }

    /// <summary>Determines whether to copy, hard-link, or symbolic-link the file.</summary>
    public PropagationMode Mode { get; init; } = PropagationMode.FullCopy;
}
