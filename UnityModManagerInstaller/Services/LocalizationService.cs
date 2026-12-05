using System.Globalization;
using Avalonia.Platform;
using Newtonsoft.Json;

namespace UnityModManagerInstaller.Services;

public class InstallerAppSettings
{
    public string Language { get; set; } = string.Empty;
    public bool AutoCheckUpdates { get; set; } = true;
}

public static class InstallerSettingsService
{
    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "unity-mod-manager-md3");

    private static readonly string SettingsPath = Path.Combine(ConfigDir, "settings.json");

    public static InstallerAppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var loaded = JsonConvert.DeserializeObject<InstallerAppSettings>(File.ReadAllText(SettingsPath));
                if (loaded != null) return loaded;
            }
        }
        catch
        {
        }
        return new InstallerAppSettings();
    }

    public static void Save(InstallerAppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            File.WriteAllText(SettingsPath, JsonConvert.SerializeObject(settings, Formatting.Indented));
        }
        catch
        {
        }
    }
}

public class LanguageOption
{
    public string Code { get; init; } = "en";
    public string DisplayName { get; init; } = "English";
    public override string ToString() => DisplayName;
}

public static class LocalizationService
{
    private static readonly Dictionary<string, Dictionary<string, string>> Packs = new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<LanguageOption> Languages = new();
    private static string _currentCode = "en";

    public static event Action? LanguageChanged;

    public static IReadOnlyList<LanguageOption> AvailableLanguages => Languages;
    public static string CurrentLanguageCode => _currentCode;

    public static void Initialize(string? preferredCode)
    {
        Packs.Clear();
        Languages.Clear();

        // 1. Load built-in embedded language packs
        foreach (var code in new[] { "en", "zh-CN", "zh-TW" })
        {
            TryLoadEmbedded(code);
        }

        // 2. Extensible: load any external Localization/*.json next to executable
        var extDir = Path.Combine(AppContext.BaseDirectory, "Localization");
        if (Directory.Exists(extDir))
        {
            foreach (var file in Directory.GetFiles(extDir, "*.json"))
            {
                var code = Path.GetFileNameWithoutExtension(file);
                TryLoadFile(code, file);
            }
        }

        var target = ResolveInitialLanguage(preferredCode);
        SetLanguage(target, notify: false);
    }

    private static void TryLoadEmbedded(string code)
    {
        try
        {
            var uri = new Uri($"avares://UnityModManagerInstaller/Localization/{code}.json");
            using var stream = AssetLoader.Open(uri);
            using var reader = new StreamReader(stream);
            RegisterPack(code, reader.ReadToEnd());
        }
        catch
        {
        }
    }

    private static void TryLoadFile(string code, string path)
    {
        try
        {
            RegisterPack(code, File.ReadAllText(path));
        }
        catch
        {
        }
    }

    private static void RegisterPack(string code, string json)
    {
        var dict = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
        if (dict == null) return;

        Packs[code] = dict;
        var displayName = dict.TryGetValue("_langName", out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : code;

        var existing = Languages.FindIndex(l => l.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        var opt = new LanguageOption { Code = code, DisplayName = displayName };
        if (existing >= 0) Languages[existing] = opt;
        else Languages.Add(opt);
    }

    private static string ResolveInitialLanguage(string? preferredCode)
    {
        if (!string.IsNullOrWhiteSpace(preferredCode) && Packs.ContainsKey(preferredCode))
            return preferredCode;

        var ui = CultureInfo.CurrentUICulture.Name;
        if (Packs.ContainsKey(ui)) return ui;

        if (ui.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            if (ui.Contains("TW", StringComparison.OrdinalIgnoreCase) ||
                ui.Contains("HK", StringComparison.OrdinalIgnoreCase) ||
                ui.Contains("MO", StringComparison.OrdinalIgnoreCase) ||
                ui.Contains("Hant", StringComparison.OrdinalIgnoreCase))
            {
                return Packs.ContainsKey("zh-TW") ? "zh-TW" : "en";
            }
            return Packs.ContainsKey("zh-CN") ? "zh-CN" : "en";
        }

        return "en";
    }

    public static void SetLanguage(string code, bool notify = true)
    {
        if (!Packs.ContainsKey(code))
            code = "en";

        _currentCode = code;
        if (notify)
            LanguageChanged?.Invoke();
    }

    public static string T(string key)
    {
        if (Packs.TryGetValue(_currentCode, out var current) && current.TryGetValue(key, out var val))
            return val;
        if (Packs.TryGetValue("en", out var fallback) && fallback.TryGetValue(key, out var enVal))
            return enVal;
        return key;
    }

    public static string Tf(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }
}
