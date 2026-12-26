namespace SlinkyNotes.Core;

/// <summary>
/// Bundle of the cross-platform state services used by the Avalonia app and by
/// the headless tests. Each instance is isolated to one <see cref="AppPaths"/>.
/// </summary>
public sealed class AppServices
{
    public AppPaths Paths { get; }
    public SettingsStore Settings { get; }
    public RecentFilesStore RecentFiles { get; }
    public RecoveryStore Recovery { get; }
    public SessionStore Session { get; }

    private static readonly Lazy<AppServices> DefaultLazy = new(() => new AppServices(AppPaths.Default));
    public static AppServices Default => DefaultLazy.Value;

    public AppServices(AppPaths paths)
    {
        Paths = paths ?? throw new ArgumentNullException(nameof(paths));
        Settings = new SettingsStore(paths);
        RecentFiles = new RecentFilesStore(paths);
        Recovery = new RecoveryStore(paths);
        Session = new SessionStore(paths);
    }

    public AppServices(string dataDirectory, string? configDirectory = null)
        : this(new AppPaths(dataDirectory, configDirectory))
    {
    }
}
