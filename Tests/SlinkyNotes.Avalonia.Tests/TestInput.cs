using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>
/// Fonte única dos helpers de entrada/evento dos testes headless: a base
/// <see cref="AvaloniaUiTest"/> e as classes de fixture própria (tema/diálogos)
/// usam as mesmas primitivas — nada de cópias que evoluem separadamente.
/// </summary>
internal static class TestInput
{
    /// <summary>Executa uma rodada dos jobs pendentes do dispatcher de UI.</summary>
    public static void Pump() => Dispatcher.UIThread.RunJobs();

    /// <summary>
    /// Executa várias rodadas: os testes de diálogo precisam de mais rodadas
    /// para o dispatcher assentar (overlay montado, foco e pincéis aplicados).
    /// </summary>
    public static void PumpRounds(int rounds)
    {
        for (var i = 0; i < rounds; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    /// <summary>Simula press+release de uma tecla física no top level.</summary>
    public static void Press(TopLevel topLevel, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        topLevel.KeyPressQwerty(key, modifiers);
        topLevel.KeyReleaseQwerty(key, modifiers);
    }

    /// <summary>Dispara o Click do botão (mesmo caminho de handler de um clique de ponteiro).</summary>
    public static void Click(Button button)
        => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
}