using MDRead.Constants;
using MDRead.Services;
using OD.GitHubUpdater;

namespace MDRead;

/// <summary>
/// Routes the updater's auxiliary invocation before WPF starts the application.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Runs either the update handoff or the normal WPF application.
    /// </summary>
    [STAThread]
    public static int Main(string[] args)
    {
        if (!GitHubUpdater.TryHandleUpdateMode(args, null))
        {
            var app = new App();
            app.InitializeComponent();
            return app.Run();
        }

        var diagnostic = GitHubUpdater.ApplyUpdateModeAsync(showFailureMessage: false)
            .GetAwaiter().GetResult();
        if (diagnostic is null)
        {
            return 0;
        }

        var isDark = Environment.GetEnvironmentVariable(UpdateText.HandoffThemeVariable) switch
        {
            ApplicationConstants.LightThemeArgument => false,
            ApplicationConstants.DarkThemeArgument => true,
            _ => new JsonSettingsService().Load().IsDark
        };
        ThemedDialog.Show(null, diagnostic.Message, UpdateText.Title, DialogButtonSet.Ok, isDark);
        return 1;
    }
}
