using System.Windows;
using Microsoft.Web.WebView2.Core;
namespace Launcher;
public partial class OverlayWindow : Window
{
    public event Action<string>? Command;
    public OverlayWindow() { InitializeComponent(); Loaded += Init; }
    // Окно не может рисоваться поверх настоящего exclusive fullscreen; нужен borderless.
    private async void Init(object sender, RoutedEventArgs e)
    {
        try {
            Browser.DefaultBackgroundColor = System.Drawing.Color.Transparent;
            await Browser.EnsureCoreWebView2Async();
            Browser.CoreWebView2.SetVirtualHostNameToFolderMapping("app.local", AppContext.BaseDirectory, CoreWebView2HostResourceAccessKind.Allow);
            Browser.CoreWebView2.WebMessageReceived += (_, args) => { try { using var doc = System.Text.Json.JsonDocument.Parse(args.WebMessageAsJson); var action = doc.RootElement.GetProperty("action").GetString(); if (action != null) Command?.Invoke(action); } catch (Exception) { } };
            Browser.CoreWebView2.Navigate("https://app.local/wwwroot/overlay.html");
        } catch (WebView2RuntimeNotFoundException) { MessageBox.Show("Установите WebView2 Runtime: https://go.microsoft.com/fwlink/p/?LinkId=2124703"); Close(); }
        catch (Exception ex) { MessageBox.Show($"Ошибка оверлея: {ex.Message}"); Close(); }
    }
    public async Task SendButton(string button) { if (Browser.CoreWebView2 != null) await Browser.ExecuteScriptAsync($"handleGamepadButton({System.Text.Json.JsonSerializer.Serialize(button)})"); }
}
