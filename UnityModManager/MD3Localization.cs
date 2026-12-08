using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TinyJson;
using UnityEngine;

namespace UnityModManagerNet
{
    public partial class UnityModManager
    {
        /// <summary>
        /// Extensible i18n localization manager for the in-game MD3 UI.
        /// Built-in languages: en (English), zh-CN (Simplified Chinese), zh-TW (Traditional Chinese).
        /// Additional languages can be dropped into &lt;UnityModManager&gt;/Localization/&lt;code&gt;.json
        /// with a "_langName" display key and string key/value pairs.
        /// </summary>
        internal static class MD3Localization
        {
            private static readonly Dictionary<string, Dictionary<string, string>> sPacks =
                new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            private static readonly List<string> sCodes = new List<string>();
            private static readonly List<string> sNames = new List<string>();

            private static string sCurrentCode = "en";
            private static bool sInitialized = false;

            public static string CurrentCode => sCurrentCode;
            public static string[] AvailableCodes => sCodes.ToArray();
            public static string[] AvailableNames => sNames.ToArray();
            public static int CurrentIndex
            {
                get
                {
                    var idx = sCodes.FindIndex(c => c.Equals(sCurrentCode, StringComparison.OrdinalIgnoreCase));
                    return idx >= 0 ? idx : 0;
                }
            }

            public static bool IsCJK =>
                sCurrentCode.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ||
                sCurrentCode.StartsWith("ja", StringComparison.OrdinalIgnoreCase) ||
                sCurrentCode.StartsWith("ko", StringComparison.OrdinalIgnoreCase);

            public static void Initialize(string preferredCode)
            {
                if (!sInitialized)
                {
                    sPacks.Clear();
                    sCodes.Clear();
                    sNames.Clear();

                    RegisterPack("en", CreateEnglishPack());
                    RegisterPack("zh-CN", CreateSimplifiedChinesePack());
                    RegisterPack("zh-TW", CreateTraditionalChinesePack());

                    LoadExternalPacks();
                    sInitialized = true;
                }

                var resolved = ResolveLanguageCode(preferredCode);
                SetLanguage(resolved);
            }

            public static void ReloadExternalPacks()
            {
                sInitialized = false;
                Initialize(sCurrentCode);
            }

            public static void SetLanguage(string code)
            {
                if (string.IsNullOrEmpty(code) || !sPacks.ContainsKey(code))
                    sCurrentCode = "en";
                else
                    sCurrentCode = sCodes.FirstOrDefault(c => c.Equals(code, StringComparison.OrdinalIgnoreCase)) ?? "en";
            }

            public static string T(string key)
            {
                if (string.IsNullOrEmpty(key))
                    return string.Empty;

                if (sPacks.TryGetValue(sCurrentCode, out var pack) && pack.TryGetValue(key, out var value))
                    return value;

                if (sPacks.TryGetValue("en", out var fallback) && fallback.TryGetValue(key, out var enValue))
                    return enValue;

                return key;
            }

            public static string Tf(string key, params object[] args)
            {
                try
                {
                    return string.Format(T(key), args);
                }
                catch
                {
                    return T(key);
                }
            }

            private static string ResolveLanguageCode(string preferredCode)
            {
                if (!string.IsNullOrEmpty(preferredCode) && sPacks.ContainsKey(preferredCode))
                    return preferredCode;

                switch (Application.systemLanguage)
                {
                    case SystemLanguage.ChineseTraditional:
                        return sPacks.ContainsKey("zh-TW") ? "zh-TW" : "en";
                    case SystemLanguage.ChineseSimplified:
                    case SystemLanguage.Chinese:
                        return sPacks.ContainsKey("zh-CN") ? "zh-CN" : "en";
                    default:
                        return "en";
                }
            }

