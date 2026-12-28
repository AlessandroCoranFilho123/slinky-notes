using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using SlinkyNotes.Core;

namespace SlinkyNotes;

public partial class App : Application
{
    /// <summary>
    /// Set by Program before the UI starts when this process won the single-instance
    /// lock (the primary window). Null for redirected launches and for "--new-window".
    /// </summary>
    public static SingleInstanceCoordinator? PrimaryCoordinator { get; set; }

    private bool unhandledExceptionReported;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Menu/flyout item foreground follows the palette. The brush is a stable
        // instance (ThemeService mutates its Color on theme change), so this one
        // install covers every later swap.
        Resources["MenuFlyoutItemForeground"] = ThemeService.Instance.Foreground;

        // Fonte da UI = Segoe UI, igual ao app WinUI (o FluentTheme do Avalonia
        // defaulta para Inter). Definir aqui — e não só no Application.Resources do
        // XAML — porque os recursos do tema (FluentTheme) têm precedência sobre os
        // definidos no XAML; aqui, depois do init do framework, a atribuição vence o
        // tema (mesmo mecanismo do MenuFlyoutItemForeground acima). Window, PopupRoot
        // (menus flyout) e EmbeddableControlRoot leem ContentControlThemeFontFamily,
        // então isto cobre a UI toda; o editor mantém a monoespaçada própria.
        Resources["ContentControlThemeFontFamily"] = new FontFamily("Segoe UI");

        // Card do flyout (dropdown) mais arredondado que o default do tema (5) e
        // igual ao flyout do WinUI (8). Mesmos recursos consumidos via
        // DynamicResource no MenuFlyoutPresenter — a atribuição aqui vence o tema
        // (mesmo mecanismo das sobrescritas acima). Os demais overlays (ComboBox,
        // ToolTip etc.) não são usados no app, então o alcance global é inócuo.
        Resources["OverlayCornerRadius"] = new CornerRadius(8);

        // Separadores dos menus ocupando toda a largura do card, como no WinUI: o
        // tema Fluent defaulta MenuFlyoutSeparatorThemePadding=12,4,12,4 (12 px de
        // recuo em cada lado); zerar o horizontal mantém o espaçamento vertical 4.
        Resources["MenuFlyoutSeparatorThemePadding"] = new Thickness(0, 4, 0, 4);

        // Largura dos cards de flyout aproximada da do WinUI (medida: WinUI 189 px,
        // Avalonia 207 px). Composição do item no tema Fluent: padding + texto +
        // coluna de gesto (gesto largo + MenuInputGestureTextMargin=24) + coluna do
        // chevron (8 + MenuFlyoutItemChevronMargin=12) — as duas últimas compartilhadas
        // (SharedSizeGroup) entre todos os itens do flyout, e o card do submenu
        // "Abrir recente" (cujo item reserva 24+20 px de colunas vazias) determinava a
        // largura do card principal. Reduzir os dois margins encolhe todos os cards;
        // o padding horizontal dos itens cai de 11 para 7 porque o App.axaml passou a
        // dar Margin 4,0,4,0 aos itens (hover recuado) — 4+7 = 11 mantém o texto e a
        // largura dos itens no lugar (troca neutra). Valores: gesto 24→12 e chevron
        // 12→6 => card principal ≈ 189 (alvo WinUI) e submenu 206→~188.
        // Margens do gesto (coluna IGT): o texto do gesto é right-align na coluna
        // IGT, cuja borda direita fica recuada pela coluna do chevron (14 px,
        // SharedSizeGroup — reservada em todos os itens mesmo sem chevron, empurrando
        // o gesto para ~24 px da borda do card; no WinUI fica a ~13 px). Margem
        // DIREITA negativa projeta o gesto para a direita, sobre o espaço vazio da
        // coluna do chevron; a ESQUERDA compensa para a coluna IGT (e a largura do
        // card) não mudarem. Relações medidas por pixel em dois pontos:
        //   largura_do_card = 177 + (esq + dir)   => esq + dir = 12 mantém o card em 189;
        //   overflow_direita = |dir| - 5          => dir = -17 projeta ~12 px => inset 13.
        // Logo (29, 0, -17, 0): card 189 (WinUI) e gesto a 13 px da borda (WinUI).
        // Itens sem gesto não são afetados (TextBlock vazio); nenhum item do app tem
        // gesto + chevron ao mesmo tempo, então não há sobreposição.
        Resources["MenuInputGestureTextMargin"] = new Thickness(29, 0, -17, 0);
        Resources["MenuFlyoutItemChevronMargin"] = new Thickness(6, 0, 0, 0);
        Resources["MenuFlyoutItemThemePaddingNarrow"] = new Thickness(7, 4, 7, 7);

