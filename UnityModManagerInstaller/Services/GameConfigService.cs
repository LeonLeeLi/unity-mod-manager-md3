using System.Text.RegularExpressions;
using System.Xml.Serialization;
using UnityModManagerInstaller.Models;

namespace UnityModManagerInstaller.Services;

public static class GameConfigService
{
    public static List<GameInfoConfig> LoadConfigs(string? customXmlPath = null)
    {
        var list = new List<GameInfoConfig>();

        if (!string.IsNullOrWhiteSpace(customXmlPath) && File.Exists(customXmlPath))
        {
            TryLoadFromXml(customXmlPath, list);
        }

        var localXml = Path.Combine(AppContext.BaseDirectory, "UnityModManagerConfig.xml");
        if (File.Exists(localXml))
        {
            TryLoadFromXml(localXml, list);
        }

        if (list.Count == 0)
        {
            list.AddRange(GetBuiltInPresets());
        }

        return list.OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void TryLoadFromXml(string path, List<GameInfoConfig> target)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var serializer = new XmlSerializer(typeof(GameConfigCollection));
            if (serializer.Deserialize(stream) is GameConfigCollection col && col.Games.Count > 0)
            {
                target.AddRange(col.Games);
            }
        }
        catch
        {
            // Ignore malformed external config and fall back to built-in presets
        }
    }

    public static List<GameInfoConfig> GetBuiltInPresets() => new()
    {
        new GameInfoConfig
        {
            Name = "A Dance of Fire and Ice",
            Folder = "A Dance of Fire and Ice",
            ModsDirectory = "Mods",
            ModInfo = "Info.json",
            GameExe = "A Dance of Fire and Ice.exe",
            EntryPoint = "[UnityEngine.CoreModule.dll]UnityEngine.MonoBehaviour.cctor:Before",
            StartingPoint = "[Assembly-CSharp.dll]ADOStartup.Startup:Before",
            UIStartingPoint = "[Assembly-CSharp.dll]ADOStartup.Startup:After",
            MinimalManagerVersion = "0.22.14",
            Comment = "Supports native Linux (ADanceOfFireAndIce_Data) and Windows."
        },
        new GameInfoConfig
        {
            Name = "Pathfinder: Wrath of the Righteous",
            Folder = "Pathfinder Second Adventure",
            ModsDirectory = "Mods",
            ModInfo = "Info.json",
            GameExe = "Wrath.exe",
            EntryPoint = "[UnityEngine.CoreModule.dll]UnityEngine.Camera.cctor:Before",
            MinimalManagerVersion = "0.23.0"
        },
        new GameInfoConfig
        {
            Name = "Pathfinder: Kingmaker",
            Folder = "Pathfinder Kingmaker",
            ModsDirectory = "Mods",
            ModInfo = "Info.json",
            GameExe = "Kingmaker.exe",
            EntryPoint = "[Assembly-CSharp.dll]Kingmaker.GameStarter.Awake:Before",
            MinimalManagerVersion = "0.22.0"
        },
        new GameInfoConfig
        {
            Name = "Two Point Hospital",
            Folder = "Two Point Hospital",
            ModsDirectory = "Mods",
            ModInfo = "Info.json",
            GameExe = "TPH.exe",
            EntryPoint = "[UnityEngine.CoreModule.dll]UnityEngine.Camera.cctor:Before",
            MinimalManagerVersion = "0.22.0"
        },
        new GameInfoConfig
        {
            Name = "Derail Valley",
            Folder = "Derail Valley",
            ModsDirectory = "Mods",
            ModInfo = "Info.json",
            GameExe = "DerailValley.exe",
            EntryPoint = "[UnityEngine.CoreModule.dll]UnityEngine.Camera.cctor:Before",
            MinimalManagerVersion = "0.25.0"
        },
        new GameInfoConfig
        {
            Name = "Generic Unity Game (Mono)",
            Folder = "",
            ModsDirectory = "Mods",
            ModInfo = "Info.json",
            GameExe = "",
            EntryPoint = "[UnityEngine.CoreModule.dll]UnityEngine.MonoBehaviour.cctor:Before",
            MinimalManagerVersion = "0.22.0",
            Comment = "Auto-detects *_Data/Managed directory."
        }
    };

    public static void SaveGameConfigXml(string destPath, GameInfoConfig cfg)
    {
        var ns = new XmlSerializerNamespaces();
        ns.Add("xsi", "http://www.w3.org/2001/XMLSchema-instance");
        ns.Add("xsd", "http://www.w3.org/2001/XMLSchema");
        var serializer = new XmlSerializer(typeof(GameInfoConfig));
        using var writer = new StreamWriter(destPath, false, System.Text.Encoding.UTF8);
        serializer.Serialize(writer, cfg, ns);
    }
}

public static class SteamLibraryScanner
{
    public static List<string> FindSteamCommonDirs()
    {
        var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        var roots = new List<string>
        {
            Path.Combine(home, ".local", "share", "Steam"),
            Path.Combine(home, ".steam", "steam"),
            Path.Combine(home, ".steam", "root"),
            Path.Combine(home, ".var", "app", "com.valvesoftware.Steam", ".local", "share", "Steam"),
            @"C:\Program Files (x86)\Steam",
            @"C:\Program Files\Steam"
        };

        foreach (var root in roots)
        {
            if (!Directory.Exists(root))
                continue;

            var common = Path.Combine(root, "steamapps", "common");
            if (Directory.Exists(common))
                results.Add(common);

            var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
            {
                try
                {
                    var text = File.ReadAllText(vdf);
                    foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
                    {
                        var libPath = m.Groups[1].Value.Replace("\\\\", "\\");
                        var libCommon = Path.Combine(libPath, "steamapps", "common");
                        if (Directory.Exists(libCommon))
                            results.Add(libCommon);
                    }
                }
                catch
                {
                    // Ignore unreadable VDF
                }
            }
        }

        return results.ToList();
    }

    public static string? AutoDetectGameFolder(GameInfoConfig game)
    {
        var commonDirs = FindSteamCommonDirs();
        var candidates = new[] { game.Name, game.Folder }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var common in commonDirs)
        {
            foreach (var name in candidates)
            {
                var full = Path.Combine(common, name);
                if (Directory.Exists(full) && FindManagedDirectory(full) != null)
                    return full;
            }
        }

        return null;
    }

    public static string? FindManagedDirectory(string gameFolder)
    {
        if (string.IsNullOrWhiteSpace(gameFolder) || !Directory.Exists(gameFolder))
            return null;

        try
        {
            foreach (var dir in Directory.GetDirectories(gameFolder, "*_Data"))
            {
                var managed = Path.Combine(dir, "Managed");
                if (Directory.Exists(managed))
                    return managed;
            }

            var directManaged = Path.Combine(gameFolder, "Managed");
            if (Directory.Exists(directManaged))
                return directManaged;
        }
        catch
        {
        }

        return null;
    }
}
