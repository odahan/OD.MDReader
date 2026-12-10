using MDRead.Constants;
using System.Windows;
using System.Windows.Media;

namespace MDRead.Tests;

/// <summary>
/// Verifies that compiled WPF resources can construct the main window at runtime.
/// </summary>
public sealed class MainWindowLoadingTests
{
    [Fact]
    public void Constructor_LoadsCompiledXamlAndPrefixesSelectedLines()
    {
        Exception? capturedException = null;
        var thread = new Thread(() =>
        {
            try
            {
                var application = new App();
                application.InitializeComponent();
                var window = new MainWindow();

                var cornerBrush = Assert.IsType<SolidColorBrush>(
                    window.MarkdownEditor.Resources[SystemColors.ControlBrushKey]);
                Assert.Equal(
                    (Color)ColorConverter.ConvertFromString(
                        ThemePalette.Dark.ScrollTrack)!,
                    cornerBrush.Color);

                // A selection that starts on an empty first line must not crash.
                window.MarkdownEditor.Text = "\nalpha";
                window.MarkdownEditor.Select(0, 0);
                window.PrefixSelectedLines("# ");
                Assert.Equal("# \nalpha", window.MarkdownEditor.Text);
                Assert.Equal(2, window.MarkdownEditor.SelectionStart);
                Assert.Equal(0, window.MarkdownEditor.SelectionLength);

                window.MarkdownEditor.Text = "alpha\nbeta";
                window.MarkdownEditor.Select(0, 6);
                window.PrefixSelectedLines("- ");
                Assert.Equal("- alpha\n- beta", window.MarkdownEditor.Text);
                Assert.Equal(2, window.MarkdownEditor.SelectionStart);
                Assert.Equal(6, window.MarkdownEditor.SelectionLength);

                window.Close();
            }
            catch (Exception exception)
            {
                capturedException = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);

        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)));

        Assert.Null(capturedException);
    }
}
