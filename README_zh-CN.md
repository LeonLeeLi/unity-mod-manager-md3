<p align="center">
  <img src="assets/logo.svg" width="128" height="128" alt="Unity Mod Manager MD3 Logo" />
</p>

<h1 align="center">Unity Mod Manager — Material Design 3</h1>

<p align="center">
  <a href="README.md">English</a> | <strong>简体中文</strong>
</p>

<p align="center">
  基于 <strong>Material Design 3</strong> 全面重写的 <strong>Unity Mod Manager</strong>，提供原生跨平台 <strong>Linux &amp; Windows</strong> 桌面安装器，彻底解决 Linux / Unity 6 字体渲染问题，并支持前后端分离的双通道自动更新与可扩展多语言。
</p>

<p align="center">
  <a href="https://github.com/LeonLeeLi/unity-mod-manager-md3/releases/latest">
    <img src="https://img.shields.io/github/v/release/LeonLeeLi/unity-mod-manager-md3?style=for-the-badge&color=6750A4" alt="最新版本" />
  </a>
  <a href="https://github.com/LeonLeeLi/unity-mod-manager-md3/actions/workflows/release.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/LeonLeeLi/unity-mod-manager-md3/release.yml?style=for-the-badge" alt="构建状态" />
  </a>
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-4FD8EB?style=for-the-badge" alt="MIT 协议" />
  </a>
</p>

---

## 核心特性

### 游戏内 MD3 覆盖层（`UnityModManager.dll`）
- **Material Design 3 视觉体系**：程序化 SDF 抗锯齿圆角 9-slice 卡片、胶囊按钮（Filled / Tonal / Outlined）、MD3 开关（Switch）、滑块（Slider）、分段导航栏、状态指示点及语义着色日志面板。
- **实时主题与多语言切换**：可在游戏内 **设置 → 外观 (Material Design 3)** 中实时切换 **深色 / 浅色模式**、**5 套 MD3 色板**（紫罗兰 / 海蓝 / 青绿 / 森绿 / 玫红）以及 **English / 简体中文 / 繁體中文**（配置持久化保存至 `Params.xml`）。
- **100% 兼容现有第三方 Mod**：基于 Unity IMGUI（`net35`）重构并统一升级 `GUI.skin`，所有现有第三方 Mod 的 `OnGUI()` 设置面板均可无缝融入 MD3 外观。
- **Linux / Unity 6 字体修复与中文适配**：自动验证动态系统字体字形，自动回退至首选 `Regular` 字体或 Unity 内置字体（`Default` / `LegacyRuntime.ttf`），并在中文界面下自动适配支持 CJK 的系统字体，彻底告别空白文字与每帧刷屏报错。

### 原生 Linux & Windows 桌面安装器（`UnityModManagerInstaller`）
- 基于 **Avalonia UI 11 + Material.Avalonia + dnlib** 构建，原生运行于 **Linux (X11 / Wayland)** 与 **Windows**。
- **前后端分离与双通道更新**：
  - 支持一键安装/更新 **MD3 Nightly 通道**（`md3-nightly`）或 **上游原版 Legacy 通道**（`legacy-latest`，每日自动同步并编译 `newman55/unity-mod-manager`）。
  - 自动识别游戏内已安装的通道并检查对应通道更新（支持在界面随时关闭自动检查或手动检查）。
- **自动扫描 SteamLibrary**：自动解析 Linux / Windows 上的 `libraryfolders.vdf`，一键定位 `*_Data/Managed` 目录。
- **安全注入与一键还原**：基于 `dnlib` 精准引用目标游戏自身的 `corlib`（`netstandard` / `mscorlib`）完成注入，自动生成 `.original_` 备份并支持一键还原。
- **内置模组管理**：支持拖拽 `.zip` 安装 Mod、启停开关、卸载以及查看游戏 `Log.txt`。

---

## 下载与安装

