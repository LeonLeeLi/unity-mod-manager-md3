<p align="center">
  <img src="assets/logo.svg" width="128" height="128" alt="Unity Mod Manager MD3 Logo" />
</p>

<h1 align="center">Unity Mod Manager — Material Design 3</h1>

<p align="center">
  <strong>English</strong> | <a href="README_zh-CN.md">简体中文</a>
</p>

<p align="center">
  A Material Design 3 redesign of <strong>Unity Mod Manager</strong> with a native cross-platform <strong>Linux &amp; Windows</strong> desktop installer and full Linux / Unity 6 font compatibility.
</p>

<p align="center">
  <a href="https://github.com/LeonLeeLi/unity-mod-manager-md3/releases/latest">
    <img src="https://img.shields.io/github/v/release/LeonLeeLi/unity-mod-manager-md3?style=for-the-badge&color=6750A4" alt="Latest Release" />
  </a>
  <a href="https://github.com/LeonLeeLi/unity-mod-manager-md3/actions/workflows/release.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/LeonLeeLi/unity-mod-manager-md3/release.yml?style=for-the-badge" alt="Build Status" />
  </a>
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-4FD8EB?style=for-the-badge" alt="MIT License" />
  </a>
</p>

---

## Highlights

### In-Game MD3 Overlay (`UnityModManager.dll`)
- **Material Design 3 Visual System**: Procedural SDF anti-aliased rounded 9-slice cards, pill buttons (Filled / Tonal / Outlined), MD3 switches, sliders, segmented navigation tabs, status dots, and semantic log coloring.
- **Live Theme & Palette Switching**: Switch between **Dark / Light** mode and **5 MD3 color palettes** (*Violet, Blue, Teal, Green, Rose*) directly in **Settings → Appearance**, persisted in `Params.xml`.
- **100% Third-Party Mod Compatibility**: Built on Unity IMGUI (`net35`), upgrading `GUI.skin` automatically so existing mods' `OnGUI()` panels blend in seamlessly.
- **Linux & Unity 6 Font Fix**: Validates OS dynamic fonts for glyph rendering and automatically falls back to preferred Regular fonts or Unity's built-in font (`Default` / `LegacyRuntime.ttf`), preventing blank text in Unity 6 / Steam Linux Runtime containers.

### Native Linux & Windows MD3 Installer (`UnityModManagerInstaller`)
- Built with **Avalonia UI 11 + Material.Avalonia + dnlib**, running natively on **Linux (X11 / Wayland)** and **Windows**.
- **Automatic SteamLibrary Detection**: Parses `libraryfolders.vdf` on Linux & Windows to auto-locate `*_Data/Managed` directories.
- **Safe Assembly Injection & Restore**: Injects `UnityModManagerStarter` referencing the target game's own `corlib` (`netstandard` / `mscorlib`), with automatic `.original_` backup and one-click restore.
- **Built-in Mod Manager**: Drag-and-drop `.zip` mod installation, enable/disable toggles, uninstall, and game `Log.txt` viewer.

---

## Download & Install

Grab the package for your platform from [GitHub Releases](https://github.com/LeonLeeLi/unity-mod-manager-md3/releases/latest):

- **Arch Linux / CachyOS / Manjaro**:
  ```bash
  sudo pacman -U unity-mod-manager-md3-*-x86_64.pkg.tar.zst
  ```
- **Debian / Ubuntu**:
  ```bash
  sudo apt install ./unity-mod-manager-md3_*_amd64.deb
  ```
- **Fedora / RHEL / openSUSE**:
  ```bash
  sudo dnf install ./unity-mod-manager-md3-*.x86_64.rpm
  ```
- **Universal Linux (AppImage)**:
  ```bash
  chmod +x UnityModManager-MD3-*-x86_64.AppImage
  ./UnityModManager-MD3-*-x86_64.AppImage
  ```
- **Windows**: Run `UnityModManager-MD3-*-win-x64-setup.exe`.
- **Manual In-Game DLL Only**: Extract `UnityModManager-MD3-*-ingame-dll.zip` into `<Game>_Data/Managed/UnityModManager/`.

---

## Contributing Translations (i18n)

Both the **Desktop Installer** (`UnityModManagerInstaller`) and the **In-Game MD3 Overlay** (`UnityModManager.dll`) support extensible JSON-based localization. Currently built-in languages are **English (`en`)**, **Simplified Chinese (`zh-CN`)**, and **Traditional Chinese (`zh-TW`)**.

### 1. Desktop Installer Translations
1. Copy [`UnityModManagerInstaller/Localization/en.json`](UnityModManagerInstaller/Localization/en.json) to `UnityModManagerInstaller/Localization/<lang-code>.json` (e.g., `ja.json`, `ko.json`, `ru.json`).
2. Set `"_langName"` to the native display name of your language (e.g., `"日本語"`, `"한국어"`), and translate all values while preserving format placeholders such as `{0}` and `{1}`.
3. **Test without rebuilding**: Drop your `<lang-code>.json` into a `Localization/` folder next to `UnityModManagerInstaller` and restart the app — it will be discovered automatically.
4. Submit a Pull Request adding your file under `UnityModManagerInstaller/Localization/` and register the code in `LocalizationService.cs` if you want it bundled by default.

### 2. In-Game MD3 Overlay Translations
1. **Test without rebuilding**: Create a `Localization/` folder next to `UnityModManager.dll` (i.e. `<Game>_Data/Managed/UnityModManager/Localization/`) and place `<lang-code>.json` inside:
   ```json
   {
     "_langName": "日本語",
     "app.title": "Unity Mod Manager",
     "tab.mods": "Mod",
     "tab.logs": "ログ",
     "tab.settings": "設定",
     "bottom.save": "保存",
     "bottom.close": "閉じる"
   }
   ```
   See [`UnityModManager/MD3Localization.cs`](UnityModManager/MD3Localization.cs) (`CreateEnglishPack`) for the full list of keys, and [`UnityModManager/Localization/README.md`](UnityModManager/Localization/README.md) for details.
2. Any missing keys automatically fall back to English (`en`).
3. Save files as **UTF-8 (without BOM)** and open a Pull Request to include your language pack in the repository.

---

## Upstream & Libraries

Forked from [newman55/unity-mod-manager](https://github.com/newman55/unity-mod-manager) ([Nexus Mods](https://www.nexusmods.com/site/mods/21)).

- [Avalonia UI](https://avaloniaui.net/) & [Material.Avalonia](https://github.com/AvaloniaCommunity/Material.Avalonia)
- [Harmony](https://github.com/pardeike/Harmony/wiki/Utilities)
- [UnityDoorstop](https://github.com/NeighTools/UnityDoorstop)
- [dnlib](https://github.com/0xd4d/dnlib)
- [Json.NET](https://www.newtonsoft.com/json)
- [TinyJson](https://github.com/zanders3/json)
