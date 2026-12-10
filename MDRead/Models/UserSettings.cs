namespace MDRead.Models;

/// <summary>
/// Represents the user preferences persisted between application sessions.
/// </summary>
internal sealed class UserSettings
{
    /// <summary>Gets or sets the last directory used by a file picker.</summary>
    public string? LastDirectory { get; set; }

    /// <summary>Gets or sets the most recently opened document paths.</summary>
    public List<string> RecentFiles { get; set; } = [];

    /// <summary>Gets or sets whether the dark theme is enabled.</summary>
    public bool IsDark { get; set; } = true;

    /// <summary>Gets or sets whether the application should start in word wrap mode.</summary>
    public bool IsWordWrapEnabled { get; set; } = true;

    /// <summary>Gets or sets whether the last document is reopened at startup.</summary>
    public bool ReopenLastDocument { get; set; }

    /// <summary>Gets or sets the saved window width.</summary>
    public double? WindowWidth { get; set; }

    /// <summary>Gets or sets the saved window height.</summary>
    public double? WindowHeight { get; set; }

    /// <summary>Gets or sets the saved window left position.</summary>
    public double? WindowLeft { get; set; }

    /// <summary>Gets or sets the saved window top position.</summary>
    public double? WindowTop { get; set; }

    /// <summary>Gets or sets whether the window was maximized when it last closed.</summary>
    public bool IsWindowMaximized { get; set; }
}
