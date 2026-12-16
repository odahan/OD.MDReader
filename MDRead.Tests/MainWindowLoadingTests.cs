using MDRead.Constants;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace MDRead.Tests;

/// <summary>
/// Verifies that compiled WPF resources can construct the main window at runtime.
/// </summary>
public sealed class MainWindowLoadingTests
{
    [Fact]
    public void MainWindow_LoadsCompiledXamlAndSupportsMarkdownEditing()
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

                VerifyMarkdownSearch(window);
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

    /// <summary>Verifies routed search commands, wraparound, replacements, and undo.</summary>
    private static void VerifyMarkdownSearch(MainWindow window)
    {
        var viewModel = new ViewModelTestContext().CreateViewModel();
        viewModel.MarkdownText = "one ALPHA, alpha, alpha";
        window.DataContext = viewModel;
        window.MarkdownTab.IsSelected = true;
        window.ShowActivated = false;
        window.Show();
        var editor = window.MarkdownEditor;
        editor.Select(0, 0);

        ApplicationCommands.Find.Execute(null, editor);
        Assert.Equal(Visibility.Visible, window.MarkdownSearchBar.Visibility);
        Assert.Equal(Visibility.Collapsed, window.MarkdownReplaceRow.Visibility);
        window.MarkdownFindText.Text = "alpha";

        Click(window.FindNextButton);
        Assert.Equal("ALPHA", editor.SelectedText);
        Assert.Equal("Line 1, column 5", window.MarkdownSearchStatus.Text);
        var adornerLayer = Assert.IsType<AdornerLayer>(AdornerLayer.GetAdornerLayer(editor));
        Assert.IsType<MarkdownRangeHighlight>(Assert.Single(adornerLayer.GetAdorners(editor)));
        Assert.Same(window.Resources[ThemeResourceKeys.MenuForeground], window.FindNextButton.Foreground);
        Assert.Same(window.FindNextButton.Foreground, window.FindPreviousButton.Foreground);

        editor.Select(0, 0);
        Click(window.FindNextButton);
        Assert.Equal(11, editor.SelectionStart);
        Click(window.FindPreviousButton);
        Assert.Equal(4, editor.SelectionStart);
        Click(window.FindPreviousButton);
        Assert.Equal(18, editor.SelectionStart);
        Click(window.FindNextButton);
        Assert.Equal(4, editor.SelectionStart);

        ApplicationCommands.Replace.Execute(null, editor);
        Assert.Equal(Visibility.Visible, window.MarkdownReplaceRow.Visibility);
        window.MarkdownReplacementText.Text = "beta";
        editor.Select(0, 0);
        Click(window.ReplaceMatchButton);
        Assert.Equal("one beta, alpha, alpha", viewModel.MarkdownText);
        Assert.Equal("alpha", editor.SelectedText);

        window.MarkdownReplacementText.Clear();
        Click(window.ReplaceAllButton);
        Assert.Equal("one beta, , ", viewModel.MarkdownText);
        editor.Undo();
        Assert.Equal("one beta, alpha, alpha", viewModel.MarkdownText);

        window.MarkdownFindText.Text = "beta";
        window.MarkdownReplacementText.Text = "gamma";
        Click(window.ReplaceMatchButton);
        Assert.Equal("one gamma, alpha, alpha", viewModel.MarkdownText);
        Assert.Equal(UiText.LastSearchMatchReplaced, window.MarkdownSearchStatus.Text);

        window.MarkdownFindText.Text = "missing";
        Click(window.FindNextButton);
        Assert.Equal(UiText.NoSearchMatches, window.MarkdownSearchStatus.Text);
        Click(window.CloseMarkdownSearchButton);
        Assert.Equal(Visibility.Collapsed, window.MarkdownSearchBar.Visibility);
    }

    /// <summary>Raises the click event on a search control.</summary>
    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}
