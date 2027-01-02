using System;
using System.IO;
using System.Text;
using System.Threading;
using SlinkyNotes;
using Xunit;

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>
/// End-to-end printing against a REAL CUPS scheduler/queue (lp client →
/// cupsd → raw socket backend → byte sink). It is not part of the default
/// headless run: the test self-skips unless the harness
/// (<c>scripts/print-e2e-cups.sh</c>) provisions a rootless cupsd and exports
/// <c>SLINKY_PRINT_E2E=1</c> plus <c>SLINKY_PRINT_E2E_CAPTURE</c>. The harness
/// also exports <c>CUPS_SERVER</c>/<c>LPDEST</c>, which the <c>lp</c> child
/// process inherits. Run via the script, not via the normal suite.
/// </summary>
public sealed class PrintE2ECupsTests
{
    [Fact]
    [Trait("Category", "PrintE2E")]
    public void UnixPrintJob_SubmitsToRealCupsQueue_AndSpoolerDeliversBytes()
    {
        var enabled = Environment.GetEnvironmentVariable("SLINKY_PRINT_E2E") == "1";
        var capturePath = Environment.GetEnvironmentVariable("SLINKY_PRINT_E2E_CAPTURE");

        Assert.SkipUnless(
            enabled && !string.IsNullOrWhiteSpace(capturePath),
            "E2E de impressão CUPS exige o harness scripts/print-e2e-cups.sh " +
            "(SLINKY_PRINT_E2E=1 e SLINKY_PRINT_E2E_CAPTURE=<arquivo de captura>).");

        var marker = $"SLINKY_PRINT_E2E_MARKER_{Guid.NewGuid():N}";
        var text = string.Join("\n", new[]
        {
            "Slinky Notes - E2E de impressao",
            "Linha 2 do documento de teste do spooler CUPS.",
            marker,
            "Linha final.",
        });

        // owner is unused on the Unix path; PrintService dispatches to
        // UnixPrintJob, which paginates and execs the real lp binary.
        var outcome = PrintService.Print(owner: null!, "e2e-print-job", text, new PrintSettings());

        Assert.Equal(PrintOutcome.Printed, outcome);

        // The raw queue forwards the paginated job file byte-for-byte to the
        // socket sink; wait for spooler -> backend -> sink delivery.
        var deadline = DateTime.UtcNow.AddSeconds(40);
        string? captured = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (File.Exists(capturePath))
                {
                    using var stream = new FileStream(
                        capturePath!, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var reader = new StreamReader(stream, Encoding.UTF8);
                    captured = reader.ReadToEnd();
                    if (captured.Contains(marker, StringComparison.Ordinal))
                    {
                        break;
                    }
                }
            }
            catch (IOException)
            {
                // The sink/cupsd may still be writing the file; retry.
            }

            Thread.Sleep(300);
        }

        Assert.True(captured is not null, "Arquivo de captura do sink não foi gerado.");
        Assert.True(
            captured!.Contains(marker, StringComparison.Ordinal),
            "O marcador do trabalho não chegou ao sink do backend socket.");
    }
}
