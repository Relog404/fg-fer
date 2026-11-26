using System.Diagnostics;
using System.IO;
using Launcher.Interop;
using Launcher.Models;
namespace Launcher.Services;
public sealed class GameLauncher : IDisposable
{
    private Process? game;
    public async Task<bool> LaunchAsync(GameEntry entry)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(entry.TaskName))
            {
                var info = new ProcessStartInfo("schtasks.exe") { UseShellExecute = false, CreateNoWindow = true };
                info.ArgumentList.Add("/run"); info.ArgumentList.Add("/tn"); info.ArgumentList.Add(entry.TaskName);
                using var task = Process.Start(info) ?? throw new InvalidOperationException("Не удалось запустить schtasks.");
                await task.WaitForExitAsync();
                if (task.ExitCode != 0) { System.Windows.MessageBox.Show("Задача не найдена или не запущена. Настройте её в Планировщике задач."); return false; }
                // schtasks возвращает процесс команды, а не PID задачи. Надёжно получить PID игры
                // по имени невозможно: могут существовать другие экземпляры. Не убиваем чужие процессы.
                game?.Dispose(); game = null;
                return true;
            }
            if (string.IsNullOrWhiteSpace(entry.ExePath)) { System.Windows.MessageBox.Show("Путь к игре не указан."); return false; }
            string path = Path.GetFullPath(entry.ExePath, AppContext.BaseDirectory);
            if (!File.Exists(path)) { System.Windows.MessageBox.Show($"Файл игры не найден: {path}"); return false; }
            var process = Process.Start(new ProcessStartInfo { FileName = path, WorkingDirectory = Path.GetDirectoryName(path)!, UseShellExecute = true, Verb = entry.RunAsAdmin ? "runas" : "" });
            if (process is null) throw new InvalidOperationException("Windows не вернула процесс игры.");
            game?.Dispose(); game = process; return true;
        }
        catch (Exception ex) { System.Windows.MessageBox.Show($"Ошибка запуска: {ex.Message}"); return false; }
    }
    public void Kill()
    {
        try { if (game is null) { System.Windows.MessageBox.Show("Процесс игры недоступен (в том числе при запуске через Планировщик)."); return; } if (!game.HasExited) game.Kill(entireProcessTree: true); }
        catch (Exception ex) { System.Windows.MessageBox.Show($"Не удалось закрыть игру: {ex.Message}"); }
    }
    public void Focus()
    {
        try
        {
            if (game is null || game.HasExited) return;
            game.Refresh(); var target = game.MainWindowHandle; if (target == IntPtr.Zero) return;
            NativeMethods.ShowWindow(target, 9);
            var foreground = NativeMethods.GetForegroundWindow();
            uint from = NativeMethods.GetWindowThreadProcessId(foreground, out _);
            uint to = NativeMethods.GetWindowThreadProcessId(target, out var pid);
            NativeMethods.AllowSetForegroundWindow(pid);
            bool attached = from != 0 && to != 0 && from != to && NativeMethods.AttachThreadInput(from, to, true);
            try { NativeMethods.SetForegroundWindow(target); } finally { if (attached) NativeMethods.AttachThreadInput(from, to, false); }
            // Windows может отказать в фокусе даже с AttachThreadInput; гарантировать его нельзя.
        }
        catch (Exception) { /* Игра могла завершиться во время возврата фокуса. */ }
    }
    public void Dispose() => game?.Dispose();
}
