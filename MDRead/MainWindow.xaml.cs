using MDRead.Constants;
using MDRead.Markdown;
using MDRead.Services;
using MDRead.ViewModels;
using Microsoft.Web.WebView2.Core;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace MDRead;

/// <summary>
/// Provides the WPF-specific integration required by the main view model.
/// </summary>
public partial class MainWindow : Window, IEditorTextOperations
{
    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmUseImmersiveDarkModeBefore20H1 = 19;

    private MainWindowViewModel? _viewModel;
    private int _pendingInternalNavigations;
    private string? _mappedPreviewResourceRoot;
    private TaskCompletionSource<bool>? _previewReady;
    private ulong? _previewNavigationId;
    private MarkdownRangeHighlight? _markdownHighlight;
    private bool _updateHandoffPending;
    private string _previewScrollKey = string.Empty;
    private Point _previewScrollOffset;
    private bool _hasPreviewScrollOffset;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        ApplyTheme(ThemePalette.Dark);
        SourceInitialized += (_, _) =>
            ApplyTitleBarTheme(_viewModel?.IsDarkTheme ?? true);
    }

    /// <summary>
    /// Attaches the view model after all window-dependent services have been composed.
    /// </summary>
    /// <param name="viewModel">The main window view model.</param>
    internal void AttachViewModel(MainWindowViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        if (_viewModel is not null)
        {
            throw new InvalidOperationException(AppText.ViewModelAlreadyAttached);
        }

        _viewModel = viewModel;
        DataContext = viewModel;
        Closed += (_, _) => viewModel.Updates?.CheckForUpdatesCommand.Cancel();
        viewModel.PropertyChanged += ViewModel_PropertyChanged;
        viewModel.CloseRequested += ViewModel_CloseRequested;

        ApplyTheme(ThemePalette.Select(viewModel.IsDarkTheme));
        ApplySavedWindowPlacement();
        _ = InitializePreviewAsync();
    }

    /// <inheritdoc />
    public void WrapSelection(string prefix, string suffix)
    {
        var selectionStart = MarkdownEditor.SelectionStart;
        var selectedText = MarkdownEditor.SelectedText;
        var replacement = string.IsNullOrEmpty(selectedText)
            ? MarkdownSyntax.PlaceholderText
            : selectedText;

        MarkdownEditor.SelectedText = string.Concat(prefix, replacement, suffix);
        MarkdownEditor.SelectionStart = selectionStart + prefix.Length;
        MarkdownEditor.SelectionLength = replacement.Length;
        MarkdownEditor.Focus();
    }

    /// <inheritdoc />
    public void PrefixSelectedLines(string prefix)
    {
        var selectionStart = MarkdownEditor.SelectionStart;
        var selectionLength = MarkdownEditor.SelectionLength;
        var selectionEnd = selectionStart + selectionLength;
        var editorText = MarkdownEditor.Text;
        var firstLineStart = selectionStart == 0
            ? 0
            : editorText.LastIndexOf(
                DocumentConstants.LineFeed,
                selectionStart - 1) + 1;
        var lastLineEnd = editorText.IndexOf(DocumentConstants.LineFeed, selectionEnd);

        if (lastLineEnd < 0)
        {
            lastLineEnd = editorText.Length;
        }

        var originalBlock = editorText[firstLineStart..lastLineEnd];
        var prefixedBlock = string.Join(
            DocumentConstants.LineFeedString,
            originalBlock
                .Split(DocumentConstants.LineFeed)
                .Select(line => prefix + line));

        MarkdownEditor.Select(firstLineStart, originalBlock.Length);
        MarkdownEditor.SelectedText = prefixedBlock;

        var newStart = selectionStart
            + (CountLineFeeds(editorText, firstLineStart, selectionStart) + 1)
            * prefix.Length;
        var prefixesBeforeEnd = selectionLength == 0
            ? CountLineFeeds(editorText, firstLineStart, selectionEnd) + 1
            : CountLineFeeds(editorText, firstLineStart, selectionEnd)
                + (selectionEnd > 0
                    && editorText[selectionEnd - 1] == DocumentConstants.LineFeed
                        ? 0
                        : 1);
        var newEnd = selectionEnd + prefixesBeforeEnd * prefix.Length;

        var blockEnd = firstLineStart + prefixedBlock.Length;
        var clampedStart = Math.Min(newStart, blockEnd);
        var clampedEnd = Math.Min(newEnd, blockEnd);
        MarkdownEditor.Select(
            clampedStart,
            Math.Max(0, clampedEnd - clampedStart));
        MarkdownEditor.Focus();
    }

    /// <summary>Counts line feeds within a text range.</summary>
    private static int CountLineFeeds(string text, int start, int end)
    {
        var count = 0;
        for (var index = start; index < end; index++)
        {
            if (text[index] == DocumentConstants.LineFeed)
            {
                count++;
            }
        }

        return count;
    }

    /// <inheritdoc />
    public void FocusEditor() => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
    {
        if (MarkdownTab.IsSelected)
        {
            MarkdownEditor.Focus();
        }
    });

    /// <summary>
    /// Transfers keyboard focus to the content of the newly selected tab.
    /// </summary>
    private void ContentTabs_SelectionChanged(object sender, SelectionChangedEventArgs eventArgs)
    {
        if (!IsLoaded || eventArgs.OriginalSource != sender)
        {
            return;
        }

        if (MarkdownTab.IsSelected)
        {
            FocusEditor();
        }
        else
        {
            FocusPreview();
        }
    }

    /// <summary>
    /// Focuses the initialized preview after the tab content has been laid out.
    /// </summary>
    private void FocusPreview() => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
    {
        if (HtmlTab.IsSelected && PreviewBrowser.IsVisible && PreviewBrowser.CoreWebView2 is not null)
        {
            PreviewBrowser.Focus();
        }
    });

    /// <inheritdoc />
    public void SynchronizeHtmlPreview() => _ = SynchronizeHtmlPreviewAsync();

    /// <inheritdoc />
    public void SynchronizeMarkdownEditor() => _ = SynchronizeMarkdownEditorAsync();

    /// <summary>
    /// Resolves unsaved changes on the UI thread after the update has been verified.
    /// </summary>
    internal bool PrepareUpdateShutdown() => Dispatcher.Invoke(() =>
    {
        if (!IsVisible || !ViewModel.CanClose())
        {
            return false;
        }

        Environment.SetEnvironmentVariable(
            UpdateText.HandoffThemeVariable,
            ViewModel.IsDarkTheme ? ApplicationConstants.DarkThemeArgument : ApplicationConstants.LightThemeArgument);
        _updateHandoffPending = true;
        IsEnabled = false;
        return true;
    });

    /// <summary>
    /// Closes the authorized window after successful handoff or restores editing after failure.
    /// </summary>
    internal void FinishUpdateHandoff(bool readyToExit)
    {
        if (!_updateHandoffPending)
        {
            return;
        }

        _updateHandoffPending = false;
        Environment.SetEnvironmentVariable(UpdateText.HandoffThemeVariable, null);
        if (readyToExit)
        {
            Closing -= Window_Closing;
            Close();
        }
        else
        {
            IsEnabled = true;
        }
    }

    private MainWindowViewModel ViewModel =>
        _viewModel ?? throw new InvalidOperationException(AppText.ViewModelNotAttached);

    private async Task InitializePreviewAsync()
    {
        try
        {
            var environment = await CreateWebView2EnvironmentAsync();
            await PreviewBrowser.EnsureCoreWebView2Async(environment);
        }
        catch (Exception exception)
        {
            ViewModel.ReportPreviewFailure(exception);
            return;
        }

        PreviewBrowser.CoreWebView2.Settings.AreDevToolsEnabled = false;
        PreviewBrowser.CoreWebView2.NavigationStarting += Preview_NavigationStarting;
        PreviewBrowser.CoreWebView2.DOMContentLoaded += Preview_DOMContentLoaded;
        PreviewBrowser.CoreWebView2.NavigationCompleted += Preview_NavigationCompleted;
        PreviewBrowser.CoreWebView2.NewWindowRequested += Preview_NewWindowRequested;
        PreviewBrowser.CoreWebView2.WebMessageReceived += Preview_WebMessageReceived;
        PreviewBrowser.PreviewKeyDown += Preview_PreviewKeyDown;
        ViewModel.InitializePreview();
        FocusPreview();
    }

    private static Task<CoreWebView2Environment> CreateWebView2EnvironmentAsync()
    {
        var userDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            SettingsConstants.PublisherFolderName,
            SettingsConstants.ApplicationFolderName,
            WebView2Constants.UserDataFolderName);

        Directory.CreateDirectory(userDataFolder);
        return CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder);
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(MainWindowViewModel.PreviewHtml):
                NavigatePreview(ViewModel.PreviewHtml);
                break;

            case nameof(MainWindowViewModel.IsDarkTheme):
                ApplyTheme(ThemePalette.Select(ViewModel.IsDarkTheme));
                break;
        }
    }

    private async void NavigatePreview(string html)
    {
        if (PreviewBrowser.CoreWebView2 is null)
        {
            return;
        }

        var revision = ViewModel.PreviewRevision;
        var scrollKey = ViewModel.PreviewScrollKey;
        var restoreScroll = _hasPreviewScrollOffset
            && string.Equals(
                scrollKey,
                _previewScrollKey,
                StringComparison.Ordinal);
        if (!string.Equals(
                scrollKey,
                _previewScrollKey,
                StringComparison.Ordinal))
        {
            _previewScrollKey = scrollKey;
            _previewScrollOffset = default;
            _hasPreviewScrollOffset = false;
        }

        var scrollOffset = default(Point);
        if (restoreScroll)
        {
            scrollOffset = await CapturePreviewScrollAsync();
            if (revision != ViewModel.PreviewRevision
                || !string.Equals(
                    html,
                    ViewModel.PreviewHtml,
                    StringComparison.Ordinal))
            {
                return;
            }
        }

        _previewScrollOffset = scrollOffset;
        _hasPreviewScrollOffset = true;
        ConfigurePreviewResourceMapping(ViewModel.PreviewResourceRoot);
        _previewReady?.TrySetResult(false);
        _previewReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _previewNavigationId = null;
        _pendingInternalNavigations++;
        PreviewBrowser.NavigateToString(html);
    }

    /// <summary>Reads the current preview scroll offset before a re-render replaces the document.</summary>
    private async Task<Point> CapturePreviewScrollAsync()
    {
        try
        {
            var result = await PreviewBrowser.ExecuteScriptAsync(
                "JSON.stringify([window.scrollX||0,window.scrollY||0])");
            var serialized = JsonSerializer.Deserialize<string>(result);
            var values = serialized is null
                ? null
                : JsonSerializer.Deserialize<double[]>(serialized);
            return values is { Length: 2 }
                ? new Point(values[0], values[1])
                : default;
        }
        catch (Exception)
        {
            return default;
        }
    }

    /// <summary>
    /// Maps the current document volume to an isolated virtual host so that HTML
    /// supplied through <c>NavigateToString</c> can load its local resources.
    /// </summary>
    /// <param name="resourceRoot">The root directory containing the current document.</param>
    private void ConfigurePreviewResourceMapping(string? resourceRoot)
    {
        if (string.IsNullOrEmpty(resourceRoot))
        {
            if (_mappedPreviewResourceRoot is not null)
            {
                PreviewBrowser.CoreWebView2!.ClearVirtualHostNameToFolderMapping(
                    WebView2Constants.PreviewVirtualHostName);
                _mappedPreviewResourceRoot = null;
            }

            return;
        }

        if (string.Equals(
                resourceRoot,
                _mappedPreviewResourceRoot,
            StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        PreviewBrowser.CoreWebView2!.SetVirtualHostNameToFolderMapping(
            WebView2Constants.PreviewVirtualHostName,
            resourceRoot,
            CoreWebView2HostResourceAccessKind.DenyCors);
        _mappedPreviewResourceRoot = resourceRoot;
    }

    private async Task SynchronizeHtmlPreviewAsync()
    {
        var preview = PreviewBrowser.CoreWebView2;
        var source = MarkdownEditor.Text;
        var line = MarkdownTextSynchronizer.GetLineRange(source, MarkdownEditor.CaretIndex);
        if (preview is null || line.Start == line.End)
        {
            ViewModel.StatusText = AppText.HtmlSynchronizationNotFoundStatus;
            return;
        }

        try
        {
            ViewModel.RefreshPreviewForSynchronization();
            var revision = ViewModel.PreviewRevision;
            var ready = _previewReady?.Task;
            HtmlTab.SetCurrentValue(System.Windows.Controls.TabItem.IsSelectedProperty, true);
            UpdateLayout();

            if (ready is null || !await ready.WaitAsync(TimeSpan.FromSeconds(5))
                || !HtmlTab.IsSelected || ViewModel.PreviewRevision != revision
                || ViewModel.PreviewSource != source || MarkdownEditor.Text != source)
            {
                ViewModel.StatusText = AppText.HtmlSynchronizationNotFoundStatus;
                return;
            }

            var result = await preview.ExecuteScriptAsync(
                $"window.mdreadSync?.highlightLine({revision}, {line.Start}, {line.End}) ?? false");
            ViewModel.StatusText = JsonSerializer.Deserialize<bool>(result)
                ? AppText.HtmlSynchronizedStatus
                : AppText.HtmlSynchronizationNotFoundStatus;
        }
        catch (Exception)
        {
            ViewModel.StatusText = AppText.HtmlSynchronizationNotFoundStatus;
        }
    }

    private async Task SynchronizeMarkdownEditorAsync()
    {
        var preview = PreviewBrowser.CoreWebView2;
        var source = MarkdownEditor.Text;
        var revision = ViewModel.PreviewRevision;
        if (preview is null || _previewReady?.Task is not { IsCompletedSuccessfully: true, Result: true }
            || ViewModel.PreviewSource != source)
        {
            ViewModel.StatusText = AppText.PreviewSelectionUnavailableStatus;
            return;
        }

        try
        {
            var result = await preview.ExecuteScriptAsync(
                $"window.mdreadSync?.readSelection({revision}) ?? null");
            var range = JsonSerializer.Deserialize<MarkdownSourceRange?>(result);
            if (!HtmlTab.IsSelected || ViewModel.PreviewRevision != revision
                || MarkdownEditor.Text != source)
            {
                ViewModel.StatusText = AppText.PreviewSelectionUnavailableStatus;
                return;
            }

            if (range is not { } match || match.Start < 0 || match.End <= match.Start
                || match.End > source.Length)
            {
                ViewModel.StatusText = AppText.MarkdownSynchronizationNotFoundStatus;
                return;
            }

            MarkdownTab.SetCurrentValue(System.Windows.Controls.TabItem.IsSelectedProperty, true);
            UpdateLayout();
            MarkdownEditor.Focus();
            MarkdownEditor.Select(match.Start, 0);
            ScrollMarkdownTo(match.Start);

            _markdownHighlight?.Remove();
            _markdownHighlight = MarkdownRangeHighlight.Show(
                MarkdownEditor,
                match,
                TimeSpan.FromMilliseconds(PreviewSynchronization.HighlightDurationMilliseconds));
            ViewModel.StatusText = AppText.MarkdownSynchronizedStatus;
        }
        catch (Exception)
        {
            ViewModel.StatusText = AppText.MarkdownSynchronizationNotFoundStatus;
        }
    }

    /// <summary>Brings a character into view, including in an unwrapped line.</summary>
    private void ScrollMarkdownTo(int index)
    {
        var line = MarkdownEditor.GetLineIndexFromCharacterIndex(index);
        if (line < 0)
        {
            return;
        }

        MarkdownEditor.ScrollToLine(line);
        MarkdownEditor.UpdateLayout();
        var bounds = MarkdownEditor.GetRectFromCharacterIndex(index);
        if (!bounds.IsEmpty && (bounds.X < 0 || bounds.X >= MarkdownEditor.ViewportWidth))
        {
            MarkdownEditor.ScrollToHorizontalOffset(
                Math.Max(0, MarkdownEditor.HorizontalOffset + bounds.X - MarkdownEditor.ViewportWidth / 3));
        }
    }

    private void ApplyTheme(ThemePalette palette)
    {
        SetBrush(ThemeResourceKeys.WindowBackground, palette.WindowBackground);
        SetBrush(ThemeResourceKeys.EditorBackground, palette.EditorBackground);
        SetBrush(ThemeResourceKeys.EditorForeground, palette.EditorForeground);
        SetBrush(ThemeResourceKeys.MenuBackground, palette.ChromeBackground);
        SetBrush(ThemeResourceKeys.MenuForeground, palette.ChromeForeground);
        SetBrush(ThemeResourceKeys.MenuHover, palette.ChromeHover);
        SetBrush(ThemeResourceKeys.SelectedTabBackground, palette.PrimaryButtonBackground);
        SetBrush(ThemeResourceKeys.MenuBorder, palette.ChromeBorder);
        SetBrush(ThemeResourceKeys.DisabledForeground, palette.DisabledForeground);
        SetBrush(ThemeResourceKeys.ScrollTrack, palette.ScrollTrack);
        SetBrush(ThemeResourceKeys.ScrollThumb, palette.ScrollThumb);
        SetBrush(ThemeResourceKeys.ScrollThumbHover, palette.ScrollThumbHover);
        // The default ScrollViewer template paints the corner between its two
        // scrollbars with SystemColors.ControlBrushKey.
        MarkdownEditor.Resources[SystemColors.ControlBrushKey] =
            ThemeBrushFactory.Create(palette.ScrollTrack);
        PreviewBrowser.DefaultBackgroundColor =
            System.Drawing.ColorTranslator.FromHtml(palette.WindowBackground);
        ApplyTitleBarTheme(palette == ThemePalette.Dark);
    }

    private void SetBrush(string resourceKey, string color) =>
        Resources[resourceKey] = ThemeBrushFactory.Create(color);

    /// <summary>Restores the window geometry saved during the previous session.</summary>
    private void ApplySavedWindowPlacement()
    {
        if (ViewModel.SavedWindowWidth is { } width
            && double.IsFinite(width)
            && width > 0)
        {
            Width = Math.Max(MinWidth, width);
        }

        if (ViewModel.SavedWindowHeight is { } height
            && double.IsFinite(height)
            && height > 0)
        {
            Height = Math.Max(MinHeight, height);
        }

        if (ViewModel.SavedWindowLeft is { } left
            && ViewModel.SavedWindowTop is { } top
            && double.IsFinite(left)
            && double.IsFinite(top))
        {
            var windowBounds = new Rect(left, top, Width, Height);
            var virtualScreen = new Rect(
                SystemParameters.VirtualScreenLeft,
                SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth,
                SystemParameters.VirtualScreenHeight);
            if (virtualScreen.IntersectsWith(windowBounds))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top = top;
            }
        }

        if (ViewModel.IsSavedWindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    /// <summary>Applies the Windows immersive dark-mode title bar when supported.</summary>
    private void ApplyTitleBarTheme(bool isDarkTheme)
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var enabled = isDarkTheme ? 1 : 0;
        if (DwmSetWindowAttribute(
                handle,
                DwmUseImmersiveDarkMode,
                ref enabled,
                sizeof(int)) != 0)
        {
            DwmSetWindowAttribute(
                handle,
                DwmUseImmersiveDarkModeBefore20H1,
                ref enabled,
                sizeof(int));
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr windowHandle,
        int attribute,
        ref int attributeValue,
        int attributeSize);

    /// <summary>Forwards preview-tab accelerators that must not reach the browser engine.</summary>
    private void Preview_PreviewKeyDown(object sender, KeyEventArgs eventArgs)
    {
        var key = eventArgs.Key == Key.System
            ? eventArgs.SystemKey
            : eventArgs.Key;
        var commandName = (key, Keyboard.Modifiers) switch
        {
            (Key.Escape, ModifierKeys.None) => WebView2Constants.ExitPreviewCommandName,
            (Key.S, ModifierKeys.Control) => WebView2Constants.SaveCommandName,
            (Key.S, ModifierKeys.Control | ModifierKeys.Shift) =>
                WebView2Constants.SaveAsCommandName,
            (Key.O, ModifierKeys.Control) => WebView2Constants.OpenCommandName,
            (Key.N, ModifierKeys.Control) => WebView2Constants.NewCommandName,
            (Key.Left, ModifierKeys.Alt) => WebView2Constants.BackCommandName,
            _ => null
        };

        if (commandName is null)
        {
            return;
        }

        eventArgs.Handled = true;
        ExecutePreviewCommand(commandName);
    }

    /// <summary>Executes a keyboard command posted by the preview page.</summary>
    private void ExecutePreviewCommand(string commandName)
    {
        ICommand? command = commandName switch
        {
            WebView2Constants.ExitPreviewCommandName => ViewModel.ExitPreviewCommand,
            WebView2Constants.SaveCommandName => ViewModel.SaveCommand,
            WebView2Constants.SaveAsCommandName => ViewModel.SaveAsCommand,
            WebView2Constants.OpenCommandName => ViewModel.OpenDocumentCommand,
            WebView2Constants.NewCommandName => ViewModel.NewDocumentCommand,
            WebView2Constants.BackCommandName => ViewModel.GoBackCommand,
            _ => null
        };

        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }

    private void Preview_NavigationStarting(
        object? sender,
        CoreWebView2NavigationStartingEventArgs eventArgs)
    {
        if (TryGetMarkdownPathFromWebTarget(eventArgs.Uri, out var markdownPath))
        {
            eventArgs.Cancel = true;
            Dispatcher.BeginInvoke(() => ViewModel.OpenDroppedFile(markdownPath));
            return;
        }

        // NavigateToString is the only navigation initiated by the application itself.
        if (_pendingInternalNavigations > 0)
        {
            _pendingInternalNavigations--;
            _previewNavigationId = eventArgs.NavigationId;
            return;
        }

        eventArgs.Cancel = true;
    }

    private void Preview_DOMContentLoaded(object? sender, CoreWebView2DOMContentLoadedEventArgs eventArgs)
    {
        if (eventArgs.NavigationId == _previewNavigationId)
        {
            _previewReady?.TrySetResult(true);
            RestorePreviewScroll();
        }
    }

    /// <summary>Restores the preview scroll offset after a re-render.</summary>
    private void RestorePreviewScroll()
    {
        if (!_hasPreviewScrollOffset
            || (_previewScrollOffset.X <= 0 && _previewScrollOffset.Y <= 0))
        {
            return;
        }

        var x = _previewScrollOffset.X.ToString("0.##", CultureInfo.InvariantCulture);
        var y = _previewScrollOffset.Y.ToString("0.##", CultureInfo.InvariantCulture);
        _ = PreviewBrowser.ExecuteScriptAsync(
            $"window.addEventListener('load',function(){{window.scrollTo({x},{y});}},{{once:true}});" +
            $"window.scrollTo({x},{y});");
    }

    private void Preview_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs eventArgs)
    {
        if (eventArgs.NavigationId == _previewNavigationId)
        {
            _previewReady?.TrySetResult(eventArgs.IsSuccess);
        }
    }

    private void Preview_NewWindowRequested(
        object? sender,
        CoreWebView2NewWindowRequestedEventArgs eventArgs)
    {
        eventArgs.Handled = true;
        Dispatcher.BeginInvoke(() => ViewModel.OpenPreviewTarget(eventArgs.Uri));
    }

    private void Preview_WebMessageReceived(
        object? sender,
        CoreWebView2WebMessageReceivedEventArgs eventArgs)
    {
        if (!IsAllowedPreviewMessageSource(eventArgs.Source))
        {
            return;
        }

        string target;
        try
        {
            target = eventArgs.TryGetWebMessageAsString();
        }
        catch (Exception)
        {
            // Ignore malformed or non-string messages from untrusted preview content.
            return;
        }

        if (string.IsNullOrEmpty(target))
        {
            return;
        }

        if (target.StartsWith(
                WebView2Constants.PreviewCommandPrefix,
                StringComparison.Ordinal))
        {
            var commandName = target[WebView2Constants.PreviewCommandPrefix.Length..];
            Dispatcher.BeginInvoke(() => ExecutePreviewCommand(commandName));
            return;
        }

        Dispatcher.BeginInvoke(() => ViewModel.OpenPreviewTarget(target));
    }

    /// <summary>Determines whether a web message originates from the isolated preview document.</summary>
    private static bool IsAllowedPreviewMessageSource(string source)
    {
        if (string.IsNullOrEmpty(source)
            || source.Equals("about:blank", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return Uri.TryCreate(source, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && uri.IsDefaultPort
            && uri.UserInfo.Length == 0
            && uri.Host.Equals(
                WebView2Constants.PreviewVirtualHostName,
                StringComparison.OrdinalIgnoreCase);
    }

    private void ViewModel_CloseRequested(object? sender, EventArgs eventArgs) => Close();

    private void Window_PreviewDragOver(object sender, DragEventArgs eventArgs)
    {
        if (TryGetDroppedMarkdownPath(eventArgs.Data, out _))
        {
            eventArgs.Effects = DragDropEffects.Copy;
            eventArgs.Handled = true;
        }
    }

    private void Window_PreviewDrop(object sender, DragEventArgs eventArgs)
    {
        if (TryGetDroppedMarkdownPath(eventArgs.Data, out var path))
        {
            ViewModel.OpenDroppedFile(path);
            eventArgs.Handled = true;
            return;
        }

        if (eventArgs.Data.GetDataPresent(DataFormats.FileDrop)
            && eventArgs.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths)
        {
            ViewModel.OpenDroppedFile(paths[0]);
        }
    }

    private void Window_Closing(object? sender, CancelEventArgs eventArgs)
    {
        if (_updateHandoffPending || (_viewModel is not null && !_viewModel.CanClose()))
        {
            eventArgs.Cancel = true;
            return;
        }

        if (_viewModel is not null)
        {
            var bounds = WindowState == WindowState.Normal
                ? new Rect(Left, Top, Width, Height)
                : RestoreBounds;
            _viewModel.SaveWindowBounds(
                bounds.Width,
                bounds.Height,
                bounds.Left,
                bounds.Top,
                WindowState == WindowState.Maximized);
        }
    }

    /// <summary>
    /// Gets the first supported Markdown file supplied through the standard shell file-drop format.
    /// </summary>
    /// <param name="data">The data supplied by the drag-and-drop source.</param>
    /// <param name="path">The selected Markdown path, when available.</param>
    /// <returns><see langword="true"/> when a supported Markdown file was dropped.</returns>
    private static bool TryGetDroppedMarkdownPath(IDataObject data, out string path)
    {
        path = string.Empty;
        if (!data.GetDataPresent(DataFormats.FileDrop) ||
            data.GetData(DataFormats.FileDrop) is not string[] paths)
        {
            return false;
        }

        var markdownPath = paths.FirstOrDefault(DocumentConstants.IsMarkdownFilePath);
        if (markdownPath is null)
        {
            return false;
        }

        path = markdownPath;
        return true;
    }

    /// <summary>
    /// Resolves a Markdown file URI produced by WebView2's native drop handling.
    /// </summary>
    /// <param name="target">The WebView2 navigation target.</param>
    /// <param name="path">The local Markdown path, when available.</param>
    /// <returns><see langword="true"/> when the target is a local Markdown file.</returns>
    private static bool TryGetMarkdownPathFromWebTarget(
        string target,
        out string path)
    {
        path = string.Empty;
        if (!Uri.TryCreate(target, UriKind.Absolute, out var uri) ||
            !uri.IsFile ||
            !DocumentConstants.IsMarkdownFilePath(uri.LocalPath))
        {
            return false;
        }

        path = uri.LocalPath;
        return true;
    }
}
