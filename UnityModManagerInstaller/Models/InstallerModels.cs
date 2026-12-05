using System.Xml.Serialization;

namespace UnityModManagerInstaller.Models;

[XmlRoot("Config")]
public class GameConfigCollection
{
    [XmlElement("GameInfo")]
    public List<GameInfoConfig> Games { get; set; } = new();
}

[XmlRoot("Config")]
public class GameInfoConfig
{
    [XmlAttribute("Name")]
    public string Name { get; set; } = string.Empty;

    public string Folder { get; set; } = string.Empty;
    public string ModsDirectory { get; set; } = "Mods";
    public string ModInfo { get; set; } = "Info.json";
    public string GameExe { get; set; } = string.Empty;
    public string EntryPoint { get; set; } = "[UnityEngine.CoreModule.dll]UnityEngine.MonoBehaviour.cctor:Before";
    public string StartingPoint { get; set; } = string.Empty;
    public string UIStartingPoint { get; set; } = string.Empty;
    public string MinimalManagerVersion { get; set; } = "0.22.0";
    public string Comment { get; set; } = string.Empty;

    public override string ToString() => Name;
}

public class ModItem
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string DirectoryPath { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
}

public class InstallationStatus
{
    public bool ManagedDirFound { get; set; }
    public string ManagedDir { get; set; } = string.Empty;
    public string EntryAssemblyPath { get; set; } = string.Empty;
    public bool IsInjected { get; set; }
    public bool HasBackup { get; set; }
    public bool HasUmmDll { get; set; }
    public string InstalledVersion { get; set; } = "Not installed";
    public string StatusSummary { get; set; } = "Select a game folder to inspect.";
}
