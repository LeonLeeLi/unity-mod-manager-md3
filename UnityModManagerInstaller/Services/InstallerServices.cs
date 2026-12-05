using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityModManagerInstaller.Models;

namespace UnityModManagerInstaller.Services;

public static class RemoteUmmService
{
    private const string RepoSlug = "LeonLeeLi/unity-mod-manager-md3";
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("UnityModManager-MD3-Installer/0.33.4");
        return client;
    }

    public static string GetChannelTag(UmmChannel channel) => channel switch
    {
        UmmChannel.Legacy => "legacy-latest",
        _ => "md3-nightly"
    };

    public static string GetMetadataUrl(UmmChannel channel) =>
        $"https://github.com/{RepoSlug}/releases/download/{GetChannelTag(channel)}/metadata.json";

    public static string GetDllUrl(UmmChannel channel) =>
        $"https://github.com/{RepoSlug}/releases/download/{GetChannelTag(channel)}/UnityModManager.dll";

    public static async Task<RemoteChannelMetadata?> FetchMetadataAsync(UmmChannel channel, CancellationToken ct = default)
    {
        if (channel == UmmChannel.None) return null;
        var json = await Http.GetStringAsync(GetMetadataUrl(channel), ct);
        return JsonConvert.DeserializeObject<RemoteChannelMetadata>(json);
    }

    public static async Task<(string LocalDllPath, RemoteChannelMetadata? Meta)> DownloadCoreDllAsync(
        UmmChannel channel,
        Action<string> log,
        CancellationToken ct = default)
    {
        RemoteChannelMetadata? meta = null;
        try
        {
            meta = await FetchMetadataAsync(channel, ct);
        }
        catch (Exception ex)
        {
            log($"[Warning] Could not fetch {GetChannelTag(channel)} metadata: {ex.Message}");
        }

        var url = !string.IsNullOrWhiteSpace(meta?.DownloadUrl) ? meta.DownloadUrl : GetDllUrl(channel);
        log($"Downloading {GetChannelTag(channel)} UnityModManager.dll from {url} ...");

        var cacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "unity-mod-manager-md3",
            "cache",
            GetChannelTag(channel));
        Directory.CreateDirectory(cacheDir);

        var destPath = Path.Combine(cacheDir, "UnityModManager.dll");
        var tempPath = destPath + ".download";

        var bytes = await Http.GetByteArrayAsync(url, ct);
        if (bytes.Length < 10240)
            throw new InvalidDataException("Downloaded UnityModManager.dll appears invalid or truncated.");

        await File.WriteAllBytesAsync(tempPath, bytes, ct);
        File.Copy(tempPath, destPath, true);
        File.Delete(tempPath);

        log($"Downloaded {bytes.Length / 1024} KB -> {destPath}");
        return (destPath, meta);
    }

    public static string ComputeFileSha256(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return Convert.ToHexString(sha.ComputeHash(fs)).ToLowerInvariant();
    }
}

public static class AssemblyInjectorService
{
    private const string StarterTypeName = "UnityModManagerStarter";
    private const string ChannelReceiptFile = "umm_channel.json";

    public static InstallationStatus Inspect(string gameFolder, GameInfoConfig game)
    {
        var status = new InstallationStatus();
        var managed = SteamLibraryScanner.FindManagedDirectory(gameFolder);
        if (managed == null)
        {
            status.StatusSummary = "No *_Data/Managed directory found in the selected folder.";
            return status;
        }

        status.ManagedDirFound = true;
        status.ManagedDir = managed;

        var (assemblyFile, _, _, _) = ParseEntryPoint(game.EntryPoint);
        var entryPath = Path.Combine(managed, assemblyFile);
        status.EntryAssemblyPath = entryPath;

        var ummDir = Path.Combine(managed, "UnityModManager");
        var ummDll = Path.Combine(ummDir, "UnityModManager.dll");
        status.HasUmmDll = File.Exists(ummDll);
        status.HasBackup = File.Exists(entryPath + ".original_");

        if (status.HasUmmDll)
        {
            try
            {
                var fvi = FileVersionInfo.GetVersionInfo(ummDll);
                status.InstalledVersion = string.IsNullOrWhiteSpace(fvi.FileVersion) ? "Installed" : fvi.FileVersion;
            }
            catch
            {
                status.InstalledVersion = "Installed";
            }

            try
            {
                status.InstalledDllSha256 = RemoteUmmService.ComputeFileSha256(ummDll);
            }
            catch
            {
            }

            DetectInstalledChannel(ummDir, ummDll, status);
        }

        if (File.Exists(entryPath))
        {
            try
            {
                using var mod = ModuleDefMD.Load(File.ReadAllBytes(entryPath));
                status.IsInjected = mod.Types.Any(t => t.Name == StarterTypeName || t.Name == "UnityModManager");
            }
            catch
            {
                status.IsInjected = false;
            }
        }

        if (status.IsInjected && status.HasUmmDll)
        {
            var chLabel = status.InstalledChannel == UmmChannel.Legacy ? "Legacy" : "MD3";
            status.StatusSummary = $"UMM {status.InstalledVersion} ({chLabel}) is installed and injected.";
        }
        else if (status.HasUmmDll)
        {
            status.StatusSummary = $"UMM files found ({status.InstalledVersion}), but entry assembly is not injected.";
        }
        else
        {
            status.StatusSummary = "Ready to install UnityModManager.";
        }

        return status;
    }

