using System.IO;
using System.Text.Json;
using Launcher.Models;
namespace Launcher.Services;
public sealed class SettingsService
{
    public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true, WriteIndented = true };
    private static string FilePath => Path.Combine(AppContext.BaseDirectory, "settings.json");
    public AppSettings Load()
    {
        try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Json) ?? new() : new(); }
        catch (Exception ex) { System.Windows.MessageBox.Show($"Не удалось прочитать настройки: {ex.Message}"); return new(); }
    }
    public void Save(AppSettings settings) => File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, Json));
}
