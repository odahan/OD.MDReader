using MDRead.Constants;
using MDRead.Models;
using MDRead.Services;
using MDRead.ViewModels;

namespace MDRead.Tests;

/// <summary>
/// Verifies main view-model initialization, state transitions, and window commands.
/// </summary>
public sealed class MainWindowViewModelStateTests
{
    [Fact]
    public void Constructor_AlwaysStartsOnHtmlTab()
    {
        var context = new ViewModelTestContext
        {
            Settings =
            {
                Settings = new UserSettings
                {
                    IsDark = false,
                    IsWordWrapEnabled = false
                }
            }
        };

        var viewModel = context.CreateViewModel();

        Assert.False(viewModel.IsDarkTheme);
        Assert.False(viewModel.IsMarkdownTabSelected);
        Assert.False(viewModel.IsWordWrapEnabled);
        Assert.Equal(AppText.UntitledWindowTitle, viewModel.WindowTitle);
        Assert.Equal(AppText.ReadyStatus, viewModel.StatusText);
        Assert.True(viewModel.ExitPreviewCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("--light", false)]
    [InlineData("--LIGHT", false)]
    [InlineData("--dark", true)]
    [InlineData("--DARK", true)]
    public void Constructor_CommandLineThemeOverridesSettings(
        string argument,
        bool expectedDarkTheme)
    {
        var context = new ViewModelTestContext();
        context.Settings.Settings.IsDark = !expectedDarkTheme;

        var viewModel = context.CreateViewModel(argument);

        Assert.Equal(expectedDarkTheme, viewModel.IsDarkTheme);
    }

    [Fact]
    public void CreateDesktopShortcut_UpdatesTheStatusWithTheShortcutPath()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();

        viewModel.CreateDesktopShortcutCommand.Execute(null);

        Assert.Equal(1, context.DesktopShortcuts.RequestCount);
        Assert.Equal(
            string.Format(
                AppText.DesktopShortcutCreatedStatusFormat,
                context.DesktopShortcuts.Result.ShortcutPath),
            viewModel.StatusText);
    }

    [Fact]
    public void AssociateMarkdownFiles_UpdatesTheStatusAfterRegisteringTheExtensions()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();

        Assert.False(viewModel.IsMarkdownFileAssociationRegistered);

        viewModel.AssociateMarkdownFilesCommand.Execute(null);

