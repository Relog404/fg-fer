using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Launcher.Models;
using Launcher.Services;
using Microsoft.Web.WebView2.Core;

namespace Launcher;
public partial class MainWindow : Window
{
    private readonly SettingsService settingsService = new();
    private readonly GameLauncher launcher = new();
    private AppSettings settings = new();
    private List<GameEntry> games = new();
    private HotkeyService? hotkeys;
    private GamepadService? gamepad;
    private TrayService? tray;
    private OverlayWindow? overlay;
    private bool exiting;
    private bool webReady;
    public MainWindow()
    {
        InitializeComponent();
        Loaded += Initialize;
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized) Hide(); };
        Closing += (_, e) => { if (!exiting) { e.Cancel = true; Hide(); } };
        Closed += (_, _) => { overlay?.Close(); gamepad?.Dispose(); hotkeys?.Dispose(); tray?.Dispose(); launcher.Dispose(); Browser.Dispose(); };
    }
    private async void Initialize(object sender, RoutedEventArgs e)
    {
        settings = settingsService.Load(); LoadGames(); ApplyFullscreen();
        hotkeys = new HotkeyService(new WindowInteropHelper(this).Handle);
        hotkeys.Pressed += ToggleOverlay;
        if (!hotkeys.Register(settings.Hotkey)) MessageBox.Show("Хоткей занят другой программой или указан неверно, выберите другой в настройках.");
        tray = new TrayService(OpenLibrary, OpenSettings, ToggleOverlay, Quit);
        try { gamepad = new GamepadService(Dispatcher); gamepad.ButtonPressed += OnGamepad; }
        catch (Exception ex) { MessageBox.Show($"Геймпад недоступен: {ex.Message}"); }
        try
        {
            await Browser.EnsureCoreWebView2Async();
            Browser.CoreWebView2.SetVirtualHostNameToFolderMapping("app.local", AppContext.BaseDirectory, CoreWebView2HostResourceAccessKind.Allow);
            Browser.CoreWebView2.WebMessageReceived += OnMessage;
            Browser.CoreWebView2.NavigationStarting += (_, args) => { if (!args.Uri.StartsWith("https://app.local/wwwroot/index.html", StringComparison.OrdinalIgnoreCase)) args.Cancel = true; };
            Browser.CoreWebView2.Navigate("https://app.local/wwwroot/index.html");
        }
        catch (WebView2RuntimeNotFoundException) { MessageBox.Show("Установите WebView2 Runtime: https://go.microsoft.com/fwlink/p/?LinkId=2124703"); Quit(); }
        catch (Exception ex) { MessageBox.Show($"Ошибка WebView2: {ex.Message}"); Quit(); }
    }
    private void LoadGames()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "games.json");
        try
        {
            if (!File.Exists(path)) throw new FileNotFoundException();
            games = JsonSerializer.Deserialize<List<GameEntry>>(File.ReadAllText(path), SettingsService.Json) ?? throw new JsonException();
            if (games.Any(g => g is null)) throw new JsonException();
        }
        catch (Exception ex)
        {
            games = new();
            try { File.WriteAllText(path, "[]\n"); MessageBox.Show("games.json отсутствует или повреждён. Создан пустой список игр."); }
            catch (Exception writeError) { MessageBox.Show($"Не удалось прочитать games.json ({ex.Message}) или создать шаблон: {writeError.Message}"); }
        }
    }
    private string? CoverUrl(string? relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative)) return null;
        try
        {
            var root = Path.GetFullPath(AppContext.BaseDirectory);
            var path = Path.GetFullPath(relative, root);
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return null;
            return "https://app.local/" + string.Join("/", Path.GetRelativePath(root, path).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Select(Uri.EscapeDataString));
        }
        catch (Exception) { return null; }
    }
    private async Task Script(string function, object? value = null)
    {
        if (!webReady || Browser.CoreWebView2 is null) return;
        string argument = value is null ? "" : JsonSerializer.Serialize(value, SettingsService.Json);
        await Browser.ExecuteScriptAsync($"{function}({argument})");
    }
    private async void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson); var root = doc.RootElement;
            switch (root.GetProperty("action").GetString())
            {
                case "ready":
                    webReady = true;
                    await Script("renderGames", games.Select(g => new { g.Title, g.Description, coverUrl = CoverUrl(g.CoverPath) }).ToArray());
                    await Script("loadSettings", settings); break;
                case "launch":
                    int index = root.GetProperty("index").GetInt32();
                    if (index >= 0 && index < games.Count && await launcher.LaunchAsync(games[index]) && settings.MinimizeOnLaunch) WindowState = WindowState.Minimized;
                    break;
                case "exit": Quit(); break;
                case "openSettings": OpenSettings(); break;
                case "overlay": ToggleOverlay(); break;
                case "saveSettings":
                    var next = root.GetProperty("data").Deserialize<AppSettings>(SettingsService.Json) ?? throw new JsonException();
                    if (next.Volume is < 0 or > 100 || !HotkeyService.Parse(next.Hotkey, out _, out _)) { MessageBox.Show("Проверьте громкость и формат хоткея, например Ctrl+Shift+G."); break; }
                    string oldHotkey = settings.Hotkey;
                    if ((!hotkeys!.IsRegistered || !string.Equals(next.Hotkey, oldHotkey, StringComparison.OrdinalIgnoreCase)) && !hotkeys.Register(next.Hotkey))
                    {
                        hotkeys.Register(oldHotkey);
                        MessageBox.Show("Хоткей занят другой программой, выберите другой в настройках"); break;
                    }
                    try { settingsService.Save(next); }
                    catch { if (!string.Equals(next.Hotkey, oldHotkey, StringComparison.OrdinalIgnoreCase)) hotkeys!.Register(oldHotkey); throw; }
                    settings = next; ApplyFullscreen(); await Script("hideSettings"); MessageBox.Show("Сохранено"); break;
            }
        }
        catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
    }
    private void ApplyFullscreen()
    {
        WindowStyle = settings.Fullscreen ? WindowStyle.None : WindowStyle.SingleBorderWindow;
        WindowState = settings.Fullscreen ? WindowState.Maximized : WindowState.Normal;
    }
    private void OpenLibrary() { Show(); WindowState = settings.Fullscreen ? WindowState.Maximized : WindowState.Normal; Activate(); }
    private async void OpenSettings() { OpenLibrary(); await Script("loadSettings", settings); await Script("showSettings"); }
    private async void OnGamepad(string button)
    {
        try { if (overlay != null) await overlay.SendButton(button); else await Script("handleGamepadButton", button); }
        catch (Exception) { /* WebView мог закрыться во время опроса. */ }
    }
    private void ToggleOverlay()
    {
        if (overlay != null) { overlay.Close(); return; }
        overlay = new OverlayWindow();
        overlay.Command += command =>
        {
            switch (command)
            {
                case "resume": overlay?.Close(); break;
                case "settings": overlay?.Close(); OpenSettings(); break;
                case "killGame": launcher.Kill(); overlay?.Close(); break;
                case "quitLauncher": Quit(); break;
            }
        };
        overlay.Closed += (_, _) => { overlay = null; if (!exiting) launcher.Focus(); };
        overlay.Show(); overlay.Activate();
    }
    private void Quit() { exiting = true; Close(); }
}
