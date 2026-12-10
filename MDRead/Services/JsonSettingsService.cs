using MDRead.Constants;
using MDRead.Models;
using System.IO;
using System.Text;
using System.Text.Json;

namespace MDRead.Services;

/// <summary>
/// Persists user settings as JSON under the local application-data directory.
/// </summary>
internal sealed class JsonSettingsService : ISettingsService
{
    private readonly string _settingsPath;

    /// <summary>
    /// Initializes a new instance that uses the standard local application-data path.
    /// </summary>
    public JsonSettingsService()
        : this(BuildDefaultSettingsPath())
    {
    }

    /// <summary>
    /// Initializes a new instance that uses an explicit settings path.
    /// </summary>
    /// <param name="settingsPath">The JSON settings file path.</param>
    internal JsonSettingsService(string settingsPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsPath);
        _settingsPath = settingsPath;
    }

    private static string BuildDefaultSettingsPath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            SettingsConstants.PublisherFolderName,
            SettingsConstants.ApplicationFolderName,
            SettingsConstants.FileName);

    /// <inheritdoc />
    public UserSettings Load()
    {
        try
        {
            var json = File.ReadAllText(_settingsPath);
            var settings = JsonSerializer.Deserialize<UserSettings>(json)
                ?? new UserSettings();

            Normalize(settings);

            if (ContainsLegacyEditModePreference(json))
            {
                Save(settings);
            }

            return settings;
        }
        catch (IOException)
        {
            return new UserSettings();
        }
        catch (UnauthorizedAccessException)
        {
            return new UserSettings();
        }
        catch (JsonException)
        {
            return new UserSettings();
        }
        catch (NotSupportedException)
        {
            return new UserSettings();
        }
        catch (ArgumentException)
        {
            return new UserSettings();
        }
    }

    /// <inheritdoc />
    public void Save(UserSettings settings)
    {
        var temporaryPath = _settingsPath + ".tmp";
        try
        {
            var directory = Path.GetDirectoryName(_settingsPath)!;
            Directory.CreateDirectory(directory);
            File.WriteAllText(
                temporaryPath,
                JsonSerializer.Serialize(settings),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, _settingsPath, overwrite: true);
        }
        catch (IOException)
        {
            // Settings persistence must never interrupt the editing workflow.
        }
        catch (UnauthorizedAccessException)
        {
            // Settings persistence must never interrupt the editing workflow.
        }
        catch (NotSupportedException)
        {
            // Settings persistence must never interrupt the editing workflow.
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// Restores defaults for values that deserialization can leave unset or invalid.
    /// </summary>
    /// <param name="settings">The settings to normalize.</param>
    private static void Normalize(UserSettings settings)
    {
        settings.RecentFiles = (settings.RecentFiles ?? [])
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .ToList();
    }

    /// <summary>
    /// Determines whether a settings file still contains the retired Edit mode preference.
    /// </summary>
    /// <param name="json">The settings document to inspect.</param>
    /// <returns><see langword="true"/> when the retired preference is present.</returns>
    private static bool ContainsLegacyEditModePreference(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("EditMode", out _);
    }
}
