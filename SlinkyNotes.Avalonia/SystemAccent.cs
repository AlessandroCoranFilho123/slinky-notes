using System;
using Avalonia.Media;

namespace SlinkyNotes;

/// <summary>
/// Color math for the dialog accent button: HSL lightness shifts (hover lifts the
/// lightness toward white, pressed pulls it toward black) plus the WCAG contrast
/// pick for the foreground (black/white), the role TextOnAccentFillColor* plays in
/// WinUI. The base color comes from the app theme palette (ThemeService.Accent),
/// NOT from the system accent: the product spec is the palette accent (blue on the
/// default themes), deterministic across machines.
///
/// Careful with C# integer division: `1 / 6` is 0, which silently collapses every
/// HueToRgb branch into `return p` and paints the variants flat gray (the bug that
/// made the default button render #6A6A6A). All fractions below are double literals.
/// </summary>
internal static class SystemAccent
{
    /// <summary>Light_n variant: lightness lifted toward white (n = 1..3).</summary>
    public static Color LightVariant(int n, Color color) => Shift(color, l => l + (1 - l) * (0.25 * n));

    /// <summary>Dark_n variant: lightness pulled toward black (n = 1..3).</summary>
    public static Color DarkVariant(int n, Color color) => Shift(color, l => l * (1 - 0.27 * n));

    private static Color Shift(Color color, Func<double, double> adjustLightness)
    {
        RgbToHsl(color, out var h, out var s, out var l);
        var adjusted = Math.Clamp(adjustLightness(l), 0, 1);
        return HslToRgb(h, s, adjusted);
    }

    /// <summary>
    /// Black or white, whichever keeps at least WCAG AA (4.5:1) against the
    /// background.
    /// </summary>
    public static Color BestForeground(Color background)
        => ContrastRatio(background, Colors.Black) >= 4.5 ? Colors.Black : Colors.White;

    public static double ContrastRatio(Color a, Color b)
    {
        var la = Luminance(a);
        var lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(Color color)
    {
        static double Channel(double v) => v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        var r = Channel(color.R / 255.0);
        var g = Channel(color.G / 255.0);
        var b = Channel(color.B / 255.0);
        return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    }

    private static void RgbToHsl(Color color, out double h, out double s, out double l)
    {
        var r = color.R / 255.0;
        var g = color.G / 255.0;
        var b = color.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        l = (max + min) / 2;
        if (max == min)
        {
            h = 0;
            s = 0;
            return;
        }

        var delta = max - min;
        s = l > 0.5 ? delta / (2 - max - min) : delta / (max + min);
        h = max == r ? (g - b) / delta + (g < b ? 6 : 0)
            : max == g ? (b - r) / delta + 2
            : (r - g) / delta + 4;
        h /= 6;
    }

    private static Color HslToRgb(double h, double s, double l)
    {
        if (s == 0)
        {
            var gray = (byte)Math.Round(l * 255);
            return Color.FromRgb(gray, gray, gray);
        }

        double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
        var p = 2 * l - q;
        return Color.FromRgb(
            (byte)Math.Round(HueToRgb(p, q, h + 1 / 3.0) * 255),
            (byte)Math.Round(HueToRgb(p, q, h) * 255),
            (byte)Math.Round(HueToRgb(p, q, h - 1 / 3.0) * 255));
    }

    private static double HueToRgb(double p, double q, double t)
    {
        if (t < 0) t += 1;
        if (t > 1) t -= 1;
        if (t < 1.0 / 6.0) return p + (q - p) * 6 * t;
        if (t < 1.0 / 2.0) return q;
        if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6;
        return p;
    }
}