    private static void DetectInstalledChannel(string ummDir, string ummDll, InstallationStatus status)
    {
        var receiptPath = Path.Combine(ummDir, ChannelReceiptFile);
        if (File.Exists(receiptPath))
        {
            try
            {
                var receipt = JsonConvert.DeserializeObject<LocalChannelReceipt>(File.ReadAllText(receiptPath));
                if (receipt != null)
                {
                    status.InstalledShortSha = receipt.ShortSha ?? string.Empty;
                    if (receipt.Channel.Equals("legacy", StringComparison.OrdinalIgnoreCase))
                    {
                        status.InstalledChannel = UmmChannel.Legacy;
                        return;
                    }
                    if (receipt.Channel.Equals("md3", StringComparison.OrdinalIgnoreCase))
                    {
                        status.InstalledChannel = UmmChannel.Md3;
                        return;
                    }
                }
            }
            catch
            {
            }
        }

        // Fallback: inspect UnityModManager.dll for MD3Theme type
        try
        {
            using var mod = ModuleDefMD.Load(File.ReadAllBytes(ummDll));
            bool hasMd3 = mod.GetTypes().Any(t => t.Name == "MD3Theme");
            status.InstalledChannel = hasMd3 ? UmmChannel.Md3 : UmmChannel.Legacy;
        }
        catch
        {
            status.InstalledChannel = UmmChannel.Legacy;
        }
    }

    public static void Install(
        string gameFolder,
        GameInfoConfig game,
        Action<string> log,
        UmmChannel channel = UmmChannel.Md3,
        string? overridePayloadDll = null,
        RemoteChannelMetadata? remoteMeta = null)
    {
        var managed = SteamLibraryScanner.FindManagedDirectory(gameFolder)
            ?? throw new DirectoryNotFoundException("Could not locate *_Data/Managed directory.");

        var (assemblyFile, typeName, methodName, insertionPlace) = ParseEntryPoint(game.EntryPoint);
        var entryPath = Path.Combine(managed, assemblyFile);
        if (!File.Exists(entryPath))
            throw new FileNotFoundException($"Entry assembly not found: {entryPath}");

        var ummDir = Path.Combine(managed, "UnityModManager");
        Directory.CreateDirectory(ummDir);

        // 1. Copy payload UnityModManager.dll
        var payloadDll = !string.IsNullOrWhiteSpace(overridePayloadDll) && File.Exists(overridePayloadDll)
            ? overridePayloadDll
            : FindPayloadDll();

        var destDll = Path.Combine(ummDir, "UnityModManager.dll");
        if (payloadDll != null)
        {
            File.Copy(payloadDll, destDll, true);
            log($"Copied {channel} UnityModManager.dll -> {destDll}");
        }
        else if (!File.Exists(destDll))
        {
            throw new FileNotFoundException("Payload UnityModManager.dll not found.");
        }

        // Write channel receipt so future update checks track the installed channel
        try
        {
            var receipt = new LocalChannelReceipt
            {
                Channel = channel == UmmChannel.Legacy ? "legacy" : "md3",
                Sha = remoteMeta?.Sha ?? string.Empty,
                ShortSha = remoteMeta?.ShortSha ?? string.Empty,
                Sha256 = RemoteUmmService.ComputeFileSha256(destDll),
                InstalledAt = DateTime.UtcNow.ToString("O")
            };
            File.WriteAllText(Path.Combine(ummDir, ChannelReceiptFile), JsonConvert.SerializeObject(receipt, Formatting.Indented));
        }
        catch
        {
        }

        // 2. Write Config.xml
        var configXmlPath = Path.Combine(ummDir, "Config.xml");
        GameConfigService.SaveGameConfigXml(configXmlPath, game);
        log($"Wrote Config.xml -> {configXmlPath}");

        // 3. Create Mods directory
        var modsDir = Path.Combine(gameFolder, string.IsNullOrWhiteSpace(game.ModsDirectory) ? "Mods" : game.ModsDirectory);
        Directory.CreateDirectory(modsDir);

        // 4. Backup original assembly if needed and inject starter call
        var backupPath = entryPath + ".original_";
        var sourceBytes = File.ReadAllBytes(entryPath);
        using var module = ModuleDefMD.Load(sourceBytes);

        if (module.Types.Any(t => t.Name == StarterTypeName))
        {
            log($"Assembly {assemblyFile} is already injected; updated UMM payload ({channel}) and config.");
            return;
        }

        if (!File.Exists(backupPath))
        {
            File.Copy(entryPath, backupPath, false);
            log($"Created backup: {backupPath}");
        }

        InjectStarter(module, typeName, methodName, insertionPlace);

        var tempPath = entryPath + ".tmp";
        module.Write(tempPath);
        File.Copy(tempPath, entryPath, true);
        File.Delete(tempPath);
        log($"Injected UnityModManagerStarter into {assemblyFile} ({typeName}.{methodName}:{insertionPlace}).");
    }

