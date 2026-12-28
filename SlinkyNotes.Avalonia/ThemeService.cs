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
    /// Menu separator lines. The Fluent theme uses SystemControlForegroundBaseMediumLow
    /// (128,128,128 in dark), which reads faint next to the WinUI app; the user asked
    /// for clearer, slightly higher-contrast dividers. Kept as a stable brush mutated
    /// in Apply (like the caption tints) so it follows the theme: brighter than the
    /// default in dark, a touch darker in light so it stays visible on the light card.
    /// </summary>
    private readonly SolidColorBrush separator = new(Color.FromArgb(255, 0x80, 0x80, 0x80));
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
        foreground.Color = ToColor(ThemePalette.Foreground(theme));
        surface.Color = ToColor(ThemePalette.Surface(theme));
        accent.Color = ToColor(ThemePalette.Accent(theme));
        hover.Color = ToColor(ThemePalette.Hover(theme));
        selection.Color = ToColor(ThemePalette.Selection(theme));
        controlHover.Color = ToColor(ThemePalette.ControlHover(theme));

        var dark = ThemePalette.IsDark(theme);
        captionButtonHover.Color = dark ? Color.FromArgb(26, 255, 255, 255) : Color.FromArgb(26, 0, 0, 0);
        captionButtonPressed.Color = dark ? Color.FromArgb(51, 255, 255, 255) : Color.FromArgb(51, 0, 0, 0);

        // Separators: brighter than the Fluent default in dark (more contrast on the
        // dark card), a medium gray in light (visible on the light card).
        separator.Color = dark ? Color.FromArgb(255, 0xA0, 0xA0, 0xA0) : Color.FromArgb(255, 0x8C, 0x8C, 0x8C);

        // Publish the enum only after the brushes carry the new palette.
        Current = theme;
        initialized = true;

        OnPropertyChanged(nameof(IsDark));
        OnPropertyChanged(nameof(Variant));
        ThemeChanged?.Invoke(this, EventArgs.Empty);

        AppServices.Default.Settings.SaveTheme(theme);
    }

    private static Color ToColor((byte R, byte G, byte B) rgb) => Color.FromArgb(255, rgb.R, rgb.G, rgb.B);

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
