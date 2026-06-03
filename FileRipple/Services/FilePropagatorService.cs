using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using FileRipple.Helpers;
using FileRipple.Models;

namespace FileRipple.Services;

/// <summary>
/// Core engine that walks the folder tree rooted at
/// <see cref="PropagationOptions.TargetFolder"/> and places the chosen file
/// into every directory it discovers, following these rules:
/// <list type="bullet">
///   <item>If no file with that name exists → create it (copy / hard link / symlink).</item>
///   <item>If an identical file already exists → skip silently.</item>
///   <item>If a different file with the same name exists → overwrite it.</item>
/// </list>
/// Newly created files receive the same effective permissions as their
/// containing folder (see <see cref="ApplyFolderPermissions"/>).
/// </summary>
public sealed class FilePropagatorService
{
    // ------------------------------------------------------------------
    // Events – raised on the calling thread; the UI must marshal to the
    // dispatcher itself when wiring these up.
    // ------------------------------------------------------------------

    /// <summary>
    /// Raised for every log entry produced during a run.
    /// Arguments: (message, severity).
    /// </summary>
    public event Action<string, LogLevel>? LogMessage;

    /// <summary>
    /// Raised after each folder is processed.
    /// Arguments: (foldersProcessed, totalFolders).
    /// </summary>
    public event Action<int, int>? ProgressChanged;

    // ------------------------------------------------------------------
    // Public API
    // ------------------------------------------------------------------

    /// <summary>
    /// Synchronously propagates the source file into every folder within
    /// the target tree.  Designed to be called from a
    /// <see cref="System.Threading.Tasks.Task.Run(Action)"/> background task
    /// so the UI thread remains responsive.
    /// </summary>
    /// <param name="options">User-selected propagation settings.</param>
    /// <param name="cancellationToken">
    /// Token that aborts the run between folder iterations.
    /// </param>
    /// <returns>Aggregated statistics for the completed (or cancelled) run.</returns>
    public PropagationResult Propagate(
        PropagationOptions options,
        CancellationToken cancellationToken = default)
    {
        var result = new PropagationResult();
        var sw = Stopwatch.StartNew();

        Log($"Starting propagation in : {options.TargetFolder}", LogLevel.Info);
        Log($"Source file             : {options.SourceFile}", LogLevel.Info);
        Log($"Mode                    : {options.Mode}", LogLevel.Info);
        Log(new string('─', 70), LogLevel.Info);

        List<string> folders = GetAllFolders(options.TargetFolder);
        result.TotalFolders = folders.Count;

        Log($"Found {folders.Count} folder(s) to process.", LogLevel.Info);
        Log(string.Empty, LogLevel.Info);

        string fileName = Path.GetFileName(options.SourceFile);

        for (int i = 0; i < folders.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string folder = folders[i];
            string destination = Path.Combine(folder, fileName);

            ProgressChanged?.Invoke(i + 1, folders.Count);

            try
            {
                ProcessFolder(options, folder, destination, result);
            }
            catch (OperationCanceledException)
            {
                Log("⛔  Propagation cancelled by user.", LogLevel.Warning);
                throw;
            }
            catch (Exception ex)
            {
                result.Errors++;
                Log($"✗  ERROR      [{ShortPath(folder)}]  {ex.Message}", LogLevel.Error);
            }
        }

        sw.Stop();
        result.Elapsed = sw.Elapsed;

        Log(string.Empty, LogLevel.Info);
        Log(new string('─', 70), LogLevel.Info);
        Log(
            $"✔  Finished   Folders: {result.TotalFolders}  |  Copied: {result.Copied}  |  " +
            $"Skipped: {result.Skipped}  |  Overwritten: {result.Overwritten}  |  Errors: {result.Errors}",
            LogLevel.Success);
        Log($"⏱  Elapsed    {result.Elapsed:mm\\:ss\\.fff}", LogLevel.Info);

        return result;
    }

    // ------------------------------------------------------------------
    // Per-folder logic
    // ------------------------------------------------------------------

    /// <summary>
    /// Handles the copy / link / skip / overwrite decision for a single
    /// destination folder and updates <paramref name="result"/> accordingly.
    /// </summary>
    private void ProcessFolder(
        PropagationOptions options,
        string folder,
        string destination,
        PropagationResult result)
    {
        bool exists = File.Exists(destination);

        if (exists)
        {
            if (FilesAreIdentical(options.SourceFile, destination))
            {
                result.Skipped++;
                Log($"⏭  SKIP       [{ShortPath(folder)}]  identical file already present.",
                    LogLevel.Skip);
                return;
            }

            // Same name, different content → overwrite
            File.Delete(destination);
            result.Overwritten++;
            Log($"↺  OVERWRITE  [{ShortPath(folder)}]  existing file replaced.", LogLevel.Overwrite);
        }

        CreateFile(options.Mode, options.SourceFile, destination, folder);

        if (!exists) result.Copied++;
        Log($"✔  OK         [{ShortPath(folder)}]  →  {Path.GetFileName(destination)}",
            LogLevel.Success);
    }

    // ------------------------------------------------------------------
    // File creation
    // ------------------------------------------------------------------

