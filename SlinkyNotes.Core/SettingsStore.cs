using System;
using System.Text;
using System.Text.Json;
using SlinkyNotes.Services;

namespace SlinkyNotes.Core;

/// <summary>
/// Small JSON settings file in the configuration directory. The theme name is
/// stored as the enum name (same representation used by ThemeSync), so a
/// second window/process can re-read it when activated.
/// </summary>
public sealed class SettingsStore
{
    private sealed class SettingsFile
    {
        public string? Theme { get; set; }
    }

    private readonly AppPaths paths;
    private readonly IFileIo io;
    private readonly object gate = new();
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public SettingsStore(AppPaths paths)
        : this(paths, new SystemFileIo())
    {
    }

    internal SettingsStore(AppPaths paths, IFileIo io)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.io = io ?? throw new ArgumentNullException(nameof(io));
    }

    public string SettingsFilePath => Path.Combine(paths.ConfigDirectory, "settings.json");

    public string? ReadStoredThemeName()
    {
        lock (gate)
        {
            return ReadFile()?.Theme;
        }
    }

    public AppTheme LoadTheme()
    {
        var stored = ReadStoredThemeName();
        return Enum.TryParse<AppTheme>(stored, ignoreCase: false, out var theme)
            ? theme
            : AppTheme.LightDefault;
    }

    public void SaveTheme(AppTheme theme)
    {
        lock (gate)
        {
            try
            {
                paths.EnsureConfigDirectory();
                var existing = ReadFile() ?? new SettingsFile();
                existing.Theme = theme.ToString();
                var json = JsonSerializer.Serialize(existing, JsonOptions);
                var temporary = SettingsFilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    io.WriteAllText(temporary, json, Utf8NoBom);
                    io.Move(temporary, SettingsFilePath);
                }
                finally
                {
                    try
                    {
                        if (File.Exists(temporary))
                        {
                            File.Delete(temporary);
                        }
                    }
                    catch
                    {
                        // best-effort cleanup
                    }
                }
            }
            catch
            {
                // Settings are best-effort; a failed write must never block the app.
            }
        }
    }

    private SettingsFile? ReadFile()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                return null;
            }

            var json = File.ReadAllText(SettingsFilePath, Encoding.UTF8);
            return JsonSerializer.Deserialize<SettingsFile>(json);
        }
        catch
        {
            return null;
        }
    }
}
