using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using FileRipple.Models;
using FileRipple.Services;
using FileRipple.Views;
using Microsoft.Win32;

namespace FileRipple;

/// <summary>
/// Main application window.  Coordinates user input (folder / file selection,
/// mode choice), drives the <see cref="FilePropagatorService"/> on a
/// background thread, and displays real-time progress and log output.
/// </summary>
public partial class MainWindow : Window
{
    // ──────────────────────────────────────────────────────────────────
    // Fields
    // ──────────────────────────────────────────────────────────────────

    /// <summary>Core propagation engine (stateless between runs).</summary>
    private readonly FilePropagatorService _service = new();

    /// <summary>
    /// Cancellation source for the active run.  Replaced each time a new
    /// propagation starts; null when no run is in progress.
    /// </summary>
    private CancellationTokenSource? _cts;

    /// <summary>Tracks whether a propagation run is currently active.</summary>
    private bool _isRunning;

    // Log entry colours matching the VS Code dark-theme palette.
    private static readonly SolidColorBrush ClrInfo      = Brush("#D4D4D4");
    private static readonly SolidColorBrush ClrSuccess   = Brush("#6A9955");
    private static readonly SolidColorBrush ClrWarning   = Brush("#DCDCAA");
    private static readonly SolidColorBrush ClrError     = Brush("#F44747");
    private static readonly SolidColorBrush ClrSkip      = Brush("#808080");
    private static readonly SolidColorBrush ClrOverwrite = Brush("#CE9178");

