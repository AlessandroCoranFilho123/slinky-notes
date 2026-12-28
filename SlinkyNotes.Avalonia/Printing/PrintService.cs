using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Avalonia.Controls;

namespace SlinkyNotes;

/// <summary>Print job settings collected by the print dialog (same defaults as the WinUI app).</summary>
public sealed class PrintSettings
{
    public bool Landscape { get; set; }
    public double MarginInches { get; set; } = 1.0;
    public double ScalePercent { get; set; } = 100.0;

    public PrintSettings Clone() => new()
    {
        Landscape = Landscape,
        MarginInches = MarginInches,
        ScalePercent = ScalePercent,
    };
}

public enum PrintOutcome
{
    Printed,
    Cancelled,
    Unavailable,
    Failed,
}

/// <summary>
/// Native printing entry point. Avalonia 12 has no printing API, so the job is
/// rendered with the platform's own printing stack: Win32 PrintDlgEx + GDI on
/// Windows and CUPS (lp/lpr) on Unix. Pagination is the shared PrintPagination.
/// </summary>
public static class PrintService
{
    public static bool IsSupported => OperatingSystem.IsWindows() || UnixPrintJob.IsAvailable;

    public static PrintOutcome Print(Window owner, string title, string text, PrintSettings settings)
    {
        var docTitle = string.IsNullOrWhiteSpace(title) ? "Slinky Notes" : title;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return WindowsPrintJob.Print(owner, docTitle, text, settings);
            }

            return UnixPrintJob.Print(docTitle, text, settings);
        }
        catch
        {
            return PrintOutcome.Failed;
        }
    }
}

/// <summary>Unix printing through CUPS: paginates with <see cref="PrintPagination"/> and submits with lp/lpr.</summary>
internal static class UnixPrintJob
{
    // A4 at 96 dpi as a reasonable default: the CUPS queue applies the real page size.
    private const double PageWidth = 794;
    private const double PageHeight = 1123;

    public static bool IsAvailable => FindExecutable("lp") is not null || FindExecutable("lpr") is not null;

    public static PrintOutcome Print(string title, string text, PrintSettings settings)
    {
        var command = FindExecutable("lp") ?? FindExecutable("lpr");
        if (command is null)
        {
            return PrintOutcome.Unavailable;
        }

        var width = settings.Landscape ? PageHeight : PageWidth;
        var height = settings.Landscape ? PageWidth : PageHeight;
        var pages = PrintPagination.Paginate(text, width, height, settings.MarginInches, settings.ScalePercent);

        var builder = new StringBuilder();
        for (var i = 0; i < pages.Count; i++)
        {
            if (i > 0)
            {
                builder.Append('\f');
            }

            builder.Append(string.Join("\n", pages[i].Lines));
        }

        var file = Path.Combine(Path.GetTempPath(), $"slinkynotes-print-{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllText(file, builder.ToString(), new UTF8Encoding(false));
            var startInfo = new ProcessStartInfo
            {
                FileName = command,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            if (string.Equals(Path.GetFileName(command), "lp", StringComparison.Ordinal))
            {
                startInfo.ArgumentList.Add("-t");
                startInfo.ArgumentList.Add(title);
            }

            startInfo.ArgumentList.Add(file);

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return PrintOutcome.Failed;
            }

            if (!process.WaitForExit(30000))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch
                {
                    // Best-effort cancellation of a stuck spooler call.
                }

                return PrintOutcome.Failed;
            }

            return process.ExitCode == 0 ? PrintOutcome.Printed : PrintOutcome.Failed;
        }
        catch
        {
            return PrintOutcome.Failed;
        }
        finally
        {
            try
            {
                File.Delete(file);
            }
            catch
            {
                // Temp file cleanup is best-effort.
            }
        }
    }

    private static string? FindExecutable(string name)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(directory, name);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
