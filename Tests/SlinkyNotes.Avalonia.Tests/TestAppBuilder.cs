using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;

[assembly: AvaloniaTestApplication(typeof(SlinkyNotes.Avalonia.Tests.TestAppBuilder))]

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>
/// App builder used by Avalonia.Headless.XUnit to initialize the real application
/// (styles, control themes and resources) on the headless platform.
/// </summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
