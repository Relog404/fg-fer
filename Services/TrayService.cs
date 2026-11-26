using Forms = System.Windows.Forms;
namespace Launcher.Services;
public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon icon;
    public TrayService(Action open, Action settings, Action overlay, Action quit)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Открыть библиотеку", null, (_, _) => open());
        menu.Items.Add("Настройки", null, (_, _) => settings());
        menu.Items.Add("Оверлей", null, (_, _) => overlay());
        menu.Items.Add("Выход", null, (_, _) => quit());
        icon = new Forms.NotifyIcon { Icon = System.Drawing.SystemIcons.Application, Text = "Liquid Launcher", ContextMenuStrip = menu, Visible = true };
        icon.DoubleClick += (_, _) => open();
        // NotifyIcon не раскрывает HWND/ID значка для Shell_NotifyIcon(NIF_STATE):
        // безопасно изменить состояние именно этого значка невозможно через публичный API.
        // Windows/Explorer управляет видимостью; значок может находиться в «скрытых».
    }
    public void Dispose() { icon.Visible = false; icon.ContextMenuStrip?.Dispose(); icon.Dispose(); }
}
