using System.Windows;

namespace FileRipple.Views;

/// <summary>
/// Modal "About" dialog that displays application metadata, version, and
/// author credits.  Opened from the Help menu in <see cref="MainWindow"/>.
/// </summary>
public partial class AboutWindow : Window
{
    /// <summary>Initialises the About window and its generated XAML components.</summary>
    public AboutWindow()
    {
        InitializeComponent();
    }

    /// <summary>Closes the dialog when the user clicks the Close button.</summary>
    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
}
