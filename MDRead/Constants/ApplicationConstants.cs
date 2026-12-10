namespace MDRead.Constants;

/// <summary>
/// Provides application-wide behavioral constants.
/// </summary>
internal static class ApplicationConstants
{
    /// <summary>Gets the delay before regenerating the preview after an edit.</summary>
    public const int PreviewRenderDelayMilliseconds = 300;

    /// <summary>Gets the maximum number of recent files retained in settings.</summary>
    public const int MaximumRecentFiles = 10;

    /// <summary>Gets the light-theme command-line argument.</summary>
    public const string LightThemeArgument = "--light";

    /// <summary>Gets the dark-theme command-line argument.</summary>
    public const string DarkThemeArgument = "--dark";

    /// <summary>Gets the prefix used by command-line options.</summary>
    public const string CommandLineOptionPrefix = "--";

    /// <summary>Gets the version of the running application.</summary>
    public static string Version => typeof(ApplicationConstants)
        .Assembly
        .GetName()
        .Version?
        .ToString(fieldCount: 3) ?? "Unknown";

    /// <summary>Gets the version of the Markdig assembly used for Markdown processing.</summary>
    public static string MarkdigVersion => typeof(Markdig.Markdown)
        .Assembly
        .GetName()
        .Version?
        .ToString(fieldCount: 3) ?? "Unknown";
}

/// <summary>
/// Provides constants used to locate the application settings file.
/// </summary>
internal static class SettingsConstants
{
    /// <summary>Gets the publisher folder stored under local application data.</summary>
    public const string PublisherFolderName = "Olivier Dahan";

    /// <summary>Gets the application settings folder name.</summary>
    public const string ApplicationFolderName = "MDRead";

    /// <summary>Gets the settings file name.</summary>
    public const string FileName = "settings.json";
}

/// <summary>
/// Provides values used by the WebView2 preview engine.
/// </summary>
internal static class WebView2Constants
{
    /// <summary>Gets the WebView2 user data folder name.</summary>
    public const string UserDataFolderName = "WebView2";

    /// <summary>Gets the virtual HTTPS host used to serve Markdown resources from disk.</summary>
    public const string PreviewVirtualHostName = "mdread-preview.invalid";

    /// <summary>Gets the base address of the virtual host used by the preview.</summary>
    public const string PreviewVirtualHostAddress =
        "https://" + PreviewVirtualHostName + "/";

    /// <summary>Gets the prefix identifying a keyboard command posted by the preview.</summary>
    public const string PreviewCommandPrefix = "mdread-command:";

    /// <summary>Gets the preview command that closes the document preview tab.</summary>
    public const string ExitPreviewCommandName = "exit";

    /// <summary>Gets the preview command that saves the document.</summary>
    public const string SaveCommandName = "save";

    /// <summary>Gets the preview command that saves the document to a new path.</summary>
    public const string SaveAsCommandName = "save-as";

    /// <summary>Gets the preview command that opens a document.</summary>
    public const string OpenCommandName = "open";

    /// <summary>Gets the preview command that creates a document.</summary>
    public const string NewCommandName = "new";

    /// <summary>Gets the preview command that returns to the previous document.</summary>
    public const string BackCommandName = "back";

    /// <summary>Gets the official Microsoft download page for WebView2.</summary>
    public const string DownloadUrl = "https://developer.microsoft.com/microsoft-edge/webview2/consumer/";
}

/// <summary>
/// Provides URI and file-system values used by preview-link validation.
/// </summary>
internal static class SecurityConstants
{
    /// <summary>Gets extensions that cannot be launched from the preview.</summary>
    public static readonly IReadOnlySet<string> DangerousFileExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".application",
            ".appref-ms",
            ".bat",
            ".chm",
            ".cmd",
            ".com",
            ".cpl",
            ".exe",
            ".gadget",
            ".hta",
            ".inf",
            ".ins",
            ".isp",
            ".isu",
            ".jar",
            ".job",
            ".js",
            ".jse",
            ".lnk",
            ".msc",
            ".msh",
            ".msh1",
            ".msh2",
            ".mshxml",
            ".msi",
            ".pif",
            ".ps1",
            ".psm1",
            ".reg",
            ".scf",
            ".scr",
            ".sct",
            ".settingcontent-ms",
            ".shb",
            ".shs",
            ".sys",
            ".url",
            ".vb",
            ".vbe",
            ".vbs",
            ".ws",
            ".wsf",
            ".wsh",
            ".xbap"
        };

    /// <summary>
    /// Determines whether a file URI points to a remote host or network share.
    /// </summary>
    /// <param name="uri">The file URI to inspect.</param>
    /// <returns><see langword="true"/> when the target is remote.</returns>
    public static bool IsRemoteFileUri(Uri uri) =>
        uri.IsFile
        && (uri.Host.Length > 0
            || uri.LocalPath.StartsWith("//", StringComparison.Ordinal)
            || uri.LocalPath.StartsWith(@"\\", StringComparison.Ordinal));
}