    public static void Restore(string gameFolder, GameInfoConfig game, Action<string> log)
    {
        var managed = SteamLibraryScanner.FindManagedDirectory(gameFolder)
            ?? throw new DirectoryNotFoundException("Could not locate *_Data/Managed directory.");

        var (assemblyFile, _, _, _) = ParseEntryPoint(game.EntryPoint);
        var entryPath = Path.Combine(managed, assemblyFile);
        var backupPath = entryPath + ".original_";

        if (!File.Exists(backupPath))
            throw new FileNotFoundException($"Backup file not found: {backupPath}");

        File.Copy(backupPath, entryPath, true);
        File.Delete(backupPath);
        log($"Restored original {assemblyFile} from backup.");
    }

    private static string? FindPayloadDll()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Payload", "UnityModManager.dll"),
            Path.Combine(AppContext.BaseDirectory, "UnityModManager.dll"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "UnityModManager", "bin", "Release", "net35", "UnityModManager.dll")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "UnityModManager", "bin", "Debug", "net35", "UnityModManager.dll")),
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    private static void InjectStarter(ModuleDefMD module, string targetTypeName, string targetMethodName, string insertionPlace)
    {
        var targetType = module.Types.FirstOrDefault(t => t.FullName == targetTypeName)
            ?? throw new InvalidOperationException($"Target type '{targetTypeName}' not found in {module.Name}.");

        var isCctor = targetMethodName.Equals("cctor", StringComparison.OrdinalIgnoreCase) || targetMethodName == ".cctor";
        var methodName = isCctor ? ".cctor" : targetMethodName;

        var targetMethod = targetType.Methods.FirstOrDefault(m => m.Name == methodName);
        if (targetMethod == null && isCctor)
        {
            targetMethod = new MethodDefUser(
                ".cctor",
                MethodSig.CreateStatic(module.CorLibTypes.Void),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName
            );
            targetMethod.Body = new CilBody();
            targetMethod.Body.Instructions.Add(OpCodes.Ret.ToInstruction());
            targetType.Methods.Add(targetMethod);
        }

        if (targetMethod == null || !targetMethod.HasBody)
            throw new InvalidOperationException($"Target method '{targetTypeName}.{methodName}' not found or has no IL body.");

        // Build minimal UnityModManagerNet.Injection.UnityModManagerStarter.Start()
        var starterType = new TypeDefUser(
            "UnityModManagerNet.Injection",
            StarterTypeName,
            module.CorLibTypes.Object.TypeDefOrRef
        )
        {
            Attributes = TypeAttributes.Public | TypeAttributes.AutoLayout | TypeAttributes.AnsiClass | TypeAttributes.BeforeFieldInit
        };

        var startMethod = new MethodDefUser(
            "Start",
            MethodSig.CreateStatic(module.CorLibTypes.Void),
            MethodImplAttributes.IL | MethodImplAttributes.Managed,
            MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig
        );

        // Use the target game module's own corlib (netstandard / mscorlib) — NEVER import host .NET 10 System.Private.CoreLib!
        var corlib = module.CorLibTypes.AssemblyRef;
        var assemblyTypeRef = new TypeRefUser(module, "System.Reflection", "Assembly", corlib);
        var pathTypeRef = new TypeRefUser(module, "System.IO", "Path", corlib);
        var typeTypeRef = new TypeRefUser(module, "System", "Type", corlib);
        var methodBaseTypeRef = new TypeRefUser(module, "System.Reflection", "MethodBase", corlib);
        var bindingFlagsTypeRef = new TypeRefUser(module, "System.Reflection", "BindingFlags", corlib);
        var consoleTypeRef = new TypeRefUser(module, "System", "Console", corlib);
        var exceptionTypeRef = new TypeRefUser(module, "System", "Exception", corlib);

        var assemblySig = assemblyTypeRef.ToTypeSig();
        var typeSig = typeTypeRef.ToTypeSig();
        var methodInfoTypeRef = new TypeRefUser(module, "System.Reflection", "MethodInfo", corlib);
        var methodInfoSig = methodInfoTypeRef.ToTypeSig();
        var bindingFlagsSig = new ValueTypeSig(bindingFlagsTypeRef);
        var objectArraySig = new SZArraySig(module.CorLibTypes.Object);

        var getExecAsm = new MemberRefUser(module, "GetExecutingAssembly", MethodSig.CreateStatic(assemblySig), assemblyTypeRef);
        var getLocation = new MemberRefUser(module, "get_Location", MethodSig.CreateInstance(module.CorLibTypes.String), assemblyTypeRef);
        var getDirName = new MemberRefUser(module, "GetDirectoryName", MethodSig.CreateStatic(module.CorLibTypes.String, module.CorLibTypes.String), pathTypeRef);
        var pathCombine = new MemberRefUser(module, "Combine", MethodSig.CreateStatic(module.CorLibTypes.String, module.CorLibTypes.String, module.CorLibTypes.String), pathTypeRef);
        var asmLoadFrom = new MemberRefUser(module, "LoadFrom", MethodSig.CreateStatic(assemblySig, module.CorLibTypes.String), assemblyTypeRef);
        var asmGetType = new MemberRefUser(module, "GetType", MethodSig.CreateInstance(typeSig, module.CorLibTypes.String), assemblyTypeRef);
        var typeGetMethod = new MemberRefUser(module, "GetMethod", MethodSig.CreateInstance(methodInfoSig, module.CorLibTypes.String, bindingFlagsSig), typeTypeRef);
        var invokeMethod = new MemberRefUser(module, "Invoke", MethodSig.CreateInstance(module.CorLibTypes.Object, module.CorLibTypes.Object, objectArraySig), methodBaseTypeRef);
        var writeLine = new MemberRefUser(module, "WriteLine", MethodSig.CreateStatic(module.CorLibTypes.Void, module.CorLibTypes.String), consoleTypeRef);
        var objToString = new MemberRefUser(module, "ToString", MethodSig.CreateInstance(module.CorLibTypes.String), module.CorLibTypes.Object.TypeDefOrRef);

        var body = new CilBody { InitLocals = true };
        var locFile = new Local(module.CorLibTypes.String);
        var locAsm = new Local(assemblySig);
        var locType = new Local(typeSig);
        var locEx = new Local(exceptionTypeRef.ToTypeSig());
        body.Variables.Add(locFile);
        body.Variables.Add(locAsm);
        body.Variables.Add(locType);
        body.Variables.Add(locEx);

        var tryStart = OpCodes.Call.ToInstruction(getExecAsm);
        var retInstr = OpCodes.Ret.ToInstruction();
        var catchStart = OpCodes.Stloc.ToInstruction(locEx);

        body.Instructions.Add(tryStart);
        body.Instructions.Add(OpCodes.Callvirt.ToInstruction(getLocation));
        body.Instructions.Add(OpCodes.Call.ToInstruction(getDirName));
        body.Instructions.Add(OpCodes.Ldstr.ToInstruction("UnityModManager"));
        body.Instructions.Add(OpCodes.Call.ToInstruction(pathCombine));
        body.Instructions.Add(OpCodes.Ldstr.ToInstruction("UnityModManager.dll"));
        body.Instructions.Add(OpCodes.Call.ToInstruction(pathCombine));
        body.Instructions.Add(OpCodes.Stloc.ToInstruction(locFile));

        body.Instructions.Add(OpCodes.Ldloc.ToInstruction(locFile));
        body.Instructions.Add(OpCodes.Call.ToInstruction(asmLoadFrom));
        body.Instructions.Add(OpCodes.Stloc.ToInstruction(locAsm));

        body.Instructions.Add(OpCodes.Ldloc.ToInstruction(locAsm));
        body.Instructions.Add(OpCodes.Ldstr.ToInstruction("UnityModManagerNet.Injector"));
        body.Instructions.Add(OpCodes.Callvirt.ToInstruction(asmGetType));
        body.Instructions.Add(OpCodes.Stloc.ToInstruction(locType));

        body.Instructions.Add(OpCodes.Ldloc.ToInstruction(locType));
        body.Instructions.Add(OpCodes.Ldstr.ToInstruction("Run"));
        body.Instructions.Add(OpCodes.Ldc_I4.ToInstruction((int)(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public)));
        body.Instructions.Add(OpCodes.Callvirt.ToInstruction(typeGetMethod));
        body.Instructions.Add(OpCodes.Ldnull.ToInstruction());
        body.Instructions.Add(OpCodes.Ldc_I4_1.ToInstruction());
        body.Instructions.Add(OpCodes.Newarr.ToInstruction(module.CorLibTypes.Object.TypeDefOrRef));
        body.Instructions.Add(OpCodes.Dup.ToInstruction());
        body.Instructions.Add(OpCodes.Ldc_I4_0.ToInstruction());
        body.Instructions.Add(OpCodes.Ldc_I4_0.ToInstruction());
        body.Instructions.Add(OpCodes.Box.ToInstruction(module.CorLibTypes.Boolean.TypeDefOrRef));
        body.Instructions.Add(OpCodes.Stelem_Ref.ToInstruction());
        body.Instructions.Add(OpCodes.Callvirt.ToInstruction(invokeMethod));
        body.Instructions.Add(OpCodes.Pop.ToInstruction());
        body.Instructions.Add(OpCodes.Leave_S.ToInstruction(retInstr));

        body.Instructions.Add(catchStart);
        body.Instructions.Add(OpCodes.Ldloc.ToInstruction(locEx));
        body.Instructions.Add(OpCodes.Callvirt.ToInstruction(objToString));
        body.Instructions.Add(OpCodes.Call.ToInstruction(writeLine));
        body.Instructions.Add(OpCodes.Leave_S.ToInstruction(retInstr));
        body.Instructions.Add(retInstr);

        body.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Catch)
        {
            TryStart = tryStart,
            TryEnd = catchStart,
            HandlerStart = catchStart,
            HandlerEnd = retInstr,
            CatchType = exceptionTypeRef
        });

        startMethod.Body = body;
        starterType.Methods.Add(startMethod);
        module.Types.Add(starterType);

        var callInstr = OpCodes.Call.ToInstruction(startMethod);
        if (insertionPlace.Equals("After", StringComparison.OrdinalIgnoreCase))
        {
            var lastRet = targetMethod.Body.Instructions.LastOrDefault(i => i.OpCode == OpCodes.Ret);
            var idx = lastRet != null ? targetMethod.Body.Instructions.IndexOf(lastRet) : targetMethod.Body.Instructions.Count;
            targetMethod.Body.Instructions.Insert(idx, callInstr);
        }
        else
        {
            targetMethod.Body.Instructions.Insert(0, callInstr);
        }
    }

    public static (string AssemblyFile, string TypeName, string MethodName, string InsertionPlace) ParseEntryPoint(string entryPoint)
    {
        var m = Regex.Match(entryPoint ?? "", @"^\[([^\]]+)\](.+)\.([^.:]+)(?::(Before|After))?$");
        if (!m.Success)
            return ("UnityEngine.CoreModule.dll", "UnityEngine.MonoBehaviour", "cctor", "Before");

        return (
            m.Groups[1].Value,
            m.Groups[2].Value,
            m.Groups[3].Value,
            string.IsNullOrEmpty(m.Groups[4].Value) ? "Before" : m.Groups[4].Value
        );
    }
}

