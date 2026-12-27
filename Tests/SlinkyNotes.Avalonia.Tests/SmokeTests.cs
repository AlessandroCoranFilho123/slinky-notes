using Avalonia.Controls;

namespace SlinkyNotes.Avalonia.Tests;

public class SmokeTests
{
    [AvaloniaFact]
    public void Window_Shows_Headless()
    {
        var window = new Window { Width = 400, Height = 300 };
        window.Show();
        Assert.True(window.IsVisible);
        window.Close();
    }
}
