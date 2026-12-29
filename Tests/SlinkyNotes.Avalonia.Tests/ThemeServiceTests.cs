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
        // Regra 6: a suíte nunca toca o settings.json do usuário. Instância
        // isolada em pasta temporária substitui a singleton só durante o teste.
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

            Assert.Equal(ToColor(ThemePalette.Background(target)), background.Color);
            Assert.Equal(ToColor(ThemePalette.Foreground(target)), foreground.Color);
            Assert.Equal(ToColor(ThemePalette.Surface(target)), surface.Color);
            Assert.Equal(ToColor(ThemePalette.Accent(target)), accent.Color);
            Assert.Equal(ToColor(ThemePalette.Hover(target)), hover.Color);
            Assert.Equal(ToColor(ThemePalette.Selection(target)), selection.Color);
            Assert.Equal(ToColor(ThemePalette.ControlHover(target)), controlHover.Color);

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
        Pump();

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
        Pump();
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
        // Regra 6 na raiz: carregar tema não é persistir. O initializer estático
        // (e qualquer instância isolada) que reescrevesse o settings.json ao
        // carregar deixaria o teste escrevendo no perfil do usuário.
        var dir = Path.Combine(Path.GetTempPath(), $"slinkynotes-theme-noop-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var service = new ThemeService(new AppServices(dir));

            Assert.Equal(AppTheme.LightDefault, service.Current);
            Assert.False(File.Exists(Path.Combine(dir, "settings.json")),
                "construir ThemeService não pode criar/persistir settings.json");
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

    private static void Pump()
    {
        for (var i = 0; i < 5; i++)
        {
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        }
    }
}