# Adding Custom In-Game Languages

`UnityModManager` (MD3) ships with built-in translations for:
- `en` (English)
- `zh-CN` (简体中文)
- `zh-TW` (繁體中文)

To add a new language (or override existing strings) without recompiling `UnityModManager.dll`:

1. Create a `Localization` folder next to `UnityModManager.dll` (i.e. `<Game>_Data/Managed/UnityModManager/Localization/`).
2. Add a `<lang-code>.json` file (for example `ja.json` or `ko.json`) containing `_langName` and any keys from `MD3Localization.cs`:

```json
{
  "_langName": "日本語",
  "tab.mods": "Mod",
  "tab.logs": "ログ",
  "tab.settings": "設定",
  "bottom.save": "保存",
  "bottom.close": "閉じる"
}
```

Any omitted keys automatically fall back to English (`en`).