    // ──────────────────────────────────────────────────────────────────
    // Lifecycle
    // ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Initialises the window, wires up service callbacks, and writes the
    /// welcome message to the activity log.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        WireServiceEvents();
        AppendLog("FileRipple ready.  Select a folder and a file, then click ▶ Start Propagation.",
                  LogLevel.Info);
    }

    // ──────────────────────────────────────────────────────────────────
    // Service event wiring
    // ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Subscribes to <see cref="FilePropagatorService"/> events and marshals
    /// each callback back onto the UI dispatcher thread.
    /// </summary>
    private void WireServiceEvents()
    {
        _service.LogMessage += (msg, level) =>
            Dispatcher.Invoke(() => AppendLog(msg, level));

        _service.ProgressChanged += (current, total) =>
            Dispatcher.Invoke(() =>
            {
                double pct = total == 0 ? 0 : (double)current / total * 100.0;
                ProgressBar.Value  = pct;
                TxtProgress.Text   = $"Processing folder {current} of {total} …";
                TxtFolderCount.Text = $"Folders: {total}";
            });
    }

    // ──────────────────────────────────────────────────────────────────
    // Menu handlers
    // ──────────────────────────────────────────────────────────────────

    /// <summary>Closes the application when the user chooses File → Exit.</summary>
    private void MenuExit_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Opens the About dialog as a modal child of this window.</summary>
    private void MenuAbout_Click(object sender, RoutedEventArgs e)
    {
        new AboutWindow { Owner = this }.ShowDialog();
    }

    // ──────────────────────────────────────────────────────────────────
    // Browse handlers
    // ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Opens an OS folder-picker dialog and stores the chosen path in
    /// <see cref="TxtFolderPath"/>.
    /// </summary>
    private void BtnBrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        // OpenFolderDialog is available in .NET 8 WPF.
        var dialog = new OpenFolderDialog
        {
            Title = "Select the root folder to propagate into"
        };

        if (dialog.ShowDialog() == true)
        {
            TxtFolderPath.Text       = dialog.FolderName;
            TxtFolderPath.Foreground = Brushes.Black;
            SetStatus($"Folder selected: {dialog.FolderName}");
        }
    }

    /// <summary>
    /// Opens an OS file-picker dialog and stores the chosen path in
    /// <see cref="TxtFilePath"/>.
    /// </summary>
    private void BtnBrowseFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title           = "Select the file to propagate",
            Filter          = "All files (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog() == true)
        {
            TxtFilePath.Text       = dialog.FileName;
            TxtFilePath.Foreground = Brushes.Black;
            SetStatus($"File selected: {Path.GetFileName(dialog.FileName)}");
        }
    }

    // ──────────────────────────────────────────────────────────────────
    // Propagation mode — visual selection feedback
    // ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Updates the border highlight on the three option cards to reflect
    /// whichever radio button is currently selected.
    /// </summary>
    private void PropMode_Changed(object sender, RoutedEventArgs e)
    {
        // BorderSoft is the last named element in the options block; if it is null
        // the XAML parser hasn't finished building the tree yet.
        if (BorderSoft is null) return;

        var sel   = new SolidColorBrush(Color.FromRgb(21,  101, 192)); // #1565C0
        var unsel = new SolidColorBrush(Color.FromRgb(189, 189, 189)); // #BDBDBD
        var selBg   = new SolidColorBrush(Color.FromRgb(227, 242, 253)); // #E3F2FD
        var unselBg = new SolidColorBrush(Colors.White);

        BorderCopy.BorderBrush  = RbCopy.IsChecked    == true ? sel   : unsel;
        BorderHard.BorderBrush  = RbHardLink.IsChecked == true ? sel   : unsel;
        BorderSoft.BorderBrush  = RbSymLink.IsChecked  == true ? sel   : unsel;
        BorderCopy.Background   = RbCopy.IsChecked    == true ? selBg : unselBg;
        BorderHard.Background   = RbHardLink.IsChecked == true ? selBg : unselBg;
        BorderSoft.Background   = RbSymLink.IsChecked  == true ? selBg : unselBg;
    }

    // ──────────────────────────────────────────────────────────────────
    // Start / Stop
    // ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Handles both the Start and Stop states of <see cref="BtnStart"/>.
    /// When idle  → validates inputs, builds options, and launches propagation.
    /// When active → requests cancellation of the running task.
    /// </summary>
    private async void BtnStart_Click(object sender, RoutedEventArgs e)
    {
        if (_isRunning)
        {
            _cts?.Cancel();
            return;
        }

        if (!TryGetInputs(out string folder, out string file))
            return;

        var mode = RbHardLink.IsChecked == true ? PropagationMode.HardLink
                 : RbSymLink.IsChecked  == true ? PropagationMode.SymbolicLink
                 : PropagationMode.FullCopy;

        var options = new PropagationOptions
        {
            TargetFolder = folder,
            SourceFile   = file,
            Mode         = mode
        };

        SetRunningState(true);

        _cts = new CancellationTokenSource();

        try
        {
            // Run the synchronous service on a thread-pool thread so the UI
            // remains responsive throughout the propagation.
            var token  = _cts.Token;
            var result = await Task.Run(() => _service.Propagate(options, token), token);

            TxtStats.Text = $"Done — {result.Copied} copied, {result.Skipped} skipped, " +
                            $"{result.Overwritten} overwritten, {result.Errors} error(s).";
            SetStatus("Propagation complete.");
            ProgressBar.Value = 100;
        }
        catch (OperationCanceledException)
        {
            TxtStats.Text = "Cancelled.";
            SetStatus("Propagation cancelled by user.");
        }
        catch (Exception ex)
        {
            AppendLog($"Fatal error: {ex.Message}", LogLevel.Error);
            SetStatus("Propagation failed — see log for details.");
            MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetRunningState(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    /// <summary>Clears the activity log and resets progress indicators.</summary>
    private void BtnClearLog_Click(object sender, RoutedEventArgs e)
    {
        RichLog.Document.Blocks.Clear();
        ProgressBar.Value   = 0;
        TxtProgress.Text    = string.Empty;
        TxtStats.Text       = "Ready to propagate.";
        TxtFolderCount.Text = "Folders: —";
        SetStatus("Log cleared.");
        AppendLog("Log cleared. Ready for a new run.", LogLevel.Info);
    }

    // ──────────────────────────────────────────────────────────────────
    // Helpers
    // ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Validates the folder and file paths entered by the user.
    /// Displays a warning MessageBox on the first validation failure.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when both inputs are valid and
    /// <paramref name="folder"/> / <paramref name="file"/> are populated.
    /// </returns>
    private bool TryGetInputs(out string folder, out string file)
    {
        folder = TxtFolderPath.Text;
        file   = TxtFilePath.Text;

        if (string.IsNullOrWhiteSpace(folder) || folder.StartsWith("No folder"))
        {
            Warn("Please select a target folder first.", "Missing Folder");
            return false;
        }
        if (!Directory.Exists(folder))
        {
            Warn($"The selected folder does not exist:\n{folder}", "Invalid Folder");
            return false;
        }
        if (string.IsNullOrWhiteSpace(file) || file.StartsWith("No file"))
        {
            Warn("Please select a source file first.", "Missing File");
            return false;
        }
        if (!File.Exists(file))
        {
            Warn($"The selected file does not exist:\n{file}", "Invalid File");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Switches the UI between the running and idle states:
    /// toggles the Start / Stop button label and style, and disables /
    /// re-enables input controls.
    /// </summary>
    private void SetRunningState(bool running)
    {
        _isRunning = running;

        BtnStart.Content = running ? "⏹  Stop" : "▶  Start Propagation";
        BtnStart.Style   = (Style)FindResource(running ? "DangerBtn" : "PrimaryBtn");

        BtnBrowseFolder.IsEnabled = !running;
        BtnBrowseFile.IsEnabled   = !running;
        RbCopy.IsEnabled          = !running;
        RbHardLink.IsEnabled      = !running;
        RbSymLink.IsEnabled       = !running;

        if (running)
        {
            TxtStats.Text   = "Propagation in progress…";
            SetStatus("Running…");
        }
    }

    /// <summary>
    /// Appends a timestamped, colour-coded entry to the activity log
    /// RichTextBox.  Must be called on the UI thread.
    /// </summary>
    private void AppendLog(string message, LogLevel level)
    {
        if (string.IsNullOrEmpty(message))
        {
            // Blank separator line
            RichLog.Document.Blocks.Add(new Paragraph());
            return;
        }

        string ts   = DateTime.Now.ToString("HH:mm:ss.fff");
        var    para = new Paragraph(new Run($"[{ts}]  {message}"))
        {
            Foreground = GetLogBrush(level)
        };

        RichLog.Document.Blocks.Add(para);
        RichLog.ScrollToEnd();
    }

    /// <summary>Updates the bottom status bar text.</summary>
    private void SetStatus(string message) => TxtStatus.Text = message;

    /// <summary>Shows a warning MessageBox with a consistent style.</summary>
    private void Warn(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    // ──────────────────────────────────────────────────────────────────
    // Static utilities
    // ──────────────────────────────────────────────────────────────────

    /// <summary>Returns the colour brush that matches a given log severity.</summary>
    private static SolidColorBrush GetLogBrush(LogLevel level) => level switch
    {
        LogLevel.Success   => ClrSuccess,
        LogLevel.Warning   => ClrWarning,
        LogLevel.Error     => ClrError,
        LogLevel.Skip      => ClrSkip,
        LogLevel.Overwrite => ClrOverwrite,
        _                  => ClrInfo
    };

    /// <summary>
    /// Convenience factory for a frozen <see cref="SolidColorBrush"/> from a
    /// six-character HTML hex colour string (without the leading #).
    /// </summary>
    private static SolidColorBrush Brush(string hex)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        var b = new SolidColorBrush(c);
        b.Freeze(); // immutable → safe to share across threads
        return b;
    }
}
