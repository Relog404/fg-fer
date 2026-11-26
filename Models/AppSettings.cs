namespace Launcher.Models;
public sealed class AppSettings
{
    public int Volume { get; set; } = 50;
    public bool Fullscreen { get; set; }
    public bool MinimizeOnLaunch { get; set; } = true;
    public string Hotkey { get; set; } = "Ctrl+Shift+G";
}