前往 [GitHub Releases](https://github.com/LeonLeeLi/unity-mod-manager-md3/releases/latest) 下载对应平台的安装包：

- **Arch Linux / CachyOS / Manjaro**：
  ```bash
  sudo pacman -U unity-mod-manager-md3-*-x86_64.pkg.tar.zst
  ```
- **Debian / Ubuntu**：
  ```bash
  sudo apt install ./unity-mod-manager-md3_*_amd64.deb
  ```
- **Fedora / RHEL / openSUSE**：
  ```bash
  sudo dnf install ./unity-mod-manager-md3-*.x86_64.rpm
  ```
- **通用 Linux（AppImage）**：
  ```bash
  chmod +x UnityModManager-MD3-*-x86_64.AppImage
  ./UnityModManager-MD3-*-x86_64.AppImage
  ```
- **Windows**：直接运行 `UnityModManager-MD3-*-win-x64-setup.exe`。
- **仅手动替换游戏内 DLL**：解压 `UnityModManager-MD3-*-ingame-dll.zip` 至 `<游戏目录>_Data/Managed/UnityModManager/` 即可。

---

## 翻译贡献指南（i18n）

**桌面安装器（`UnityModManagerInstaller`）** 与 **游戏内 MD3 覆盖层（`UnityModManager.dll`）** 均采用可扩展的 JSON 语言包架构。当前内置 **English (`en`)**、**简体中文 (`zh-CN`)** 与 **繁體中文 (`zh-TW`)**。

### 1. 桌面安装器翻译
1. 复制 [`UnityModManagerInstaller/Localization/en.json`](UnityModManagerInstaller/Localization/en.json) 为 `UnityModManagerInstaller/Localization/<语言代码>.json`（例如 `ja.json`、`ko.json`、`ru.json`）。
2. 将 `"_langName"` 修改为该语言的本地显示名称（如 `"日本語"`、`"한국어"`），翻译所有文案并保留 `{0}`、`{1}` 等格式化占位符。
3. **免编译本地测试**：将你的 `<语言代码>.json` 放入 `UnityModManagerInstaller` 可执行文件同级的 `Localization/` 目录下，重启安装器即可自动识别并切换。
4. 确认无误后提交 Pull Request，将语言包放入 `UnityModManagerInstaller/Localization/`（如需默认内置，可一并在 `LocalizationService.cs` 中注册该语言代码）。

### 2. 游戏内 MD3 覆盖层翻译
1. **免编译本地测试**：在 `UnityModManager.dll` 同级创建 `Localization/` 目录（即 `<游戏目录>_Data/Managed/UnityModManager/Localization/`），放入 `<语言代码>.json`：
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
   完整键值列表请参考 [`UnityModManager/MD3Localization.cs`](UnityModManager/MD3Localization.cs) 中的 `CreateEnglishPack`，更多说明见 [`UnityModManager/Localization/README.md`](UnityModManager/Localization/README.md)。
2. 未翻译或省略的键会自动回退至英文（`en`），不会报错或显示空白。
3. 请以 **UTF-8（无 BOM）** 编码保存文件，欢迎提交 Pull Request 贡献你的语言包。

---

## 上游项目与开源依赖

本项目 Fork 自 [newman55/unity-mod-manager](https://github.com/newman55/unity-mod-manager)（[Nexus Mods 主页](https://www.nexusmods.com/site/mods/21)）。

- [Avalonia UI](https://avaloniaui.net/) & [Material.Avalonia](https://github.com/AvaloniaCommunity/Material.Avalonia)
- [Harmony](https://github.com/pardeike/Harmony/wiki/Utilities)
- [UnityDoorstop](https://github.com/NeighTools/UnityDoorstop)
- [dnlib](https://github.com/0xd4d/dnlib)
- [Json.NET](https://www.newtonsoft.com/json)
- [TinyJson](https://github.com/zanders3/json)
