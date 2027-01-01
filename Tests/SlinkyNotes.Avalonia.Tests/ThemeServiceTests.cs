using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using SlinkyNotes.Core;
using SlinkyNotes.Services;

namespace SlinkyNotes.Avalonia.Tests;

public sealed class ThemeServiceTests : IDisposable
{
    private readonly string directory;
    private readonly ThemeService previousInstance;
    private readonly AppTheme original;

    public ThemeServiceTests()
    {
        // Rule 6: the suite never touches the user's settings.json. Isolated
        // instance in a temporary folder replaces the singleton only during the test.
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-theme-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var isolated = new ThemeService(new AppServices(directory));
        previousInstance = ThemeService.SwapForTests(isolated);
        original = isolated.Current;
    }

    public void Dispose()
    {
        ThemeService.SwapForTests(previousInstance);
        try { Directory.Delete(directory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    private static Color ToColor((byte R, byte G, byte B) rgb)
        => Color.FromArgb(255, rgb.R, rgb.G, rgb.B);

    [AvaloniaFact]
    public void Apply_MutatesStableBrushesInPlaceAndRaisesEvent()
    {
        var service = ThemeService.Instance;
        var target = original == AppTheme.DarkDracula ? AppTheme.LightYellowish : AppTheme.DarkDracula;

        var background = service.Background;
        var foreground = service.Foreground;
        var surface = service.Surface;
        var accent = service.Accent;
        var hover = service.Hover;
        var selection = service.Selection;
        var controlHover = service.ControlHover;
        var raised = 0;
        EventHandler handler = (_, _) => raised++;
        service.ThemeChanged += handler;

        try
        {
            service.Apply(target);

            Assert.Equal(1, raised);
            Assert.Equal(target, service.Current);
            Assert.Same(background, service.Background);
            Assert.Same(foreground, service.Foreground);
            Assert.Same(surface, service.Surface);
            Assert.Same(accent, service.Accent);
            Assert.Same(hover, service.Hover);
            Assert.Same(selection, service.Selection);
            Assert.Same(controlHover, service.ControlHover);

            // Literal expected (ThemePalette.cs), never derived from production
            // logic: the test cannot call the code it is verifying.
            // The two possible targets fall outside the foreground lift (only
            // darks with peak < 240 are lifted; DarkDracula has peak 248
            // and LightYellowish is light).
            if (target == AppTheme.DarkDracula)
            {
                Assert.Equal(ToColor((0x28, 0x2A, 0x36)), background.Color); // Background
                Assert.Equal(ToColor((0xF8, 0xF8, 0xF2)), foreground.Color); // Foreground
                Assert.Equal(ToColor((0x44, 0x47, 0x5A)), surface.Color); // Surface
                Assert.Equal(ToColor((0xBD, 0x93, 0xF9)), accent.Color); // Accent
                Assert.Equal(ToColor((0x5C, 0x56, 0x7A)), hover.Color); // Hover
                Assert.Equal(ToColor((0x28, 0x2A, 0x36)), selection.Color); // Selection
                Assert.Equal(ToColor((0x8A, 0x84, 0xA8)), controlHover.Color); // ControlHover
            }
            else
            {
                Assert.Equal(ToColor((0xF4, 0xEC, 0xD8)), background.Color); // Background
                Assert.Equal(ToColor((0x4B, 0x36, 0x21)), foreground.Color); // Foreground
                Assert.Equal(ToColor((0xEA, 0xDF, 0xC3)), surface.Color); // Surface
                Assert.Equal(ToColor((0x8A, 0x5A, 0x1E)), accent.Color); // Accent
                Assert.Equal(ToColor((0xF4, 0xEC, 0xD8)), hover.Color); // Hover
                Assert.Equal(ToColor((0xD7, 0xC4, 0xA2)), selection.Color); // Selection
                Assert.Equal(ToColor((0xFE, 0xFB, 0xF2)), controlHover.Color); // ControlHover
            }

            Assert.Equal(ThemePalette.IsDark(target), service.IsDark);
            Assert.Equal(ThemePalette.IsDark(target) ? ThemeVariant.Dark : ThemeVariant.Light, service.Variant);
        }
        finally
        {
            service.ThemeChanged -= handler;
        }
    }

    [AvaloniaFact]
    public void Apply_SameThemeTwice_IsNoOp()
    {
        var service = ThemeService.Instance;
        var raised = 0;
        EventHandler handler = (_, _) => raised++;
        service.ThemeChanged += handler;

        try
        {
            service.Apply(original);

            Assert.Equal(0, raised);
        }
        finally
        {
            service.ThemeChanged -= handler;
        }
    }

    [AvaloniaFact]
    public void Apply_DarkForegroundIsLiftedToPeak240_AndLightIsUntouched()
    {
        var service = ThemeService.Instance;

        try
        {
            service.Apply(AppTheme.DarkDefault);
            Assert.Equal(Color.FromArgb(255, 240, 240, 240), service.Foreground.Color);

            service.Apply(AppTheme.LightDefault);
            Assert.Equal(ToColor(ThemePalette.Foreground(AppTheme.LightDefault)), service.Foreground.Color);
        }
        finally
        {
            service.Apply(original);
        }
    }

    [AvaloniaFact]
    public void ThemeDialog_RadioSelectionAppliesThemeAndVariant_CloseKeepsTheme()
    {
        var service = ThemeService.Instance;
        var target = original == AppTheme.DarkDracula ? AppTheme.LightYellowish : AppTheme.DarkDracula;

        // ThemeWindow (separate window) became ThemeDialog, an in-window modal
        // card: same radio semantics, plus the X close that changes nothing.
        var host = new DialogHost();
        var window = new Window { Content = host, Width = 900, Height = 600 };
        window.Show();
        // Production propagation lives in MainWindow (ThemeService_ThemeChanged
        // sets RequestedThemeVariant); the plain test window must wire it the
        // same way, or the variant assertion below has nothing to observe.
        EventHandler onThemeChanged = (_, _) => window.RequestedThemeVariant = service.Variant;
        service.ThemeChanged += onThemeChanged;
        window.RequestedThemeVariant = service.Variant;
        var dialog = new ThemeDialog();
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        Assert.Equal(original, service.Current);
        switch (original)
        {
            case AppTheme.LightDefault:
                Assert.True(dialog.LightDefaultRadio.IsChecked);
                break;
            case AppTheme.LightYellowish:
                Assert.True(dialog.LightYellowishRadio.IsChecked);
                break;
            case AppTheme.DarkDefault:
                Assert.True(dialog.DarkDefaultRadio.IsChecked);
                break;
            case AppTheme.DarkBluish:
                Assert.True(dialog.DarkBluishRadio.IsChecked);
                break;
            case AppTheme.DarkDracula:
                Assert.True(dialog.DarkDraculaRadio.IsChecked);
                break;
        }

        switch (target)
        {
            case AppTheme.LightYellowish:
                dialog.LightYellowishRadio.IsChecked = true;
                break;
            case AppTheme.DarkDracula:
                dialog.DarkDraculaRadio.IsChecked = true;
                break;
        }

        Assert.Equal(target, service.Current);
        Assert.Equal(service.Variant, window.RequestedThemeVariant);

        dialog.DismissButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TestInput.PumpRounds(5);
        Assert.True(task.IsCompleted);
        Assert.Equal(target, service.Current);
        Assert.False(host.IsOpen);

        service.ThemeChanged -= onThemeChanged;
        window.Close();
    }

    [AvaloniaFact]
    public void AccentButton_FillIsThemePaletteAccent_NotFlatGray()
    {
        // Regression: the HSL variant math used integer division (`1 / 6` == 0),
        // collapsing every HueToRgb branch into `return p` and painting the
        // default button flat gray (#6A6A6A). The fill must be the palette
        // accent as-is, in every theme group.
        var service = ThemeService.Instance;

        try
        {
            service.Apply(AppTheme.DarkDefault);
            Assert.Equal(ToColor(ThemePalette.Accent(AppTheme.DarkDefault)), service.AccentButtonFill.Color);
            Assert.NotEqual(Color.FromArgb(255, 0x6A, 0x6A, 0x6A), service.AccentButtonFill.Color);

            service.Apply(AppTheme.LightDefault);
            Assert.Equal(ToColor(ThemePalette.Accent(AppTheme.LightDefault)), service.AccentButtonFill.Color);
        }
        finally
        {
            service.Apply(original);
        }
    }

    [AvaloniaFact]
    public void SystemAccent_VariantsShiftLightnessAndKeepHue_NotFlatGray()
    {
        var blue = Color.Parse("#0078D4");
        var light = SystemAccent.LightVariant(2, blue);
        var dark = SystemAccent.DarkVariant(1, blue);

        Assert.NotEqual(Color.FromArgb(255, 0x6A, 0x6A, 0x6A), light);
        Assert.True(light.B > light.R, $"light variant lost the blue hue: {light}");
        Assert.True(dark.B > dark.R, $"dark variant lost the blue hue: {dark}");
        Assert.True(SystemAccent.ContrastRatio(light, Colors.Black) > 4.5);
    }

    // Restored after the 1d3f3d7 weakening (audit P1): the accent source moved
    // from the system accent to the theme palette, and these exact assertions
    // were dropped without replacement. They pin the WCAG AA floor and the
    // dialog chrome colors that the dialogs' stable brushes must keep.

    [AvaloniaFact]
    public void Constructing_WithEmptyFolder_DoesNotCreateSettingsFile()
    {
        // Rule 6 at root: loading theme is not persisting. The static initializer
        // (and any isolated instance) that rewrites settings.json on load would
        // leave the test writing to the user profile.
        var dir = Path.Combine(Path.GetTempPath(), $"slinkynotes-theme-noop-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var service = new ThemeService(new AppServices(dir));

            Assert.Equal(AppTheme.LightDefault, service.Current);
            Assert.False(File.Exists(Path.Combine(dir, "settings.json")),
                "constructing ThemeService must not create/persist settings.json");
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [AvaloniaFact]
    public void AccentButton_ForegroundKeepsAAContrast_InEveryTheme()
    {
        var service = ThemeService.Instance;

        try
        {
            foreach (AppTheme theme in Enum.GetValues<AppTheme>())
            {
                service.Apply(theme);
                var ratio = ContrastCalculator.ContrastRatio(
                    (service.AccentButtonFill.Color.R, service.AccentButtonFill.Color.G, service.AccentButtonFill.Color.B),
                    (service.AccentButtonForeground.Color.R, service.AccentButtonForeground.Color.G, service.AccentButtonForeground.Color.B));
                Assert.True(ratio >= 4.5, $"{theme}: contrast {ratio:F2}:1 (needs >= 4.5:1)");
            }
        }
        finally
        {
            service.Apply(original);
        }
    }

    [AvaloniaFact]
    public void DialogBrushes_FollowSystemGroups_NotTheAppPalette()
    {
        var service = ThemeService.Instance;

        try
        {
            service.Apply(AppTheme.DarkDefault);
            Assert.Equal(ToColor((0x20, 0x20, 0x20)), service.DialogCard.Color);
            Assert.Equal(Colors.White, service.DialogForeground.Color);
            Assert.Equal(13, service.DialogContentOverlay.Color.A);
            Assert.Equal(77, service.DialogSmoke.Color.A);
            Assert.Equal(102, service.DialogBorder.Color.A);

            service.Apply(AppTheme.LightDefault);
            Assert.Equal(ToColor((0xF3, 0xF3, 0xF3)), service.DialogCard.Color);
            Assert.Equal(Color.FromArgb(228, 0, 0, 0), service.DialogForeground.Color);
            Assert.Equal(255, service.DialogContentOverlay.Color.A);
        }
        finally
        {
            service.Apply(original);
        }
    }

    [AvaloniaFact]
    public void AccentButton_FillDiffersBetweenLightAndDarkGroups()
    {
        var service = ThemeService.Instance;

        try
        {
            service.Apply(AppTheme.DarkDefault);
            var dark = service.AccentButtonFill.Color;
            service.Apply(AppTheme.LightDefault);
            var light = service.AccentButtonFill.Color;
            Assert.NotEqual(dark, light);
        }
        finally
        {
            service.Apply(original);
        }
    }

}