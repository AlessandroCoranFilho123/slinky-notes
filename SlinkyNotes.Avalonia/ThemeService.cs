using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Avalonia.Styling;
using SlinkyNotes.Core;
using SlinkyNotes.Services;

namespace SlinkyNotes;

/// <summary>
/// A single, app-wide theme source. Every open window/page binds its colors to
/// this singleton's brush properties.
///
/// The brushes are STABLE instances: Apply never replaces them, it only mutates
/// their Color. That is what makes theme switching work everywhere — bindings
/// resolve a brush reference once, and a Color mutation repaints every element
/// holding that brush regardless of theme group or swap order. The actual RGB
/// values live in ThemePalette.cs (a plain, UI-free file shared with the WinUI
/// app and the headless tests).
/// </summary>
public class ThemeService : INotifyPropertyChanged
{
    public static ThemeService Instance { get; } = new ThemeService();

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? ThemeChanged;

    private AppTheme current = AppTheme.LightDefault;
    private bool initialized;

    public AppTheme Current
    {
        get => current;
        private set
        {
            current = value;
            OnPropertyChanged();
        }
    }

    private readonly SolidColorBrush background = new(Color.FromArgb(255, 0xFF, 0xFF, 0xFF));
    public SolidColorBrush Background => background;

    private readonly SolidColorBrush foreground = new(Color.FromArgb(255, 0x1A, 0x1A, 0x1A));
    public SolidColorBrush Foreground => foreground;

    /// <summary>A slightly different tone used for chrome (menu bar, toolbars) vs. the writing surface.</summary>
    private readonly SolidColorBrush surface = new(Color.FromArgb(255, 0xF3, 0xF3, 0xF3));
    public SolidColorBrush Surface => surface;

    /// <summary>Used for selected controls and tab chrome.</summary>
    private readonly SolidColorBrush accent = new(Color.FromArgb(255, 0x00, 0x67, 0xC0));
    public SolidColorBrush Accent => accent;

    /// <summary>Unselected tab hover fill; between ControlHover and Selection.</summary>
    private readonly SolidColorBrush hover = new(Color.FromArgb(255, 0xE8, 0xE8, 0xE8));
    public SolidColorBrush Hover => hover;

    /// <summary>Selected tab fill (darkest of the tab interaction colors); mutates in place.</summary>
    private readonly SolidColorBrush selection = new(Color.FromArgb(255, 0xC8, 0xC8, 0xC8));
    public SolidColorBrush Selection => selection;

    /// <summary>Hover fill of the "x"/"+" buttons (lightest of the tab interaction colors).</summary>
    private readonly SolidColorBrush controlHover = new(Color.FromArgb(255, 0xFF, 0xFF, 0xFF));
    public SolidColorBrush ControlHover => controlHover;

    /// <summary>
    /// Hover/pressed tints for the custom caption buttons. They must contrast with
    /// the ACTIVE palette — otherwise they follow the system theme and a dark
    /// Windows leaves dark hover boxes on the light title bar (same reason the
    /// WinUI app computed them from the palette instead of the system).
    /// </summary>
    private readonly SolidColorBrush captionButtonHover = new(Color.FromArgb(26, 0, 0, 0));
    public SolidColorBrush CaptionButtonHover => captionButtonHover;

    private readonly SolidColorBrush captionButtonPressed = new(Color.FromArgb(51, 0, 0, 0));
    public SolidColorBrush CaptionButtonPressed => captionButtonPressed;

    /// <summary>
    /// Menu separator lines. Kept as a stable brush mutated in Apply (like the
    /// caption tints) so it follows the theme. First attempt at 160,160,160 in dark
    /// still read too strong next to the WinUI dividers (61,61,61); dialed down to a
    /// subtle gray (dark 96,96,96 / light 180,180,180).
    /// </summary>
    private readonly SolidColorBrush separator = new(Color.FromArgb(255, 0x60, 0x60, 0x60));
    public SolidColorBrush Separator => separator;

