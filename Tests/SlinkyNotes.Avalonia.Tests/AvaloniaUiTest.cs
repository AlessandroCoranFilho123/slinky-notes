using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using SlinkyNotes.Core;
using SlinkyNotes.Views;

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>
/// Base for headless Avalonia UI tests: every test runs against an isolated
/// <see cref="AppServices"/> (temporary folder) and tracks the windows/notes it
/// created so nothing touches the user's real SlinkyNotes state.
/// </summary>
public abstract class AvaloniaUiTest : IDisposable
{
    private readonly string directory;
    private readonly List<Window> windows = new();
    private readonly List<NoteDocument> notes = new();

    protected AppServices Services { get; }

    protected AvaloniaUiTest()
    {
        directory = Path.Combine(Path.GetTempPath(), "slinkynotes-avalonia-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        Services = new AppServices(directory);
    }

    protected string TestDirectory => directory;

    /// <summary>Creates a note with initial text (in memory, dirty like the WinUI test helper did).</summary>
    protected NoteDocument CreateNote(string text = "")
    {
        var note = new NoteDocument(Services);
        if (text.Length > 0)
        {
            note.Text = text;
        }

        notes.Add(note);
        return note;
    }

    /// <summary>Creates a note backed by a real file in the isolated directory (opened clean).</summary>
    protected NoteDocument CreateFileNote(string fileName, string text)
    {
        var path = Path.Combine(directory, fileName);
        File.WriteAllText(path, text);

        var note = new NoteDocument(Services);
        Assert.True(note.OpenAsync(path).GetAwaiter().GetResult(), note.LastError);
        notes.Add(note);
        return note;
    }

    /// <summary>Hosts a <see cref="NotePage"/> in a shown headless window with the editor focused.</summary>
    protected (Window Window, NotePage Page) ShowPage(NoteDocument note)
    {
        var page = new NotePage(note);
        var window = new Window
        {
            Width = 900,
            Height = 600,
            Content = page,
        };

        windows.Add(window);
        window.Show();
        window.Activate();
        Pump();
        return (window, page);
    }

    protected T Show<T>(T window) where T : Window
    {
        windows.Add(window);
        window.Show();
        window.Activate();
        Pump();
        return window;
    }

    protected static void Pump() => Dispatcher.UIThread.RunJobs();

    /// <summary>
    /// Synchronous wait that keeps pumping the headless dispatcher: continuations of
    /// awaited file/UI operations are posted to it, so Thread.Sleep alone would stall.
    /// </summary>
    protected static void WaitFor(Func<bool> condition, int timeoutMs = 3000)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            if (Environment.TickCount64 > deadline)
            {
                throw new TimeoutException("Condition was not met before the timeout.");
            }

            Thread.Sleep(10);
            Pump();
        }
    }

    protected static async Task WaitForAsync(Func<bool> condition, int timeoutMs = 3000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("Condition was not met before the timeout.");
            }

            await Task.Delay(10);
            Pump();
        }
    }

    protected static void Press(TopLevel topLevel, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        topLevel.KeyPressQwerty(key, modifiers);
        topLevel.KeyReleaseQwerty(key, modifiers);
    }

    /// <summary>Raises the button's Click event (same handler path as a pointer click).</summary>
    protected static void Click(Button button)
        => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    public void Dispose()
    {
        foreach (var note in notes)
        {
            note.StopAutosave();
        }

        foreach (var window in windows)
        {
            try
            {
                window.Close();
            }
            catch
            {
                // The test session tears down the headless window anyway.
            }
        }

        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch
        {
            // Best-effort cleanup of the isolated directory.
        }

        GC.SuppressFinalize(this);
    }
}
