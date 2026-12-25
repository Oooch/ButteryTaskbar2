using System.Text.Json;

namespace ButteryTaskbar3;

internal sealed class Config
{
    public bool Enabled { get; set; } = true;
    public bool ScrollActivationEnabled { get; set; } = true;
    public bool ToggleShortcutEnabled { get; set; }
    public bool AutohideWhenDisabled { get; set; } = true;
    public bool HideTaskbarTooltips { get; set; }
    public bool HideIdleCursor { get; set; }
    public int HideCursorAfterSeconds
    {
        get => _hideCursorAfterSeconds;
        set => _hideCursorAfterSeconds = value > 0 ? value : DefaultHideCursorSeconds;
    }

    private const int DefaultHideCursorSeconds = 120;
    private int _hideCursorAfterSeconds = DefaultHideCursorSeconds;
    private bool _saveBlocked;

    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ButteryTaskbar3");

    public static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");
    private static readonly string InvalidCopyPath = Path.Combine(ConfigDir, "config.invalid.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        // The file is meant to be edited by hand, so accept common slips.
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        PropertyNameCaseInsensitive = true,
    };

    public void Save()
    {
        if (_saveBlocked) return;
        try
        {
            Directory.CreateDirectory(ConfigDir);
            // Written to a second file first, so being killed mid-write can't leave a broken config.json.
            var tempPath = ConfigPath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(this, JsonOptions));
            File.Move(tempPath, ConfigPath, overwrite: true);
        }
        catch { }
    }

    public static Config Load(out bool invalid)
    {
        invalid = false;
        if (File.Exists(ConfigPath))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<Config>(File.ReadAllText(ConfigPath), JsonOptions);
                if (loaded != null) return loaded;
            }
            catch (Exception e)
            {
                Log.Write($"Could not read settings: {e.Message}");
            }

            invalid = true;
            return LoadDefaultsForInvalidFile();
        }

        // Saved straight away so the user's original auto-hide setting is captured before this app
        // ever changes it; re-reading it on later launches would pick up state left by a crash.
        var config = new Config { AutohideWhenDisabled = TaskbarManager.IsAutoHideOn() };
        config.Save();
        return config;
    }

    // Leaves the user's file alone, and keeps a copy because the next settings change saves over it.
    private static Config LoadDefaultsForInvalidFile()
    {
        // Auto-hide may have been left on by this app, so the current Windows state can't be trusted here.
        var config = new Config { AutohideWhenDisabled = false };
        try
        {
            File.Copy(ConfigPath, InvalidCopyPath, overwrite: true);
        }
        catch (Exception e)
        {
            Log.Write($"Could not copy the invalid settings file, so settings won't be saved: {e.Message}");
            config._saveBlocked = true;
        }
        return config;
    }
}