public static class ModPackageService
{
    public static List<ModItem> LoadInstalledMods(string gameFolder, GameInfoConfig game)
    {
        var list = new List<ModItem>();
        var modsDir = Path.Combine(gameFolder, string.IsNullOrWhiteSpace(game.ModsDirectory) ? "Mods" : game.ModsDirectory);
        if (!Directory.Exists(modsDir))
            return list;

        var enabledMap = ReadEnabledStates(gameFolder);

        foreach (var dir in Directory.GetDirectories(modsDir))
        {
            var infoFile = Directory.GetFiles(dir, "Info.json", SearchOption.TopDirectoryOnly).FirstOrDefault()
                ?? Directory.GetFiles(dir, "info.json", SearchOption.TopDirectoryOnly).FirstOrDefault();

            if (infoFile == null)
                continue;

            try
            {
                var json = JObject.Parse(File.ReadAllText(infoFile));
                var id = json["Id"]?.ToString() ?? Path.GetFileName(dir);
                list.Add(new ModItem
                {
                    Id = id,
                    DisplayName = json["DisplayName"]?.ToString() ?? id,
                    Version = json["Version"]?.ToString() ?? "?",
                    Author = json["Author"]?.ToString() ?? "Unknown",
                    DirectoryPath = dir,
                    Enabled = !enabledMap.TryGetValue(id, out var enabled) || enabled
                });
            }
            catch
            {
                list.Add(new ModItem
                {
                    Id = Path.GetFileName(dir),
                    DisplayName = Path.GetFileName(dir),
                    Version = "?",
                    Author = "Unknown",
                    DirectoryPath = dir,
                    Enabled = true
                });
            }
        }

        return list.OrderBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static void InstallModZip(string zipPath, string gameFolder, GameInfoConfig game, Action<string> log)
    {
        var modsDir = Path.Combine(gameFolder, string.IsNullOrWhiteSpace(game.ModsDirectory) ? "Mods" : game.ModsDirectory);
        Directory.CreateDirectory(modsDir);

        using var archive = ZipFile.OpenRead(zipPath);
        var hasRootInfo = archive.Entries.Any(e =>
            e.FullName.Equals("Info.json", StringComparison.OrdinalIgnoreCase));

        var extractDir = hasRootInfo
            ? Path.Combine(modsDir, Path.GetFileNameWithoutExtension(zipPath))
            : modsDir;

        Directory.CreateDirectory(extractDir);
        archive.ExtractToDirectory(extractDir, overwriteFiles: true);
        log($"Installed mod archive '{Path.GetFileName(zipPath)}' -> {extractDir}");
    }

    public static void UninstallMod(ModItem mod, Action<string> log)
    {
        if (Directory.Exists(mod.DirectoryPath))
        {
            Directory.Delete(mod.DirectoryPath, true);
            log($"Removed mod '{mod.DisplayName}' ({mod.DirectoryPath}).");
        }
    }

    public static void SetModEnabled(string gameFolder, string modId, bool enabled)
    {
        var managed = SteamLibraryScanner.FindManagedDirectory(gameFolder);
        if (managed == null) return;
        var paramsPath = Path.Combine(managed, "UnityModManager", "Params.xml");
        if (!File.Exists(paramsPath)) return;

        try
        {
            var doc = XDocument.Load(paramsPath);
            var modParams = doc.Root?.Element("ModParams");
            if (modParams == null) return;

            var modElem = modParams.Elements("Mod").FirstOrDefault(e => (string?)e.Attribute("Id") == modId);
            if (modElem != null)
            {
                modElem.SetAttributeValue("Enabled", enabled ? "true" : "false");
            }
            else
            {
                modParams.Add(new XElement("Mod",
                    new XAttribute("Id", modId),
                    new XAttribute("Enabled", enabled ? "true" : "false")));
            }
            doc.Save(paramsPath);
        }
        catch
        {
        }
    }

    public static string ReadGameUmmLog(string gameFolder)
    {
        var managed = SteamLibraryScanner.FindManagedDirectory(gameFolder);
        if (managed == null) return string.Empty;
        var logPath = Path.Combine(managed, "UnityModManager", "Log.txt");
        return File.Exists(logPath) ? File.ReadAllText(logPath) : string.Empty;
    }

    private static Dictionary<string, bool> ReadEnabledStates(string gameFolder)
    {
        var map = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        var managed = SteamLibraryScanner.FindManagedDirectory(gameFolder);
        if (managed == null) return map;
        var paramsPath = Path.Combine(managed, "UnityModManager", "Params.xml");
        if (!File.Exists(paramsPath)) return map;

        try
        {
            var doc = XDocument.Load(paramsPath);
            var modParams = doc.Root?.Element("ModParams");
            if (modParams == null) return map;
            foreach (var elem in modParams.Elements("Mod"))
            {
                var id = (string?)elem.Attribute("Id");
                var en = (string?)elem.Attribute("Enabled");
                if (!string.IsNullOrEmpty(id))
                    map[id] = !string.Equals(en, "false", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch
        {
        }

        return map;
    }
}