            private static void LoadExternalPacks()
            {
                try
                {
                    var asmDir = Path.GetDirectoryName(typeof(MD3Localization).Assembly.Location);
                    if (string.IsNullOrEmpty(asmDir))
                        return;

                    var locDir = Path.Combine(asmDir, "Localization");
                    if (!Directory.Exists(locDir))
                        return;

                    foreach (var file in Directory.GetFiles(locDir, "*.json"))
                    {
                        try
                        {
                            var code = Path.GetFileNameWithoutExtension(file);
                            if (string.IsNullOrEmpty(code))
                                continue;

                            var text = File.ReadAllText(file);
                            var parsed = text.FromJson<Dictionary<string, string>>();
                            if (parsed != null && parsed.Count > 0)
                            {
                                RegisterPack(code, parsed);
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Log($"Failed to load external localization file '{file}': {ex.Message}");
                        }
                    }
                }
                catch
                {
                }
            }

            private static void RegisterPack(string code, Dictionary<string, string> entries)
            {
                if (sPacks.TryGetValue(code, out var existing))
                {
                    foreach (var kv in entries)
                        existing[kv.Key] = kv.Value;
                    entries = existing;
                }
                else
                {
                    sPacks[code] = new Dictionary<string, string>(entries, StringComparer.Ordinal);
                }

                string displayName = entries.TryGetValue("_langName", out var name) && !string.IsNullOrEmpty(name)
                    ? name
                    : code;

                var idx = sCodes.FindIndex(c => c.Equals(code, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    sNames[idx] = displayName;
                }
                else
                {
                    sCodes.Add(code);
                    sNames.Add(displayName);
                }
            }

            private static Dictionary<string, string> CreateEnglishPack()
            {
                return new Dictionary<string, string>
                {
                    { "_langName", "English" },
                    { "app.title", "Unity Mod Manager" },
                    { "tab.mods", "Mods" },
                    { "tab.logs", "Logs" },
                    { "tab.settings", "Settings" },
                    { "topbar.search", "Search" },
                    { "bottom.save", "Save" },
                    { "bottom.close", "Close" },
                    { "bottom.dragHint", "Ctrl + Drag to move" },
                    { "mods.missing", "{0} (Missing)" },
                    { "mods.inactiveReq", "{0} (Inactive)" },
                    { "mods.outdated", "{0} (Outdated)" },
                    { "mods.managerReq", "Manager-{0}" },
                    { "mods.gameReq", "Game-{0}" },
                    { "mods.debug", "Debug" },
                    { "mods.reload", "Reload" },
                    { "mods.options", "Options" },
                    { "mods.legend.active", "Active" },
                    { "mods.legend.inactive", "Inactive" },
                    { "mods.legend.restart", "Needs restart" },
                    { "mods.legend.error", "Load error" },
                    { "logs.clear", "Clear" },
                    { "logs.openDetailed", "Open detailed log" },
                    { "settings.general", "General" },
                    { "settings.hotkey", "Hotkey (default Ctrl+F10)" },
                    { "settings.ummHotkeyTitle", "UMM Hotkey" },
                    { "settings.checkUpdates", "Check updates" },
                    { "settings.checkUpdates.disabled", "Disabled" },
                    { "settings.checkUpdates.daily", "Once a day" },
                    { "settings.checkUpdates.everytime", "Everytime" },
                    { "settings.showOnStart", "Show this window on startup" },
                    { "settings.no", "No" },
                    { "settings.yes", "Yes" },
                    { "settings.appearance", "Appearance (Material Design 3)" },
                    { "settings.language", "Language" },
                    { "settings.themeMode", "Theme Mode" },
                    { "settings.theme.dark", "Dark" },
                    { "settings.theme.light", "Light" },
                    { "settings.colorPalette", "Color Palette" },
                    { "settings.palette.violet", "Violet" },
                    { "settings.palette.blue", "Blue" },
                    { "settings.palette.teal", "Teal" },
                    { "settings.palette.green", "Green" },
                    { "settings.palette.rose", "Rose" },
                    { "settings.font", "Font" },
                    { "settings.uiScale", "UI Scale" },
                    { "settings.applyFontScale", "Apply Font & Scale" },
                    { "settings.windowSize", "Window Size" },
                    { "settings.width", "Width" },
                    { "settings.height", "Height" },
                    { "settings.applyWindowSize", "Apply Window Size" },
                    { "settings.modsHotkeys", "Mods Hotkeys" },
                    { "settings.modHotkeyBtn", "Hotkey" },
                };
            }

            private static Dictionary<string, string> CreateSimplifiedChinesePack()
            {
                return new Dictionary<string, string>
                {
                    { "_langName", "简体中文" },
                    { "app.title", "Unity Mod Manager" },
                    { "tab.mods", "模组" },
                    { "tab.logs", "日志" },
                    { "tab.settings", "设置" },
                    { "topbar.search", "搜索" },
                    { "bottom.save", "保存" },
                    { "bottom.close", "关闭" },
                    { "bottom.dragHint", "按住 Ctrl 拖动窗口" },
                    { "mods.missing", "{0} (缺失)" },
                    { "mods.inactiveReq", "{0} (未启用)" },
                    { "mods.outdated", "{0} (版本过旧)" },
                    { "mods.managerReq", "需要管理器 {0}" },
                    { "mods.gameReq", "需要游戏版本 {0}" },
                    { "mods.debug", "调试" },
                    { "mods.reload", "重载" },
                    { "mods.options", "选项" },
                    { "mods.legend.active", "已运行" },
                    { "mods.legend.inactive", "未启用" },
                    { "mods.legend.restart", "需要重启" },
                    { "mods.legend.error", "加载出错" },
                    { "logs.clear", "清空" },
                    { "logs.openDetailed", "打开详细日志" },
                    { "settings.general", "常规" },
                    { "settings.hotkey", "快捷键 (默认 Ctrl+F10)" },
                    { "settings.ummHotkeyTitle", "UMM 快捷键" },
                    { "settings.checkUpdates", "检查更新" },
                    { "settings.checkUpdates.disabled", "禁用" },
                    { "settings.checkUpdates.daily", "每天一次" },
                    { "settings.checkUpdates.everytime", "每次启动" },
                    { "settings.showOnStart", "启动时显示此窗口" },
                    { "settings.no", "否" },
                    { "settings.yes", "是" },
                    { "settings.appearance", "外观 (Material Design 3)" },
                    { "settings.language", "界面语言" },
                    { "settings.themeMode", "主题模式" },
                    { "settings.theme.dark", "深色" },
                    { "settings.theme.light", "浅色" },
                    { "settings.colorPalette", "主题色板" },
                    { "settings.palette.violet", "紫罗兰" },
                    { "settings.palette.blue", "海蓝" },
                    { "settings.palette.teal", "青绿" },
                    { "settings.palette.green", "森绿" },
                    { "settings.palette.rose", "玫红" },
                    { "settings.font", "字体" },
                    { "settings.uiScale", "界面缩放" },
                    { "settings.applyFontScale", "应用字体与缩放" },
                    { "settings.windowSize", "窗口大小" },
                    { "settings.width", "宽度" },
                    { "settings.height", "高度" },
                    { "settings.applyWindowSize", "应用窗口大小" },
                    { "settings.modsHotkeys", "模组快捷键" },
                    { "settings.modHotkeyBtn", "快捷键" },
                };
            }

            private static Dictionary<string, string> CreateTraditionalChinesePack()
            {
                return new Dictionary<string, string>
                {
                    { "_langName", "繁體中文" },
                    { "app.title", "Unity Mod Manager" },
                    { "tab.mods", "模組" },
                    { "tab.logs", "日誌" },
                    { "tab.settings", "設定" },
                    { "topbar.search", "搜尋" },
                    { "bottom.save", "儲存" },
                    { "bottom.close", "關閉" },
                    { "bottom.dragHint", "按住 Ctrl 拖曳視窗" },
                    { "mods.missing", "{0} (遺失)" },
                    { "mods.inactiveReq", "{0} (未啟用)" },
                    { "mods.outdated", "{0} (版本過舊)" },
                    { "mods.managerReq", "需要管理器 {0}" },
                    { "mods.gameReq", "需要遊戲版本 {0}" },
                    { "mods.debug", "偵錯" },
                    { "mods.reload", "重新載入" },
                    { "mods.options", "選項" },
                    { "mods.legend.active", "執行中" },
                    { "mods.legend.inactive", "未啟用" },
                    { "mods.legend.restart", "需要重啟" },
                    { "mods.legend.error", "載入錯誤" },
                    { "logs.clear", "清除" },
                    { "logs.openDetailed", "開啟詳細日誌" },
                    { "settings.general", "一般" },
                    { "settings.hotkey", "快捷鍵 (預設 Ctrl+F10)" },
                    { "settings.ummHotkeyTitle", "UMM 快捷鍵" },
                    { "settings.checkUpdates", "檢查更新" },
                    { "settings.checkUpdates.disabled", "停用" },
                    { "settings.checkUpdates.daily", "每日一次" },
                    { "settings.checkUpdates.everytime", "每次啟動" },
                    { "settings.showOnStart", "啟動時顯示此視窗" },
                    { "settings.no", "否" },
                    { "settings.yes", "是" },
                    { "settings.appearance", "外觀 (Material Design 3)" },
                    { "settings.language", "介面語言" },
                    { "settings.themeMode", "主題模式" },
                    { "settings.theme.dark", "深色" },
                    { "settings.theme.light", "淺色" },
                    { "settings.colorPalette", "主題色盤" },
                    { "settings.palette.violet", "紫羅蘭" },
                    { "settings.palette.blue", "海藍" },
                    { "settings.palette.teal", "青綠" },
                    { "settings.palette.green", "森綠" },
                    { "settings.palette.rose", "玫紅" },
                    { "settings.font", "字體" },
                    { "settings.uiScale", "介面縮放" },
                    { "settings.applyFontScale", "套用字體與縮放" },
                    { "settings.windowSize", "視窗大小" },
                    { "settings.width", "寬度" },
                    { "settings.height", "高度" },
                    { "settings.applyWindowSize", "套用視窗大小" },
                    { "settings.modsHotkeys", "模組快捷鍵" },
                    { "settings.modHotkeyBtn", "快捷鍵" },
                };
            }
        }
    }
}
