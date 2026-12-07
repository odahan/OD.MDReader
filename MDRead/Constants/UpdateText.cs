namespace MDRead.Constants;

/// <summary>
/// Contains the update menu, status, and dialog text.
/// </summary>
internal static class UpdateText
{
    public const string MenuItem = "Check for Updates…";
    public const string Title = "MDRead Updates";
    public const string Checking = "Checking for updates…";
    public const string Downloading = "Downloading and verifying the update…";
    public const string UpToDate = "You are running the latest available version of MDRead.";
    public const string AvailableFormat =
        "MDRead {0} is available. Update now to download it and restart MDRead.";
    public const string CheckFailedFormat = "Could not check for updates.\n\n{0}";
    public const string InstallFailedFormat = "Could not install the update.\n\n{0}";
    public const string PublishedBuildRequired =
        "To install this update, run the standalone MDRead.exe from GitHub Releases.";
    public const string UpdateButton = "Update";
    public const string LaterButton = "Later";

    /// <summary>
    /// Identifies the active theme in the auxiliary process if applying the update fails.
    /// </summary>
    public const string HandoffThemeVariable = "MDREAD_UPDATE_THEME";
}
