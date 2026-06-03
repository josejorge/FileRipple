using System.ComponentModel;
using System.Runtime.InteropServices;

namespace FileRipple.Helpers;

/// <summary>
/// Thin managed wrappers around Windows-only native API functions that are
/// not exposed through the BCL for the target framework version.
/// </summary>
internal static class WindowsInterop
{
    // ------------------------------------------------------------------
    // Native import
    // ------------------------------------------------------------------

    /// <summary>
    /// Win32 CreateHardLink — establishes a hard link between an existing
    /// file and a new directory entry on the same NTFS volume.
    /// </summary>
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLinkW(
        string lpFileName,          // new link path
        string lpExistingFileName,  // existing file
        IntPtr lpSecurityAttributes);

    // ------------------------------------------------------------------
    // Public helpers
    // ------------------------------------------------------------------

    /// <summary>
    /// Creates a hard link at <paramref name="linkPath"/> pointing to the
    /// same on-disk data as <paramref name="sourcePath"/>.
    /// </summary>
    /// <param name="sourcePath">The existing file to link to.</param>
    /// <param name="linkPath">The new directory entry (hard link) to create.</param>
    /// <exception cref="Win32Exception">
    /// Thrown when the OS returns an error, e.g. when the two paths are on
    /// different volumes (ERROR_NOT_SAME_DEVICE = 17).
    /// </exception>
    public static void CreateHardLink(string sourcePath, string linkPath)
    {
        if (!CreateHardLinkW(linkPath, sourcePath, IntPtr.Zero))
        {
            int err = Marshal.GetLastWin32Error();
            string hint = err == 17
                ? " (Hard links require both paths to be on the same drive.)"
                : string.Empty;
            throw new Win32Exception(err,
                $"CreateHardLink failed for '{linkPath}'.{hint}");
        }
    }
}
