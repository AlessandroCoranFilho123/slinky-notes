using System;

namespace SlinkyNotes.Core;

/// <summary>
/// Cross-platform locations for Slinky Notes state. Windows follows the Slinky
/// naming convention (%APPDATA%\SlinkyNotes); Linux follows the XDG base
/// directory spec (state under XDG_DATA_HOME, configuration under
/// XDG_CONFIG_HOME). Tests construct isolated instances with temporary folders.
/// </summary>
public sealed class AppPaths
{
    public string DataDirectory { get; }
    public string ConfigDirectory { get; }

    public string RecoveryDirectory => Path.Combine(DataDirectory, "Recovery");
    public string PendingDirectory => Path.Combine(DataDirectory, "Pending");

    public AppPaths(string dataDirectory, string? configDirectory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        DataDirectory = Path.GetFullPath(dataDirectory);
        ConfigDirectory = Path.GetFullPath(configDirectory ?? dataDirectory);
    }

    private static readonly Lazy<AppPaths> DefaultLazy = new(CreateDefault);
    public static AppPaths Default => DefaultLazy.Value;

    public static AppPaths CreateDefault()
    {
        if (OperatingSystem.IsWindows())
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(appData))
            {
                var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                appData = Path.Combine(profile, "AppData", "Roaming");
            }

            var root = Path.Combine(appData, "SlinkyNotes");
            return new AppPaths(root, root);
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(home))
        {
            home = Environment.GetEnvironmentVariable("HOME") ?? ".";
        }

        var xdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (string.IsNullOrWhiteSpace(xdgData))
        {
            xdgData = Path.Combine(home, ".local", "share");
        }

        var xdgConfig = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (string.IsNullOrWhiteSpace(xdgConfig))
        {
            xdgConfig = Path.Combine(home, ".config");
        }

        return new AppPaths(
            Path.Combine(xdgData, "SlinkyNotes"),
            Path.Combine(xdgConfig, "SlinkyNotes"));
    }

    public void EnsureDataDirectory() => Directory.CreateDirectory(DataDirectory);
    public void EnsureConfigDirectory() => Directory.CreateDirectory(ConfigDirectory);

    public void EnsureDirectories()
    {
        EnsureDataDirectory();
        EnsureConfigDirectory();
    }
}