    /// <summary>Whether the app chrome (and the Fluent variant of native parts) should run Light or Dark.</summary>
    public bool IsDark => ThemePalette.IsDark(Current);

    /// <summary>The FluentTheme variant matching the current palette group.</summary>
    public ThemeVariant Variant => IsDark ? ThemeVariant.Dark : ThemeVariant.Light;

    private ThemeService() => Apply(AppServices.Default.Settings.LoadTheme());

    /// <summary>
    /// Re-reads the theme persisted by any process of the same app and applies it
    /// when it changed. Called when the window becomes active — the moment a stale
    /// theme would actually be visible. The settings file is shared by every
    /// process, so this is the whole cross-instance sync; no IPC is involved.
    /// </summary>
    public void RefreshFromStorage()
    {
        var stored = AppServices.Default.Settings.ReadStoredThemeName();
        if (ThemeSync.Resolve(stored, Current) is AppTheme theme)
        {
            Apply(theme);
        }
    }

    public void Apply(AppTheme theme)
    {
        if (initialized && Current == theme)
        {
            return;
        }

        // Recolor the stable brushes IN PLACE instead of replacing them. Replacing
        // them would orphan every binding a template already resolved.
        background.Color = ToColor(ThemePalette.Background(theme));
        foreground.Color = ToColor(ForegroundFor(theme));
        surface.Color = ToColor(ThemePalette.Surface(theme));
        accent.Color = ToColor(ThemePalette.Accent(theme));
        hover.Color = ToColor(ThemePalette.Hover(theme));
        selection.Color = ToColor(ThemePalette.Selection(theme));
        controlHover.Color = ToColor(ThemePalette.ControlHover(theme));

        var dark = ThemePalette.IsDark(theme);
        captionButtonHover.Color = dark ? Color.FromArgb(26, 255, 255, 255) : Color.FromArgb(26, 0, 0, 0);
        captionButtonPressed.Color = dark ? Color.FromArgb(51, 255, 255, 255) : Color.FromArgb(51, 0, 0, 0);

        // Separators: subtle dividers (the 160,160,160 dark attempt still read too
        // strong; the WinUI reference is 61,61,61). Light equivalent is a soft gray
        // slightly above the default so it stays visible without calling attention.
        separator.Color = dark ? Color.FromArgb(255, 0x60, 0x60, 0x60) : Color.FromArgb(255, 0xB4, 0xB4, 0xB4);

        // Publish the enum only after the brushes carry the new palette.
        Current = theme;
        initialized = true;

        OnPropertyChanged(nameof(IsDark));
        OnPropertyChanged(nameof(Variant));
        ThemeChanged?.Invoke(this, EventArgs.Empty);

        AppServices.Default.Settings.SaveTheme(theme);
    }

    /// <summary>
    /// Avalonia-only foreground tuning: the WinUI ClearType rasterizer overshoots to
    /// 255 (text average ink 218) while Avalonia stays at the nominal ink (average
    /// 171) and reads washed out side by side. Lift dark-theme foregrounds to a
    /// minimum peak channel of 240 (preserving the hue of tinted dark themes) so
    /// DarkDefault 212,212,212 becomes 240,240,240. The shared ThemePalette stays
    /// untouched for WinUI; light themes already have dark ink and are unchanged.
    /// </summary>
    private static (byte R, byte G, byte B) ForegroundFor(AppTheme theme)
    {
        var rgb = ThemePalette.Foreground(theme);
        if (!ThemePalette.IsDark(theme))
        {
            return rgb;
        }

        var max = Math.Max(rgb.R, Math.Max(rgb.G, rgb.B));
        if (max >= 240 || max == 0)
        {
            return rgb;
        }

        var scale = 240.0 / max;
        return (
            (byte)Math.Min(255, Math.Round(rgb.R * scale)),
            (byte)Math.Min(255, Math.Round(rgb.G * scale)),
            (byte)Math.Min(255, Math.Round(rgb.B * scale)));
    }

    private static Color ToColor((byte R, byte G, byte B) rgb) => Color.FromArgb(255, rgb.R, rgb.G, rgb.B);

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
