using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MDRead.Constants;
using MDRead.Services;
using OD.GitHubUpdater;
using System.Diagnostics.CodeAnalysis;

namespace MDRead.ViewModels;

/// <summary>
/// Coordinates release checks, user consent, and installation.
/// </summary>
internal sealed partial class UpdateViewModel(
    GitHubUpdater updater,
    IDialogService dialogs,
    Func<bool> prepareToClose,
    Action<bool> finishHandoff) : ObservableObject
{
    [ObservableProperty]
    private string _statusText = string.Empty;

    /// <summary>
    /// Checks for an update using the scheduled interval at startup or on demand from Help.
    /// </summary>
    [UnconditionalSuppressMessage("SingleFile", "IL3000",
        Justification = "The empty assembly location identifies a bundled executable.")]
    [RelayCommand]
    private async Task CheckForUpdatesAsync(bool? automatic, CancellationToken cancellationToken)
    {
        var manual = automatic != true;
        var published = string.IsNullOrEmpty(typeof(Program).Assembly.Location);
        if (!manual && !published)
        {
            return;
        }

        try
        {
            if (manual)
            {
                StatusText = UpdateText.Checking;
            }

            var check = await updater.CheckAsync(force: manual, cancellationToken: cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (check.Status == CheckStatus.UpdateAvailable && check.Update is { } update)
            {
                var version = update.RemoteVersion.ToString(update.RemoteVersion.Revision == 0 ? 3 : 4);
                if (!published)
                {
                    dialogs.ShowMessage(UpdateText.PublishedBuildRequired, UpdateText.Title);
                }
                else if (dialogs.ConfirmUpdate(string.Format(UpdateText.AvailableFormat, version)))
                {
                    await InstallAsync(update, cancellationToken);
                }
            }
            else if (manual && check.Status == CheckStatus.UpToDate)
            {
                dialogs.ShowMessage(UpdateText.UpToDate, UpdateText.Title);
            }
            else if (manual && check.Status == CheckStatus.Failed)
            {
                dialogs.ShowMessage(
                    string.Format(UpdateText.CheckFailedFormat, check.Diagnostic?.Message),
                    UpdateText.Title);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (manual)
            {
                dialogs.ShowMessage(
                    string.Format(UpdateText.CheckFailedFormat, exception.Message),
                    UpdateText.Title);
            }
        }
        finally
        {
            StatusText = string.Empty;
        }
    }

    /// <summary>
    /// Installs the verified update and exits once the auxiliary process is ready.
    /// </summary>
    private async Task InstallAsync(UpdateInfo update, CancellationToken cancellationToken)
    {
        StatusText = UpdateText.Downloading;
        var readyToExit = false;
        InstallResult result;
        try
        {
            result = await updater.InstallAsync(update, prepareToClose, cancellationToken: cancellationToken);
            readyToExit = result.Status == InstallStatus.ReadyToExit;
        }
        finally
        {
            finishHandoff(readyToExit);
        }

        if (result.Status == InstallStatus.Failed && !cancellationToken.IsCancellationRequested)
        {
            dialogs.ShowMessage(
                string.Format(UpdateText.InstallFailedFormat, result.Diagnostic?.Message),
                UpdateText.Title);
        }
    }
}
