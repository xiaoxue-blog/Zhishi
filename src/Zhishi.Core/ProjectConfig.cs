using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Zhishi.Core;

/// <summary>
/// Centralized project configuration loaded from app.json at the repository root.
/// All version numbers, app name, and metadata come from this single source.
/// </summary>
public class ProjectConfig
{
    private static ProjectConfig? _instance;
    public static ProjectConfig Current => _instance ??= Load();

    [JsonPropertyName("appName")]
    public string AppName { get; set; } = "知时";

    [JsonPropertyName("appNameEn")]
    public string AppNameEn { get; set; } = "Zhishi";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0.0";

    [JsonPropertyName("bundleId")]
    public string BundleId { get; set; } = "com.zhishi.app";

    [JsonPropertyName("tagline")]
    public string Tagline { get; set; } = "";

    [JsonPropertyName("copyright")]
    public string Copyright { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("minMacOSVersion")]
    public string MinMacOSVersion { get; set; } = "11.0";

    /// <summary>Full display title, e.g. "知时 Zhishi".</summary>
    public string FullTitle => $"{AppName} {AppNameEn}";

    private static ProjectConfig Load()
    {
        // 1. macOS .app bundle: app.json lives in Contents/Resources/
        var baseDir = AppContext.BaseDirectory;
        var resourcesPath = Path.Combine(baseDir, "..", "Resources", "app.json");
        if (File.Exists(resourcesPath))
            return ReadFile(resourcesPath);

        // 2. Walk up from binary to find app.json at repo root (dev mode)
        var dir = new DirectoryInfo(baseDir);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, "app.json");
            if (File.Exists(path))
                return ReadFile(path);
            dir = dir.Parent;
        }

        // 3. Fallback: current working directory
        var cwdPath = Path.Combine(Directory.GetCurrentDirectory(), "app.json");
        if (File.Exists(cwdPath))
            return ReadFile(cwdPath);

        return new ProjectConfig();
    }

    private static ProjectConfig ReadFile(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<ProjectConfig>(json) ?? new ProjectConfig();
        }
        catch
        {
            return new ProjectConfig();
        }
    }
}
