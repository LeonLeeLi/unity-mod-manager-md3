<p align="center">
  <img src="assets/logo.svg" width="128" height="128" alt="Unity Mod Manager MD3 Logo" />
</p>

<h1 align="center">Unity Mod Manager — Material Design 3</h1>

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

## Upstream & Libraries

Forked from [newman55/unity-mod-manager](https://github.com/newman55/unity-mod-manager) ([Nexus Mods](https://www.nexusmods.com/site/mods/21)).

- [Avalonia UI](https://avaloniaui.net/) & [Material.Avalonia](https://github.com/AvaloniaCommunity/Material.Avalonia)
- [Harmony](https://github.com/pardeike/Harmony/wiki/Utilities)
- [UnityDoorstop](https://github.com/NeighTools/UnityDoorstop)
- [dnlib](https://github.com/0xd4d/dnlib)
- [Json.NET](https://www.newtonsoft.com/json)
- [TinyJson](https://github.com/zanders3/json)