        Assert.Equal(1, context.FileAssociations.RequestCount);
        Assert.Equal(AppText.MarkdownFilesAssociatedStatus, viewModel.StatusText);
        Assert.True(viewModel.IsMarkdownFileAssociationRegistered);
    }

    [Fact]
    public void SelectingMarkdownTab_FocusesAndUpdatesEscapeCommandWithoutPersisting()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();
        Assert.True(viewModel.ExitPreviewCommand.CanExecute(null));

        viewModel.IsMarkdownTabSelected = true;

        Assert.Equal(0, context.Settings.SaveCount);
        Assert.Equal(1, context.Editor.FocusRequestCount);
        Assert.False(viewModel.ExitPreviewCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WordWrap_UpdatesAndSavesSettingsImmediately(bool initialValue)
    {
        var context = new ViewModelTestContext();
        context.Settings.Settings.IsWordWrapEnabled = initialValue;
        var viewModel = context.CreateViewModel();

        Assert.Equal(initialValue, viewModel.IsWordWrapEnabled);
        Assert.Equal(0, context.Settings.SaveCount);

        viewModel.IsWordWrapEnabled = !initialValue;

        Assert.Equal(!initialValue, viewModel.IsWordWrapEnabled);
        Assert.Equal(!initialValue, context.Settings.Settings.IsWordWrapEnabled);
        Assert.Equal(1, context.Settings.SaveCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WordWrap_PersistsAcrossViewModelInstances(bool initialValue)
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var settingsPath = temporaryDirectory.GetPath("settings.json");
        var settingsService = new JsonSettingsService(settingsPath);
        settingsService.Save(new UserSettings { IsWordWrapEnabled = initialValue });
        var context = new ViewModelTestContext();

        MainWindowViewModel CreateViewModel() => new(
            context.Dialogs,
            context.Editor,
            context.DesktopShortcuts,
            context.FileAssociations,
            context.Shell,
            new JsonSettingsService(settingsPath),
            []);

        var viewModel = CreateViewModel();
        Assert.Equal(initialValue, viewModel.IsWordWrapEnabled);

        viewModel.IsWordWrapEnabled = !initialValue;

        var restartedViewModel = CreateViewModel();
        Assert.Equal(!initialValue, restartedViewModel.IsWordWrapEnabled);
    }

    [Fact]
    public void ThemeCommands_UpdateSettingsAndPreview()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();
        viewModel.InitializePreview();

        viewModel.UseLightThemeCommand.Execute(null);

        Assert.False(viewModel.IsDarkTheme);
        Assert.False(context.Settings.Settings.IsDark);
        Assert.Contains(HtmlTemplates.LightStyles, viewModel.PreviewHtml);
        Assert.Contains(
            "::-webkit-scrollbar-corner{background:#f2f4f7}",
            HtmlTemplates.LightStyles);

        viewModel.UseDarkThemeCommand.Execute(null);

        Assert.True(viewModel.IsDarkTheme);
        Assert.True(context.Settings.Settings.IsDark);
        Assert.Contains(HtmlTemplates.DarkStyles, viewModel.PreviewHtml);
        Assert.Contains(
            "::-webkit-scrollbar-corner{background:#1e1e1e}",
            HtmlTemplates.DarkStyles);
        Assert.Equal(2, context.Settings.SaveCount);
    }

    [Fact]
    public void InitializePreview_RendersHtmlWithHostBridge()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();
        viewModel.MarkdownText = "# Hello";

        viewModel.InitializePreview();

        Assert.Contains("<h1 id=\"hello\" data-md-start=\"0\" data-md-end=\"7\">", viewModel.PreviewHtml);
        Assert.Contains("data-md-text=\"exact\">Hello</span>", viewModel.PreviewHtml);
        Assert.Contains(HtmlTemplates.InternalAnchorScript, viewModel.PreviewHtml);
        Assert.Contains(HtmlTemplates.ClickInterceptionScript, viewModel.PreviewHtml);
        Assert.Contains(HtmlTemplates.KeyboardInterceptionScript, viewModel.PreviewHtml);
        Assert.Contains("<html lang=\"en\">", viewModel.PreviewHtml);
    }

    [Fact]
    public async Task MarkdownTextChange_DebouncesAndRefreshesReadyPreview()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();
        viewModel.InitializePreview();

        viewModel.MarkdownText = "First";
        viewModel.MarkdownText = "Second";
        await Task.Delay(ApplicationConstants.PreviewRenderDelayMilliseconds + 150, TestContext.Current.CancellationToken);

        Assert.Equal("Second", viewModel.PreviewSource);
        Assert.Contains(">Second</span>", viewModel.PreviewHtml);
        Assert.DoesNotContain(">First</span>", viewModel.PreviewHtml);
    }

    [Fact]
    public async Task RefreshPreviewForSynchronization_UsesTheCurrentSourceWithoutRenavigating()
    {
        var viewModel = new ViewModelTestContext().CreateViewModel();
        viewModel.InitializePreview();
        viewModel.MarkdownText = "New source";

        viewModel.RefreshPreviewForSynchronization();

        var revision = viewModel.PreviewRevision;
        Assert.Equal("New source", viewModel.PreviewSource);
        Assert.Contains(">New source</span>", viewModel.PreviewHtml);

        await Task.Delay(ApplicationConstants.PreviewRenderDelayMilliseconds + 150, TestContext.Current.CancellationToken);
        Assert.Equal(revision, viewModel.PreviewRevision);
    }

    [Fact]
    public void ExitCommands_RequestWindowClosureWhenAllowed()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();
        var requestCount = 0;
        viewModel.CloseRequested += (_, _) => requestCount++;

        viewModel.ExitCommand.Execute(null);
        viewModel.ExitPreviewCommand.Execute(null);

        Assert.Equal(2, requestCount);
    }

    [Fact]
    public void ShowAbout_DisplaysCentralizedContent()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();

        viewModel.ShowAboutCommand.Execute(null);

        var message = Assert.Single(context.Dialogs.Messages);
        Assert.Equal(AppText.AboutMessage, message.Message);
        Assert.Equal(AppText.AboutTitle, message.Title);
        Assert.Contains("Markdig", message.Message);
    }

    [Fact]
    public void ReportPreviewFailure_DisplaysExceptionMessage()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();

        viewModel.ReportPreviewFailure(new InvalidOperationException("Unavailable"));

        var message = Assert.Single(context.Dialogs.Messages);
        Assert.Contains("Unavailable", message.Message);
    }

    [Theory]
    [InlineData(nameof(DialogChoice.No), true)]
    [InlineData(nameof(DialogChoice.Cancel), false)]
    public void CanClose_RespectsUnsavedChangeChoice(
        string choiceName,
        bool expected)
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();
        viewModel.MarkdownText = "Changed";
        context.Dialogs.EnqueueSaveConfirmation(
            Enum.Parse<DialogChoice>(choiceName));

        var result = viewModel.CanClose();

        Assert.Equal(expected, result);
    }

    [Fact]
    public void CanClose_CleanDocumentDoesNotPrompt()
    {
        var context = new ViewModelTestContext();
        var viewModel = context.CreateViewModel();

        var result = viewModel.CanClose();

        Assert.True(result);
        Assert.Empty(context.Dialogs.Messages);
    }
}