        InstallCrashHandling();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // The main window closing exits the app even if "Configurar tema" (or a
            // message dialog) is still open — same semantics as WinUI's Exit().
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;

            var mainWindow = new MainWindow();

            // Pending activations from instances that failed the pipe handoff: nothing
            // is lost — drain and open together with this launch's documents.
            if (PrimaryCoordinator is { } coordinator)
            {
                foreach (var activation in coordinator.DrainPending())
                {
                    HandleActivation(mainWindow, activation);
                }

                // The listener handler runs on a background thread; hop to the UI thread.
                coordinator.StartListening(activation =>
                    Dispatcher.UIThread.Post(() => HandleActivation(mainWindow, activation)));
            }

            // Documentos recebidos na linha de comando (associação de arquivos /
            // "Abrir com" / redirecionamento por caminho): o primeiro vira o
            // PendingLaunchPath (aberto após o restore), o resto é enfileirado.
            var caminhos = LaunchArgs.ExtractAllExisting(desktop.Args ?? Array.Empty<string>(), File.Exists);
            for (var i = 0; i < caminhos.Count; i++)
            {
                if (i == 0)
                {
                    mainWindow.PendingLaunchPath = caminhos[i];
                }
                else
                {
                    mainWindow.EnqueueOpenPath(caminhos[i]);
                }
            }

            desktop.MainWindow = mainWindow;
            mainWindow.Show();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void HandleActivation(MainWindow mainWindow, SingleInstanceActivation activation)
    {
        mainWindow.RestoreAndActivate();
        foreach (var caminho in activation.Paths)
        {
            mainWindow.EnqueueOpenPath(caminho);
        }
    }

    /// <summary>
    /// Last-resort safety net: logs whatever wasn't caught closer to where it happened,
    /// then keeps the app alive instead of letting it crash outright. This is not a
    /// substitute for handling specific, expected failures near their source (see
    /// NoteDocument.cs) — it only exists so an unanticipated bug doesn't also take down
    /// every other open tab with it.
    /// </summary>
    private void InstallCrashHandling()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            LogCrash(e.Exception);
            e.Handled = true;
            ReportUnhandledExceptionOnce();
        };

        // Non-UI threads: the process is going down anyway; the log is the artifact.
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogCrash(e.ExceptionObject as Exception);
    }

    private static void LogCrash(Exception? exception)
    {
        try
        {
            var folder = AppPaths.Default.DataDirectory;
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "crash.log");
            // Rotação simples: acima de 512 KB, a geração anterior vai para
            // crash-prev.log e um novo arquivo começa (evita crescimento sem fim).
            if (File.Exists(path) && new FileInfo(path).Length > 512 * 1024)
            {
                File.Copy(path, Path.Combine(folder, "crash-prev.log"), true);
                File.Delete(path);
            }

            File.AppendAllText(path, $"{DateTime.Now:u} — {exception}\n\n");
        }
        catch
        {
            // Logging must never itself throw from inside an exception handler.
        }
    }

    private void ReportUnhandledExceptionOnce()
    {
        if (unhandledExceptionReported)
        {
            return;
        }

        unhandledExceptionReported = true;
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                await DialogCoordinator.ShowAsync(new MessageDialog(
                    "Ocorreu um erro inesperado",
                    "O erro foi registrado em crash.log. Algumas operações podem não estar disponíveis; salve seu trabalho e reinicie o Slinky Notes."));
            }
            catch
            {
                // The UI may already be inconsistent; logging above is the fallback.
            }
        });
    }
}
