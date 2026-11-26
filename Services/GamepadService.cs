using System.Windows.Threading;
using Windows.Gaming.Input;
namespace Launcher.Services;
public sealed class GamepadService : IDisposable
{
    private readonly DispatcherTimer timer;
    private readonly Dispatcher dispatcher;
    private Gamepad? gamepad;
    private GamepadButtons previous;
    public event Action<string>? ButtonPressed;
    private static readonly (GamepadButtons Button, string Name)[] Map = {
        (GamepadButtons.A,"A"), (GamepadButtons.B,"B"), (GamepadButtons.X,"X"), (GamepadButtons.Y,"Y"),
        (GamepadButtons.DPadLeft,"Left"), (GamepadButtons.DPadRight,"Right"), (GamepadButtons.DPadUp,"Up"), (GamepadButtons.DPadDown,"Down"),
        (GamepadButtons.Menu,"Options"), (GamepadButtons.View,"Share") };
    public GamepadService(Dispatcher dispatcher)
    {
        this.dispatcher = dispatcher;
        Gamepad.GamepadAdded += Added; Gamepad.GamepadRemoved += Removed;
        gamepad = Gamepad.Gamepads.FirstOrDefault();
        timer = new DispatcherTimer(TimeSpan.FromMilliseconds(25), DispatcherPriority.Normal, Tick, dispatcher); timer.Start();
    }
    // События WinRT могут приходить не с UI-потока; доступ к устройствам переносим на Dispatcher.
    private void Added(object? sender, Gamepad g) => dispatcher.BeginInvoke(new Action(() => { gamepad ??= g; }));
    private void Removed(object? sender, Gamepad g) => dispatcher.BeginInvoke(new Action(() => { if (gamepad == g) { gamepad = Gamepad.Gamepads.FirstOrDefault(); previous = 0; } }));
    private void Tick(object? sender, EventArgs e)
    {
        try { if (gamepad is null) return; var buttons = gamepad.GetCurrentReading().Buttons; foreach (var (button, name) in Map) if ((buttons & button) != 0 && (previous & button) == 0) ButtonPressed?.Invoke(name); previous = buttons; }
        catch (Exception) { gamepad = null; previous = 0; }
    }
    public void Dispose() { timer.Stop(); Gamepad.GamepadAdded -= Added; Gamepad.GamepadRemoved -= Removed; }
}
