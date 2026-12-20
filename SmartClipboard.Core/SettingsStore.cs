using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartClipboard.Core;

/// <summary>
/// Persists <see cref="AppSettings"/> as JSON with atomic writes
/// (temp file + <see cref="File.Move(string, string, bool)"/>). A corrupt
/// settings file is copied to <c>settings.json.corrupt.&lt;timestamp&gt;</c>
/// before falling back to defaults.
/// </summary>
public sealed class SettingsStore
{
    public const string DirectoryName = "SmartClipboard";
    public const string FileName = "settings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _filePath;

    public SettingsStore()
        : this(DefaultFilePath)
    {
    }

    public SettingsStore(string filePath) => _filePath = filePath;

    public static string DefaultFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        DirectoryName,
        FileName);

    /// <summary>
    /// Loads settings, falling back to <see cref="AppSettings.Default"/> when the
    /// file is missing or contains invalid JSON (preserving a backup copy first).
    /// </summary>
    public AppSettings Load()
    {
        if (!File.Exists(_filePath))
        {
            return AppSettings.Default;
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? AppSettings.Default;
        }
        catch (JsonException)
        {
            PreserveCorruptFile();
            return AppSettings.Default;
        }
    }

    /// <summary>Atomically persists settings: write temp file, then overwrite target.</summary>
    public void Save(AppSettings settings)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = _filePath + $".{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(tempPath, _filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private void PreserveCorruptFile()
    {
        var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
        var backupPath = $"{_filePath}.corrupt.{timestamp}";
        try
        {
            File.Copy(_filePath, backupPath, overwrite: true);
        }
        catch (IOException)
        {
            // Best effort: losing the backup must not prevent the default fallback.
        }
    }
}
