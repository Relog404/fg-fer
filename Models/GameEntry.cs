namespace Launcher.Models;
public sealed class GameEntry
{
    public string Title { get; set; } = "";
    public string ExePath { get; set; } = "";
    public string CoverPath { get; set; } = "";
    public string Description { get; set; } = "";
    public string TaskName { get; set; } = "";
    public bool RunAsAdmin { get; set; }
}