    /// <summary>
    /// Creates the file at <paramref name="destination"/> using the method
    /// specified by <paramref name="mode"/>, then applies the parent
    /// folder's ACL so that the new entry has the same effective permissions
    /// as every other file in that directory.
    /// </summary>
    private static void CreateFile(
        PropagationMode mode,
        string source,
        string destination,
        string folder)
    {
        switch (mode)
        {
            case PropagationMode.FullCopy:
                // Overwrite flag is false here because we already deleted the old
                // file (if any) in ProcessFolder before reaching this point.
                File.Copy(source, destination, overwrite: false);
                break;

            case PropagationMode.HardLink:
                // P/Invoke wrapper — throws Win32Exception on failure.
                WindowsInterop.CreateHardLink(source, destination);
                break;

            case PropagationMode.SymbolicLink:
                // Available in .NET 6+.  Requires admin rights or Developer Mode.
                File.CreateSymbolicLink(destination, source);
                break;
        }

        // Apply the parent folder's access rules to the newly created entry.
        ApplyFolderPermissions(destination, folder);
    }

    // ------------------------------------------------------------------
    // Permission inheritance
    // ------------------------------------------------------------------

    /// <summary>
    /// Reads the parent folder's DACL and writes an equivalent rule set onto
    /// the file so that its effective permissions match those of its container.
    /// Only rules applicable to file objects (ObjectInherit or no inheritance
    /// flag) are transferred; directory-only rules are discarded.
    /// </summary>
    /// <remarks>
    /// This call is best-effort.  Any failure is swallowed so that a
    /// permission error on one file does not abort the entire run.
    /// Hard links and symbolic links share ACL data with their target, so
    /// this call is a no-op in those cases but harmless.
    /// </remarks>
    private static void ApplyFolderPermissions(string filePath, string folderPath)
    {
        try
        {
            var dirInfo = new DirectoryInfo(folderPath);
            var dirSecurity = dirInfo.GetAccessControl(AccessControlSections.Access);

            var fileSecurity = new FileSecurity();

            foreach (FileSystemAccessRule rule in
                dirSecurity.GetAccessRules(
                    includeExplicit: true,
                    includeInherited: true,
                    targetType: typeof(SecurityIdentifier)))
            {
                // Skip rules that only apply to sub-containers (child folders),
                // not to object entries (files).
                if (rule.InheritanceFlags == InheritanceFlags.ContainerInherit)
                    continue;

                // Strip inheritance/propagation flags — files don't propagate ACLs.
                var fileRule = new FileSystemAccessRule(
                    identity: rule.IdentityReference,
                    fileSystemRights: rule.FileSystemRights,
                    inheritanceFlags: InheritanceFlags.None,
                    propagationFlags: PropagationFlags.None,
                    type: rule.AccessControlType);

                fileSecurity.AddAccessRule(fileRule);
            }

            new FileInfo(filePath).SetAccessControl(fileSecurity);
        }
        catch
        {
            // Best-effort; silently ignore any ACL errors.
        }
    }

    // ------------------------------------------------------------------
    // File comparison
    // ------------------------------------------------------------------

    /// <summary>
    /// Returns <see langword="true"/> when the two files have identical
    /// content.  Performs a fast length check first, then compares the
    /// bytes in 80 KiB chunks to avoid loading large files into memory.
    /// </summary>
    private static bool FilesAreIdentical(string path1, string path2)
    {
        var info1 = new FileInfo(path1);
        var info2 = new FileInfo(path2);

        // Lengths differ → definitely not identical.
        if (info1.Length != info2.Length)
            return false;

        const int bufferSize = 81_920; // 80 KiB
        byte[] buf1 = new byte[bufferSize];
        byte[] buf2 = new byte[bufferSize];

        using var fs1 = new FileStream(path1, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize);
        using var fs2 = new FileStream(path2, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize);

        int read;
        while ((read = fs1.Read(buf1, 0, bufferSize)) > 0)
        {
            int read2 = fs2.Read(buf2, 0, read);
            if (read2 != read)
                return false;
            if (!buf1.AsSpan(0, read).SequenceEqual(buf2.AsSpan(0, read2)))
                return false;
        }

        return true;
    }

    // ------------------------------------------------------------------
    // Folder enumeration
    // ------------------------------------------------------------------

    /// <summary>
    /// Returns the root folder itself followed by every descendant directory
    /// in breadth-first order.  Inaccessible sub-trees are skipped with a
    /// warning rather than aborting the entire enumeration.
    /// </summary>
    private List<string> GetAllFolders(string root)
    {
        var list = new List<string> { root };

        try
        {
            foreach (string dir in
                Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories))
            {
                list.Add(dir);
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            Log($"⚠  Access denied during enumeration: {ex.Message}", LogLevel.Warning);
        }
        catch (Exception ex)
        {
            Log($"⚠  Enumeration warning: {ex.Message}", LogLevel.Warning);
        }

        return list;
    }

    // ------------------------------------------------------------------
    // Private helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Fires <see cref="LogMessage"/> if any subscriber is attached.
    /// Callers on the background thread; the UI subscriber marshals to
    /// the dispatcher itself via <c>Dispatcher.Invoke</c>.
    /// </summary>
    private void Log(string message, LogLevel level) =>
        LogMessage?.Invoke(message, level);

    /// <summary>
    /// Returns the last two path segments of <paramref name="path"/> so that
    /// log lines stay readable even for deeply nested directories.
    /// </summary>
    private static string ShortPath(string path)
    {
        string? parent = Path.GetDirectoryName(path);
        if (parent == null) return path;
        string parentName = Path.GetFileName(parent);
        string folderName = Path.GetFileName(path);
        return string.IsNullOrEmpty(parentName)
            ? folderName
            : $"…\\{parentName}\\{folderName}";
    }
}
