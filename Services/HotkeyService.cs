using System.Windows.Input;
using System.Windows.Interop;
using Launcher.Interop;
namespace Launcher.Services;
public sealed class HotkeyService : IDisposable
{
    private const int Id = 7412;
    private readonly IntPtr hwnd;
    private readonly HwndSource source;
    private bool registered;
    public event Action? Pressed;
    public bool IsRegistered => registered;
    public HotkeyService(IntPtr hwnd)
    {
        this.hwnd = hwnd; source = HwndSource.FromHwnd(hwnd)!; source.AddHook(Hook);
    }
    private IntPtr Hook(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == 0x0312 && w.ToInt32() == Id) { handled = true; Pressed?.Invoke(); }
        return IntPtr.Zero;
    }
    public static bool Parse(string? text, out uint modifiers, out uint vk)
    {
        modifiers = 0; vk = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        foreach (var raw in text.Split('+'))
        {
            var part = raw.Trim();
            switch (part.ToUpperInvariant())
            {
                case "CTRL": case "CONTROL": modifiers |= 2; break;
                case "SHIFT": modifiers |= 4; break;
                case "ALT": modifiers |= 1; break;
                case "WIN": modifiers |= 8; break;
                default:
                    if (vk != 0 || !Enum.TryParse<Key>(part, true, out var key)) return false;
                    vk = (uint)KeyInterop.VirtualKeyFromKey(key); if (vk == 0) return false;
                    break;
            }
        }
        return modifiers != 0 && vk != 0;
    }
    public bool Register(string text)
    {
        if (!Parse(text, out uint mods, out uint vk)) return false;
        // Для нового сочетания освобождаем старое; вызывающая сторона восстановит его при ошибке.
        if (registered) { NativeMethods.UnregisterHotKey(hwnd, Id); registered = false; }
        registered = NativeMethods.RegisterHotKey(hwnd, Id, mods | 0x4000, vk);
        return registered;
    }
    public void Dispose() { if (registered) NativeMethods.UnregisterHotKey(hwnd, Id); registered = false; source.RemoveHook(Hook); }
}
