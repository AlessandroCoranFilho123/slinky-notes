using System;
using System.IO;
using SlinkyNotes.Core;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// AppPaths é a raiz de todo estado do app (recovery, sessão, recentes, settings):
/// um caminho errado aqui esconde ou destrói dados do usuário.
/// </summary>
public sealed class AppPathsTests
{
    [Fact]
    public void Constructor_NormalizesAndDefaultsConfigToData()
    {
        var paths = new AppPaths("relative/dir");

        Assert.Equal(Path.GetFullPath("relative/dir"), paths.DataDirectory);
        Assert.Equal(paths.DataDirectory, paths.ConfigDirectory);
    }

    [Fact]
    public void Constructor_RejectsBlank()
    {
        Assert.ThrowsAny<ArgumentException>(() => new AppPaths("   "));
    }

    [Fact]
    public void DerivedDirectories_LiveUnderTheDataDirectory()
    {
        var paths = new AppPaths(Path.Combine(Path.GetTempPath(), "app-paths-test"));

        Assert.Equal(Path.Combine(paths.DataDirectory, "Recovery"), paths.RecoveryDirectory);
        Assert.Equal(Path.Combine(paths.DataDirectory, "Pending"), paths.PendingDirectory);
    }

    [Fact]
    public void EnsureDirectories_IsIdempotentAndCreatesBothRoots()
    {
        var root = Path.Combine(Path.GetTempPath(), $"slinkynotes-apppaths-{Guid.NewGuid():N}");
        var paths = new AppPaths(Path.Combine(root, "data"), Path.Combine(root, "config"));

        paths.EnsureDirectories();
        paths.EnsureDirectories();

        Assert.True(Directory.Exists(paths.DataDirectory));
        Assert.True(Directory.Exists(paths.ConfigDirectory));
        Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void CreateDefault_FollowsThePlatformConvention()
    {
        var paths = AppPaths.CreateDefault();

        if (OperatingSystem.IsWindows())
        {
            // Convenção Slinky: %APPDATA%\SlinkyNotes (data e config juntos).
            Assert.Equal(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SlinkyNotes"),
                paths.DataDirectory);
            Assert.Equal(paths.DataDirectory, paths.ConfigDirectory);
        }
        else
        {
            // XDG base dir: estado em XDG_DATA_HOME (ou ~/.local/share), config em
            // XDG_CONFIG_HOME (ou ~/.config).
            var xdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            var expectedData = string.IsNullOrWhiteSpace(xdgData)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "SlinkyNotes")
                : Path.Combine(xdgData, "SlinkyNotes");
            Assert.Equal(expectedData, paths.DataDirectory);
        }
    }
}