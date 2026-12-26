using System;
using System.IO;
using System.Linq;
using Avalonia;
using SlinkyNotes.Core;

namespace SlinkyNotes;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Janela única para arquivos abertos pelo shell (duplo clique/"Abrir com"):
        // a primeira instância segura o lock e escuta ativações; toda nova execução
        // encaminha a lista de arquivos para a principal e sai sem criar janela.
        // "Nova janela" (menu) lança o exe com --new-window e cria uma instância
        // própria, preservando o multi-janela intencional (ela não redireciona nem
        // escuta — ativações do shell continuam caindo na principal).
        var isNewWindow = LaunchArgs.HasNewWindowFlag(args)
            || LaunchArgs.HasNewWindowFlag(Environment.GetCommandLineArgs().Skip(1));

        if (!isNewWindow)
        {
            var coordinator = new SingleInstanceCoordinator(AppPaths.Default);
            if (!coordinator.TryBecomePrimary())
            {
                var caminhos = LaunchArgs.ExtractAllExisting(args, File.Exists);
                coordinator.NotifyPrimary(new SingleInstanceActivation { Paths = caminhos });
                coordinator.Dispose();
                return 0;
            }

            App.PrimaryCoordinator = coordinator;
        }

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
