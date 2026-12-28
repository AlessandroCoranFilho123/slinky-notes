using Avalonia.Media;
using Avalonia.Styling;
using SlinkyNotes.Core;
using SlinkyNotes.Services;

namespace SlinkyNotes.Avalonia.Tests;

public sealed class ThemeServiceTests : IDisposable
{
    private readonly AppTheme original;

    public ThemeServiceTests()
    {
        original = ThemeService.Instance.Current;
    }

    public void Dispose()
    {
        // ThemeService persists the applied theme to the real settings store;
        // always put the user's theme back.
        if (ThemeService.Instance.Current != original)
        {
            ThemeService.Instance.Apply(original);
        }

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
    public void ThemeWindow_RadioSelectionAppliesThemeAndVariant()
    {
        var service = ThemeService.Instance;
        var target = original == AppTheme.DarkDracula ? AppTheme.LightYellowish : AppTheme.DarkDracula;

        var window = new ThemeWindow();
        window.Show();

        Assert.Equal(original, service.Current);
        switch (original)
        {
            case AppTheme.LightDefault:
                Assert.True(window.LightDefaultRadio.IsChecked);
                break;
            case AppTheme.LightYellowish:
                Assert.True(window.LightYellowishRadio.IsChecked);
                break;
            case AppTheme.DarkDefault:
                Assert.True(window.DarkDefaultRadio.IsChecked);
                break;
            case AppTheme.DarkBluish:
                Assert.True(window.DarkBluishRadio.IsChecked);
                break;
            case AppTheme.DarkDracula:
                Assert.True(window.DarkDraculaRadio.IsChecked);
                break;
        }

        switch (target)
        {
            case AppTheme.LightYellowish:
                window.LightYellowishRadio.IsChecked = true;
                break;
            case AppTheme.DarkDracula:
                window.DarkDraculaRadio.IsChecked = true;
                break;
        }

        Assert.Equal(target, service.Current);
        Assert.Equal(service.Variant, window.RequestedThemeVariant);

        window.Close();
    }

    [AvaloniaFact]
    public void DialogBrushes_FollowSystemGroups_NotTheAppPalette()
    {
        var service = ThemeService.Instance;

        try
        {
            // WinUI ContentDialog uses the system theme base (#202020/#F3F3F3),
            // not the app palette - the Avalonia dialog brushes replicate that.
            service.Apply(AppTheme.DarkDefault);
            Assert.Equal(Color.FromArgb(255, 0x20, 0x20, 0x20), service.DialogCard.Color);
            Assert.Equal(Colors.White, service.DialogForeground.Color);
            Assert.Equal(13, service.DialogContentOverlay.Color.A);
            Assert.Equal(77, service.DialogSmoke.Color.A);
            Assert.Equal(102, service.DialogBorder.Color.A);

            service.Apply(AppTheme.LightDefault);
            Assert.Equal(Color.FromArgb(255, 0xF3, 0xF3, 0xF3), service.DialogCard.Color);
            Assert.Equal(Color.FromArgb(228, 0, 0, 0), service.DialogForeground.Color);
            Assert.Equal(255, service.DialogContentOverlay.Color.A);
        }
        finally
        {
            service.Apply(original);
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
                var ratio = SystemAccent.ContrastRatio(
                    service.AccentButtonFill.Color,
                    service.AccentButtonForeground.Color);
                Assert.True(ratio >= 4.5, $"{theme}: contrast {ratio:F2}");
            }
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
