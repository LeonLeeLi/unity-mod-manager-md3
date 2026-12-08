using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using HarmonyLib;

namespace UnityModManagerNet
{
    public partial class UnityModManager
    {
        public partial class UI : MonoBehaviour
        {
            internal static bool Load()
            {
                if (Instance) return true;

                try
                {
                    new GameObject(typeof(UI).FullName, typeof(UI));

                    return true;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }

                return false;
            }

            private static UI mInstance = null;

            public static UI Instance
            {
                get { return mInstance; }
            }

            public static GUIStyle window = null;
            public static GUIStyle h1 = null;
            public static GUIStyle h2 = null;
            public static GUIStyle bold = null;
            /// <summary>
            /// [0.13.1]
            /// </summary>
            public static GUIStyle button = null;
            private static GUIStyle settings = null;
            private static GUIStyle status = null;
            private static GUIStyle www = null;
            private static GUIStyle updates = null;
            private static GUIStyle question = null;

            private static GUIStyle tooltipBox = null;

            private static GUIStyle md3Card = null;
            private static GUIStyle md3CardNested = null;
            private static GUIStyle md3LogSurface = null;
            private static GUIStyle md3FilledButton = null;
            private static GUIStyle md3TonalButton = null;
            private static GUIStyle md3OutlinedButton = null;
            private static GUIStyle md3TabActive = null;
            private static GUIStyle md3TabNormal = null;
            private static GUIStyle md3Chip = null;
            private static GUIStyle md3ChipError = null;
            private static GUIStyle md3Switch = null;
            private static GUIStyle md3SearchField = null;
            private static GUIStyle md3Subtitle = null;
            private static GUIStyle md3SectionTitle = null;

            private MD3Theme.ColorScheme mTheme;
            private bool mThemeChanged = false;

            private bool mFirstLaunched = false;
            private bool mInit = false;

            private bool mOpened = false;
            public bool Opened { get { return mOpened; } }

            private Rect mWindowRect = new Rect(0, 0, 0, 0);
            private Vector2 mWindowSize = Vector2.zero;
            private Vector2 mExpectedWindowSize = Vector2.zero;
            private Resolution mCurrentResolution;

            private GUIContent mTooltip = null;

            private float mUIScale = 1f;
            private float mExpectedUIScale = 1f;
            private bool mUIScaleChanged;

            private const string DefaultBuiltinFontName = "Default";
            private static readonly string[] mPreferredFonts = new string[]
            {
                "Arial",
                "Liberation Sans",
                "Noto Sans",
                "Segoe UI",
                "Helvetica",
                "Ubuntu",
                "Cantarell",
                "Verdana",
                "Tahoma",
            };

            private static readonly string[] mPreferredCjkFonts = new string[]
            {
                "Microsoft YaHei",
                "Noto Sans CJK SC",
                "Noto Sans CJK TC",
                "Source Han Sans SC",
                "Source Han Sans TC",
                "PingFang SC",
                "WenQuanYi Zen Hei",
                "SimHei",
                "Droid Sans Fallback",
            };

            private string[] mOSfonts = null;
            private string mDefaultFont = "Arial";
            private int mSelectedFont;
            private int mSelectedLanguage;
            private Font mDefaultSkinFont = null;
            private string mModFilter = "";

            public int globalFontSize = 13;

            private void Awake()
            {
                Logger.Log("Spawning.");

                mInstance = this;
                DontDestroyOnLoad(this);
                MD3Localization.Initialize(Params.UILanguage);
                Params.UILanguage = MD3Localization.CurrentCode;
                mSelectedLanguage = MD3Localization.CurrentIndex;

                mWindowSize = ClampWindowSize(new Vector2(Params.WindowWidth, Params.WindowHeight));
                mExpectedWindowSize = mWindowSize;
                mUIScale = Mathf.Clamp(Params.UIScale, 0.5f, 5f);
                mExpectedUIScale = mUIScale;
                Textures.Init();

                var osFonts = Font.GetOSInstalledFontNames() ?? new string[0];
                mOSfonts = new string[] { DefaultBuiltinFontName }.Concat(osFonts).ToArray();
                if (osFonts.Length == 0)
                {
                    Logger.Log("No OS fonts reported by Unity; falling back to built-in default font.");
                    Params.UIFont = DefaultBuiltinFontName;
                    mSelectedFont = 0;
                }
                else
                {
                    if (string.IsNullOrEmpty(Params.UIFont))
                        Params.UIFont = FindPreferredOSFont(osFonts) ?? DefaultBuiltinFontName;
                    if (!mOSfonts.Contains(Params.UIFont))
                        Params.UIFont = FindPreferredOSFont(osFonts) ?? DefaultBuiltinFontName;

                    mSelectedFont = Array.IndexOf(mOSfonts, Params.UIFont);
                    if (mSelectedFont < 0)
                        mSelectedFont = 0;
                }

                var harmony = new HarmonyLib.Harmony("UnityModManager.UI");
                var original = typeof(Screen).GetMethod("set_lockCursor");
                var prefix = typeof(Screen_lockCursor_Patch).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
                harmony.Patch(original, new HarmonyMethod(prefix));
            }

            private void Start()
            {
                CalculateWindowPos();
                if (string.IsNullOrEmpty(Config.UIStartingPoint))
                {
                    FirstLaunch();
                }
                if (Params.CheckUpdates == 2 || Params.CheckUpdates == 1 && Params.LastUpdateCheck.DayOfYear != DateTime.Now.DayOfYear)
                {
                    CheckModUpdates();
                }
            }

            private void OnDestroy()
            {
                Logger.Log("Destroying when exit.");
                SaveSettingsAndParams();
                MD3Graphics.DisposeAll();
                Logger.WriteBuffers();
            }

            private void Update()
            {
                if (Opened)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }

                try
                {
                    KeyBinding.BindKeyboard();
                }
                catch (Exception e)
                {
                    Logger.LogException("BindKeyboard", e);
                }

                var deltaTime = Time.deltaTime;
                foreach (var mod in modEntries)
                {
                    if (mod.Active && mod.OnUpdate != null)
                    {
                        try
                        {
                            mod.OnUpdate.Invoke(mod, deltaTime);
                        }
                        catch (Exception e)
                        {
                            mod.Logger.LogException("OnUpdate", e);
                        }
                    }
                }

                if (Params.Hotkey.Up() || Param.DefaultHotkey.Up())
                {
                    ToggleWindow();
                }

                if (mOpened && Param.EscapeHotkey.Up())
                {
                    ToggleWindow();
                }

                foreach (var mod in modEntries)
                {
                    if (mod.Active && mod.Hotkey.Up())
                    {
                        if (tabId == 0 && mOpened == true && mModFilter == mod.Info.DisplayName)
                        {
                            ToggleWindow(false);
                        }
                        else
                        {
                            tabId = 0;
                            mModFilter = mod.Info.DisplayName;
                            ToggleWindow(true);
                            var index = modEntries.FindIndex(x => x.Info.Id == mod.Info.Id);
                            if (index >= 0 && ShowModSettings != index)
                            {
                                ShowModSettings = index;
                            }
                        }
                        
                        break;
                    }
                }
            }

            private void FixedUpdate()
            {
                var deltaTime = Time.fixedDeltaTime;
                foreach (var mod in modEntries)
                {
                    if (mod.Active && mod.OnFixedUpdate != null)
                    {
                        try
                        {
                            mod.OnFixedUpdate.Invoke(mod, deltaTime);
                        }
                        catch (Exception e)
                        {
                            mod.Logger.LogException("OnFixedUpdate", e);
                        }
                    }
                }
            }

            private void LateUpdate()
            {
                var deltaTime = Time.deltaTime;
                foreach (var mod in modEntries)
                {
                    if (mod.Active && mod.OnLateUpdate != null)
                    {
                        try
                        {
                            mod.OnLateUpdate.Invoke(mod, deltaTime);
                        }
                        catch (Exception e)
                        {
                            mod.Logger.LogException("OnLateUpdate", e);
                        }
                    }
                }

                Logger.Watcher(deltaTime);
            }

            private void PrepareGUI()
            {
                window = new GUIStyle();
                window.name = "umm window";

                h1 = new GUIStyle();
                h1.name = "umm h1";
                h1.fontStyle = FontStyle.Bold;
                h1.alignment = TextAnchor.MiddleLeft;
                h1.clipping = TextClipping.Overflow;

                h2 = new GUIStyle();
                h2.name = "umm h2";
                h2.fontStyle = FontStyle.Bold;
                h2.clipping = TextClipping.Overflow;

                bold = new GUIStyle(GUI.skin.label);
                bold.name = "umm bold";
                bold.fontStyle = FontStyle.Bold;
                bold.clipping = TextClipping.Overflow;

                button = new GUIStyle(GUI.skin.button);
                button.name = "umm button";
                button.clipping = TextClipping.Overflow;

                settings = new GUIStyle();
                settings.alignment = TextAnchor.MiddleCenter;
                settings.stretchHeight = true;

                status = new GUIStyle();
                status.alignment = TextAnchor.MiddleCenter;
                status.stretchHeight = true;

                www = new GUIStyle();
                www.alignment = TextAnchor.MiddleCenter;
                www.stretchHeight = true;

                updates = new GUIStyle();
                updates.alignment = TextAnchor.MiddleCenter;
                updates.stretchHeight = true;

                question = new GUIStyle();

                tooltipBox = new GUIStyle();
                tooltipBox.alignment = TextAnchor.MiddleCenter;
                tooltipBox.richText = true;

                md3Card = new GUIStyle();
                md3CardNested = new GUIStyle();
                md3LogSurface = new GUIStyle();
                md3FilledButton = new GUIStyle();
                md3TonalButton = new GUIStyle();
                md3OutlinedButton = new GUIStyle();
                md3TabActive = new GUIStyle();
                md3TabNormal = new GUIStyle();
                md3Chip = new GUIStyle();
                md3ChipError = new GUIStyle();
                md3Switch = new GUIStyle();
                md3SearchField = new GUIStyle(GUI.skin.textField);
                md3Subtitle = new GUIStyle(GUI.skin.label);
                md3SectionTitle = new GUIStyle(GUI.skin.label);
            }

            private void ApplyMD3Theme(int scaledFontSize, bool usingBuiltinFont)
            {
                mTheme = MD3Theme.GetScheme(Params.UITheme, Params.UIColorScheme);
                MD3Graphics.Rebuild(mTheme);

                var s = mTheme;
                var styleFontSize = usingBuiltinFont ? scaledFontSize : 0;

                // Base GUI.skin styles (inherited by third-party mods' OnGUI)
                GUI.skin.label.normal.textColor = s.OnSurface;
                GUI.skin.label.hover.textColor = s.OnSurface;
                GUI.skin.label.fontSize = styleFontSize;
                GUI.skin.label.richText = true;

                GUI.skin.box.normal.background = MD3Graphics.CardBg;
                GUI.skin.box.normal.textColor = s.OnSurface;
                GUI.skin.box.border = new RectOffset(14, 14, 14, 14);
                GUI.skin.box.padding = RectOffset(Scale(10), Scale(8));
                GUI.skin.box.margin = RectOffset(Scale(2), Scale(4));
                GUI.skin.box.fontSize = styleFontSize;

                GUI.skin.button.normal.background = MD3Graphics.TonalBtnNormal;
                GUI.skin.button.hover.background = MD3Graphics.TonalBtnHover;
                GUI.skin.button.active.background = MD3Graphics.TonalBtnActive;
                GUI.skin.button.onNormal.background = MD3Graphics.FilledBtnNormal;
                GUI.skin.button.onHover.background = MD3Graphics.FilledBtnHover;
                GUI.skin.button.onActive.background = MD3Graphics.FilledBtnActive;
                GUI.skin.button.normal.textColor = s.OnSecondaryContainer;
                GUI.skin.button.hover.textColor = s.OnSecondaryContainer;
                GUI.skin.button.active.textColor = s.OnSecondaryContainer;
                GUI.skin.button.onNormal.textColor = s.OnPrimary;
                GUI.skin.button.onHover.textColor = s.OnPrimary;
                GUI.skin.button.onActive.textColor = s.OnPrimary;
                GUI.skin.button.border = new RectOffset(16, 16, 16, 16);
                GUI.skin.button.padding = RectOffset(Scale(14), Scale(5));
                GUI.skin.button.alignment = TextAnchor.MiddleCenter;
                GUI.skin.button.fontSize = styleFontSize;

                GUI.skin.toggle.normal.textColor = s.OnSurface;
                GUI.skin.toggle.hover.textColor = s.Primary;
                GUI.skin.toggle.active.textColor = s.Primary;
                GUI.skin.toggle.onNormal.textColor = s.Primary;
                GUI.skin.toggle.onHover.textColor = s.Primary;
                GUI.skin.toggle.onActive.textColor = s.Primary;
                GUI.skin.toggle.fontSize = styleFontSize;

                GUI.skin.textField.normal.background = MD3Graphics.TextFieldNormal;
                GUI.skin.textField.hover.background = MD3Graphics.TextFieldNormal;
                GUI.skin.textField.focused.background = MD3Graphics.TextFieldFocused;
                GUI.skin.textField.active.background = MD3Graphics.TextFieldFocused;
                GUI.skin.textField.normal.textColor = s.OnSurface;
                GUI.skin.textField.hover.textColor = s.OnSurface;
                GUI.skin.textField.focused.textColor = s.OnSurface;
                GUI.skin.textField.active.textColor = s.OnSurface;
                GUI.skin.textField.border = new RectOffset(10, 10, 10, 10);
                GUI.skin.textField.padding = RectOffset(Scale(10), Scale(5));
                GUI.skin.textField.fontSize = styleFontSize;

                GUI.skin.textArea.normal.background = MD3Graphics.TextFieldNormal;
                GUI.skin.textArea.focused.background = MD3Graphics.TextFieldFocused;
                GUI.skin.textArea.normal.textColor = s.OnSurface;
                GUI.skin.textArea.focused.textColor = s.OnSurface;
                GUI.skin.textArea.border = new RectOffset(10, 10, 10, 10);
                GUI.skin.textArea.padding = RectOffset(Scale(10), Scale(6));
                GUI.skin.textArea.fontSize = styleFontSize;

                GUI.skin.horizontalSlider.normal.background = MD3Graphics.SliderTrack;
                GUI.skin.horizontalSlider.border = new RectOffset(6, 6, 4, 4);
                GUI.skin.horizontalSlider.fixedHeight = Scale(8);
                GUI.skin.horizontalSlider.padding = new RectOffset(0, 0, 0, 0);
                GUI.skin.horizontalSlider.margin = RectOffset(Scale(6), Scale(8));

                GUI.skin.horizontalSliderThumb.normal.background = MD3Graphics.SliderThumbNormal;
                GUI.skin.horizontalSliderThumb.hover.background = MD3Graphics.SliderThumbHover;
                GUI.skin.horizontalSliderThumb.active.background = MD3Graphics.SliderThumbHover;
                GUI.skin.horizontalSliderThumb.border = new RectOffset(0, 0, 0, 0);
                GUI.skin.horizontalSliderThumb.fixedWidth = Scale(16);
                GUI.skin.horizontalSliderThumb.fixedHeight = Scale(16);
                GUI.skin.horizontalSliderThumb.padding = new RectOffset(0, 0, 0, 0);
                GUI.skin.horizontalSliderThumb.margin = new RectOffset(0, 0, -Scale(4), 0);

                GUI.skin.verticalScrollbar.normal.background = MD3Graphics.ScrollbarTrack;
                GUI.skin.verticalScrollbar.border = new RectOffset(6, 6, 6, 6);
                GUI.skin.verticalScrollbar.fixedWidth = Scale(10);
                GUI.skin.verticalScrollbarThumb.normal.background = MD3Graphics.ScrollbarThumbNormal;
                GUI.skin.verticalScrollbarThumb.hover.background = MD3Graphics.ScrollbarThumbHover;
                GUI.skin.verticalScrollbarThumb.active.background = MD3Graphics.ScrollbarThumbHover;
                GUI.skin.verticalScrollbarThumb.border = new RectOffset(5, 5, 5, 5);
                GUI.skin.verticalScrollbarThumb.fixedWidth = Scale(10);

                GUI.skin.horizontalScrollbar.normal.background = MD3Graphics.ScrollbarTrack;
                GUI.skin.horizontalScrollbar.border = new RectOffset(6, 6, 6, 6);
                GUI.skin.horizontalScrollbar.fixedHeight = Scale(10);
                GUI.skin.horizontalScrollbarThumb.normal.background = MD3Graphics.ScrollbarThumbNormal;
                GUI.skin.horizontalScrollbarThumb.hover.background = MD3Graphics.ScrollbarThumbHover;
                GUI.skin.horizontalScrollbarThumb.active.background = MD3Graphics.ScrollbarThumbHover;
                GUI.skin.horizontalScrollbarThumb.border = new RectOffset(5, 5, 5, 5);
                GUI.skin.horizontalScrollbarThumb.fixedHeight = Scale(10);

                // UMM Window & Typography
                window.normal.background = MD3Graphics.WindowBg;
                window.onNormal.background = MD3Graphics.WindowBg;
                window.border = new RectOffset(18, 18, 18, 18);
                window.padding = RectOffset(Scale(16), Scale(14));

                h1.normal.textColor = s.OnSurface;
                h1.fontSize = Scale(18);
                h1.margin = RectOffset(0, Scale(2));

                h2.normal.textColor = s.Primary;
                h2.fontSize = Scale(13);
                h2.margin = RectOffset(0, Scale(4));

                bold.normal.textColor = s.OnSurface;
                bold.fontSize = styleFontSize;

                md3Subtitle.normal.textColor = s.OnSurfaceVariant;
                md3Subtitle.fontSize = Scale(11);
                md3Subtitle.alignment = TextAnchor.MiddleLeft;

                md3SectionTitle.normal.textColor = s.Primary;
                md3SectionTitle.fontStyle = FontStyle.Bold;
                md3SectionTitle.fontSize = Scale(13);
                md3SectionTitle.margin = new RectOffset(0, 0, 0, Scale(6));

                // MD3 Cards & Surfaces
                md3Card.normal.background = MD3Graphics.CardBg;
                md3Card.border = new RectOffset(14, 14, 14, 14);
                md3Card.padding = RectOffset(Scale(14), Scale(10));
                md3Card.margin = new RectOffset(Scale(2), Scale(2), Scale(4), Scale(4));

                md3CardNested.normal.background = MD3Graphics.CardNestedBg;
                md3CardNested.border = new RectOffset(12, 12, 12, 12);
                md3CardNested.padding = RectOffset(Scale(12), Scale(10));
                md3CardNested.margin = new RectOffset(0, 0, Scale(8), Scale(2));

                md3LogSurface.normal.background = MD3Graphics.LogSurfaceBg;
                md3LogSurface.border = new RectOffset(12, 12, 12, 12);
                md3LogSurface.padding = RectOffset(Scale(12), Scale(10));
                md3LogSurface.margin = RectOffset(Scale(2), Scale(4));

                // MD3 Buttons
                md3FilledButton.normal.background = MD3Graphics.FilledBtnNormal;
                md3FilledButton.hover.background = MD3Graphics.FilledBtnHover;
                md3FilledButton.active.background = MD3Graphics.FilledBtnActive;
                md3FilledButton.normal.textColor = s.OnPrimary;
                md3FilledButton.hover.textColor = s.OnPrimary;
                md3FilledButton.active.textColor = s.OnPrimary;
                md3FilledButton.border = new RectOffset(16, 16, 16, 16);
                md3FilledButton.padding = RectOffset(Scale(20), Scale(7));
                md3FilledButton.margin = RectOffset(Scale(4), Scale(2));
                md3FilledButton.alignment = TextAnchor.MiddleCenter;
                md3FilledButton.fontStyle = FontStyle.Bold;
                md3FilledButton.fontSize = Scale(13);

                md3TonalButton.normal.background = MD3Graphics.TonalBtnNormal;
                md3TonalButton.hover.background = MD3Graphics.TonalBtnHover;
                md3TonalButton.active.background = MD3Graphics.TonalBtnActive;
                md3TonalButton.normal.textColor = s.OnSecondaryContainer;
                md3TonalButton.hover.textColor = s.OnSecondaryContainer;
                md3TonalButton.active.textColor = s.OnSecondaryContainer;
                md3TonalButton.border = new RectOffset(16, 16, 16, 16);
                md3TonalButton.padding = RectOffset(Scale(16), Scale(7));
                md3TonalButton.margin = RectOffset(Scale(4), Scale(2));
                md3TonalButton.alignment = TextAnchor.MiddleCenter;
                md3TonalButton.fontSize = Scale(13);

                md3OutlinedButton.normal.background = MD3Graphics.OutlinedBtnNormal;
                md3OutlinedButton.hover.background = MD3Graphics.OutlinedBtnHover;
                md3OutlinedButton.active.background = MD3Graphics.OutlinedBtnActive;
                md3OutlinedButton.normal.textColor = s.Primary;
                md3OutlinedButton.hover.textColor = s.Primary;
                md3OutlinedButton.active.textColor = s.Primary;
                md3OutlinedButton.border = new RectOffset(16, 16, 16, 16);
                md3OutlinedButton.padding = RectOffset(Scale(16), Scale(7));
                md3OutlinedButton.margin = RectOffset(Scale(4), Scale(2));
                md3OutlinedButton.alignment = TextAnchor.MiddleCenter;
                md3OutlinedButton.fontSize = Scale(13);

                // Keep public `button` style aligned with MD3 Tonal Button for backward compatibility
                button.normal.background = MD3Graphics.TonalBtnNormal;
                button.hover.background = MD3Graphics.TonalBtnHover;
                button.active.background = MD3Graphics.TonalBtnActive;
                button.onNormal.background = MD3Graphics.FilledBtnNormal;
                button.onHover.background = MD3Graphics.FilledBtnHover;
                button.onActive.background = MD3Graphics.FilledBtnActive;
                button.normal.textColor = s.OnSecondaryContainer;
                button.hover.textColor = s.OnSecondaryContainer;
                button.active.textColor = s.OnSecondaryContainer;
                button.onNormal.textColor = s.OnPrimary;
                button.onHover.textColor = s.OnPrimary;
                button.onActive.textColor = s.OnPrimary;
                button.border = new RectOffset(16, 16, 16, 16);
                button.fontSize = Scale(13);
                button.padding = RectOffset(Scale(18), Scale(6));
                button.margin = RectOffset(Scale(4), Scale(2));
                button.alignment = TextAnchor.MiddleCenter;

                // MD3 Navigation Tabs
                md3TabActive.normal.background = MD3Graphics.TabActiveBg;
                md3TabActive.hover.background = MD3Graphics.TonalBtnHover;
                md3TabActive.active.background = MD3Graphics.TonalBtnActive;
                md3TabActive.normal.textColor = s.OnSecondaryContainer;
                md3TabActive.hover.textColor = s.OnSecondaryContainer;
                md3TabActive.active.textColor = s.OnSecondaryContainer;
                md3TabActive.border = new RectOffset(16, 16, 16, 16);
                md3TabActive.padding = RectOffset(Scale(18), Scale(7));
                md3TabActive.margin = RectOffset(Scale(3), Scale(2));
                md3TabActive.alignment = TextAnchor.MiddleCenter;
                md3TabActive.fontStyle = FontStyle.Bold;
                md3TabActive.fontSize = Scale(13);

                md3TabNormal.normal.background = MD3Graphics.TabNormalBg;
                md3TabNormal.hover.background = MD3Graphics.TabHoverBg;
                md3TabNormal.active.background = MD3Graphics.TabActiveBg;
                md3TabNormal.normal.textColor = s.OnSurfaceVariant;
                md3TabNormal.hover.textColor = s.OnSurface;
                md3TabNormal.active.textColor = s.OnSecondaryContainer;
                md3TabNormal.border = new RectOffset(16, 16, 16, 16);
                md3TabNormal.padding = RectOffset(Scale(18), Scale(7));
                md3TabNormal.margin = RectOffset(Scale(3), Scale(2));
                md3TabNormal.alignment = TextAnchor.MiddleCenter;
                md3TabNormal.fontSize = Scale(13);

                // MD3 Chips
                md3Chip.normal.background = MD3Graphics.ChipBg;
                md3Chip.normal.textColor = s.OnSurfaceVariant;
                md3Chip.border = new RectOffset(10, 10, 10, 10);
                md3Chip.padding = RectOffset(Scale(8), Scale(2));
                md3Chip.margin = RectOffset(Scale(4), Scale(2));
                md3Chip.alignment = TextAnchor.MiddleCenter;
                md3Chip.fontSize = Scale(11);

                md3ChipError.normal.background = MD3Graphics.ChipErrorBg;
                md3ChipError.normal.textColor = s.OnErrorContainer;
                md3ChipError.border = new RectOffset(10, 10, 10, 10);
                md3ChipError.padding = RectOffset(Scale(8), Scale(2));
                md3ChipError.margin = RectOffset(Scale(4), Scale(2));
                md3ChipError.alignment = TextAnchor.MiddleCenter;
                md3ChipError.fontStyle = FontStyle.Bold;
                md3ChipError.fontSize = Scale(11);

                // MD3 Switch
                md3Switch.normal.background = MD3Graphics.SwitchOffNormal;
                md3Switch.hover.background = MD3Graphics.SwitchOffHover;
                md3Switch.active.background = MD3Graphics.SwitchOffHover;
                md3Switch.onNormal.background = MD3Graphics.SwitchOnNormal;
                md3Switch.onHover.background = MD3Graphics.SwitchOnHover;
                md3Switch.onActive.background = MD3Graphics.SwitchOnHover;
                md3Switch.fixedWidth = Scale(42);
                md3Switch.fixedHeight = Scale(24);
                md3Switch.margin = RectOffset(Scale(4), Scale(2));

                // MD3 Search Field
                md3SearchField.normal.background = MD3Graphics.TextFieldNormal;
                md3SearchField.hover.background = MD3Graphics.TextFieldNormal;
                md3SearchField.focused.background = MD3Graphics.TextFieldFocused;
                md3SearchField.active.background = MD3Graphics.TextFieldFocused;
                md3SearchField.normal.textColor = s.OnSurface;
                md3SearchField.focused.textColor = s.OnSurface;
                md3SearchField.border = new RectOffset(10, 10, 10, 10);
                md3SearchField.padding = RectOffset(Scale(10), Scale(5));
                md3SearchField.alignment = TextAnchor.MiddleLeft;
                md3SearchField.fontSize = Scale(12);

                // MD3 Tooltip
                tooltipBox.normal.background = MD3Graphics.TooltipBg;
                tooltipBox.hover.background = MD3Graphics.TooltipBg;
                tooltipBox.normal.textColor = s.InverseOnSurface;
                tooltipBox.hover.textColor = s.InverseOnSurface;
                tooltipBox.border = new RectOffset(8, 8, 8, 8);
                tooltipBox.padding = RectOffset(Scale(10), Scale(5));
                tooltipBox.fontSize = Scale(12);
            }

            private string FindPreferredOSFont(string[] osFonts)
            {
                if (osFonts == null || osFonts.Length == 0)
                    return null;

                if (!string.IsNullOrEmpty(mDefaultFont) && osFonts.Contains(mDefaultFont))
                    return mDefaultFont;

                foreach (var preferred in mPreferredFonts)
                {
                    if (osFonts.Contains(preferred))
                        return preferred;
                }

                return null;
            }

            private static Font TryCreateValidOSFont(string fontName, int fontSize, bool requireCjk = false)
            {
                if (string.IsNullOrEmpty(fontName) || fontName == DefaultBuiltinFontName)
                    return null;

                try
                {
                    var font = Font.CreateDynamicFontFromOSFont(fontName, fontSize);
                    if (font == null)
                        return null;

                    // Verify the font can actually render basic glyphs. On Linux with Unity 6 (TextCore),
                    // CreateDynamicFontFromOSFont returns a non-null Font even when no "Regular" style matches
                    // (e.g. "DejaVu Sans" with style "Book", or style-suffixed full names like "Georgia Italic"),
                    // resulting in blank UI text and per-frame font errors.
                    font.RequestCharactersInTexture(requireCjk ? "A中" : "A", fontSize, FontStyle.Normal);
                    bool hasLatin = font.GetCharacterInfo('A', out var charInfo, fontSize, FontStyle.Normal) && charInfo.advance > 0;
                    bool hasCjk = !requireCjk || (font.GetCharacterInfo('中', out var cjkInfo, fontSize, FontStyle.Normal) && cjkInfo.advance > 0);
                    if (hasLatin && hasCjk)
                        return font;

                    Destroy(font);
                }
                catch (Exception)
                {
                }

                return null;
            }

            private Font TryFindCjkOSFont(int fontSize)
            {
                if (mOSfonts == null)
                    return null;

                foreach (var cjkName in mPreferredCjkFonts)
                {
                    if (!mOSfonts.Contains(cjkName))
                        continue;

                    var cjkFont = TryCreateValidOSFont(cjkName, fontSize, requireCjk: true);
                    if (cjkFont != null)
                        return cjkFont;
                }

                return null;
            }

            private Font GetBuiltinFallbackFont()
            {
                Font font = null;
                try
                {
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                catch (Exception)
                {
                }

                if (font == null)
                {
                    try
                    {
                        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    }
                    catch (Exception)
                    {
                    }
                }

                return font != null ? font : mDefaultSkinFont;
            }

            private Font ResolveUIFont(int fontSize, out bool usingBuiltinFont)
            {
                usingBuiltinFont = false;
                bool preferCjk = MD3Localization.IsCJK;

                if (string.IsNullOrEmpty(Params.UIFont) || Params.UIFont == DefaultBuiltinFontName)
                {
                    if (preferCjk)
                    {
                        var cjkFont = TryFindCjkOSFont(fontSize);
                        if (cjkFont != null)
                            return cjkFont;
                    }
                    usingBuiltinFont = true;
                    return GetBuiltinFallbackFont();
                }

                if (preferCjk)
                {
                    var selectedCjk = TryCreateValidOSFont(Params.UIFont, fontSize, requireCjk: true);
                    if (selectedCjk != null)
                        return selectedCjk;

                    var fallbackCjk = TryFindCjkOSFont(fontSize);
                    if (fallbackCjk != null)
                        return fallbackCjk;
                }

                var font = TryCreateValidOSFont(Params.UIFont, fontSize);
                if (font != null)
                    return font;

                Logger.Log($"Font '{Params.UIFont}' could not load glyph data; falling back to a compatible font.");

                if (mOSfonts != null)
                {
                    foreach (var preferred in mPreferredFonts)
                    {
                        if (preferred == Params.UIFont || !mOSfonts.Contains(preferred))
                            continue;

                        font = TryCreateValidOSFont(preferred, fontSize);
                        if (font != null)
                        {
                            Params.UIFont = preferred;
                            mSelectedFont = Array.IndexOf(mOSfonts, preferred);
                            return font;
                        }
                    }
                }

                Params.UIFont = DefaultBuiltinFontName;
                mSelectedFont = 0;
                usingBuiltinFont = true;
                return GetBuiltinFallbackFont();
            }

            private void ScaleGUI()
            {
                if (mDefaultSkinFont == null)
                    mDefaultSkinFont = GUI.skin.font;

                var scaledFontSize = Scale(globalFontSize);
                var resolvedFont = ResolveUIFont(scaledFontSize, out var usingBuiltinFont);
                if (resolvedFont != null)
                    GUI.skin.font = resolvedFont;

                ApplyMD3Theme(scaledFontSize, usingBuiltinFont);

                GUI.skin.label.clipping = TextClipping.Overflow;
                GUI.skin.toggle.margin.left = Scale(10);

                int iconHeight = 26;
                settings.fixedWidth = Scale(22);
                settings.fixedHeight = Scale(iconHeight);
                status.fixedWidth = Scale(14);
                status.fixedHeight = Scale(iconHeight);
                www.fixedWidth = Scale(22);
                www.fixedHeight = Scale(iconHeight);
                updates.fixedWidth = Scale(24);
                updates.fixedHeight = Scale(iconHeight);
                question.fixedWidth = Scale(10);
                question.fixedHeight = Scale(11);
                question.margin = RectOffset(0, 9);

                mColumns.Clear();
                foreach (var column in mOriginColumns)
                {
                    mColumns.Add(new Column { name = column.name, width = Scale(column.width), expand = column.expand, skip = column.skip });
                }
            }

            private void OnGUI()
            {
                if (!mInit)
                {
                    mInit = true;
                    PrepareGUI();
                    ScaleGUI();
                }

                bool anyRendered = false;
                if (mPopupList.Count > 0)
                {
                    var toRemove = new List<PopupWindow>(0);
                    foreach (var item in mPopupList)
                    {
                        item.DestroyCounter.Add(Time.frameCount);
                        if (item.DestroyCounter.Count > 1)
                        {
                            toRemove.Add(item);
                            continue;
                        }
                        if (item.Opened && !anyRendered)
                        {
                            item.Render();
                            anyRendered = true;
                        }
                    }
                    foreach (var item in toRemove)
                    {
                        mPopupList.Remove(item);
                    }
                }

                if (Window_GUI.mList.Count > 0)
                {
                    foreach (var item in Window_GUI.mList)
                    {
                        if (item.Opened)
                        {
                            item.Render();
                        }
                    }
                }

                if (mOpened)
                {
                    if (mCurrentResolution.width != Screen.currentResolution.width || mCurrentResolution.height != Screen.currentResolution.height)
                    {
                        mCurrentResolution = Screen.currentResolution;
                        CalculateWindowPos();
                    }
                    if (mUIScaleChanged || mThemeChanged)
                    {
                        mUIScaleChanged = false;
                        mThemeChanged = false;
                        ScaleGUI();
                    }
                    var backgroundColor = GUI.backgroundColor;
                    var color = GUI.color;
                    GUI.backgroundColor = Color.white;
                    GUI.color = Color.white;
                    mWindowRect = GUILayout.Window(0, mWindowRect, WindowFunction, "", window, GUILayout.Height(mWindowSize.y));
                    mWindowRect.x = (int)mWindowRect.x;
                    mWindowRect.y = (int)mWindowRect.y;
                    GUI.backgroundColor = backgroundColor;
                    GUI.color = color;
                }

                foreach (var mod in modEntries)
                {
                    if (mod.Active && mod.OnFixedGUI != null)
                    {
                        try
                        {
                            mod.OnFixedGUI.Invoke(mod);
                        }
                        catch (Exception e)
                        {
                            mod.Logger.LogException("OnFixedGUI", e);
                        }
                    }
                }
            }

            public int tabId = 0;
            public string[] tabs = { "Mods", "Logs", "Settings" };

            class Column
            {
                public string name;
                public float width;
                public bool expand = false;
                public bool skip = false;
            }

            private List<Column> mOriginColumns = new List<Column>
            {
                new Column {name = "Name", width = 200, expand = true},
                new Column {name = "Version", width = 60},
                new Column {name = "Requirements", width = 150, expand = true},
                new Column {name = "On/Off", width = 50},
                new Column {name = "Status", width = 50}
            };
            private List<Column> mColumns = new List<Column>();

            private Vector2[] mScrollPosition = new Vector2[0];
            private Vector2 mScrollPositionMax = new Vector2();

            private int mPreviousShowModSettings = -1;
            private int mShowModSettings = -1;
            private int ShowModSettings {
                get { return mShowModSettings; }
                set
                {
                    Action<ModEntry> Hide = (mod) =>
                    {
                        if (mod.Active && mod.OnHideGUI != null && mod.OnGUI != null)
                        {
                            try
                            {
                                mod.OnHideGUI(mod);
                            }
                            catch (ExitGUIException)
                            {
                            }
                            catch (Exception ex)
                            {
                                mod.Logger.LogException("OnHideGUI", ex);
                            }
                        }
                    };

                    Action<ModEntry> Show = (mod) =>
                    {
                        if (mod.Active && mod.OnShowGUI != null && mod.OnGUI != null)
                        {
                            try
                            {
                                mod.OnShowGUI(mod);
                            }
                            catch (ExitGUIException)
                            {
                            }
                            catch (Exception ex)
                            {
                                mod.Logger.LogException("OnShowGUI", ex);
                            }
                        }
                    };

                    mShowModSettings = value;
                    if (mShowModSettings != mPreviousShowModSettings)
                    {
                        if (mShowModSettings == -1)
                        {
                            Hide(modEntries[mPreviousShowModSettings]);
                        }
                        else if (mPreviousShowModSettings == -1)
                        {
                            Show(modEntries[mShowModSettings]);
                        }
                        else 
                        {
                            Hide(modEntries[mPreviousShowModSettings]);
                            Show(modEntries[mShowModSettings]);
                        }
                        mPreviousShowModSettings = mShowModSettings;
                    }
                }
            }

            public static int Scale(int value)
            {
                if (!Instance)
                    return value;
                return (int)(value * Instance.mUIScale);
            }

            public static float Scale(float value)
            {
                if (!Instance)
                    return value;
                return value * Instance.mUIScale;
            }

            private void CalculateWindowPos()
            {
                mWindowSize = ClampWindowSize(mWindowSize);
                mWindowRect = new Rect((Screen.width - (int)mWindowSize.x) / 2, (Screen.height - (int)mWindowSize.y) / 2f, 0, 0);
            }

            private Vector2 ClampWindowSize(Vector2 orig)
            {
                return new Vector2(Mathf.Clamp((int)orig.x, Mathf.Min(960, Screen.width), Screen.width), Mathf.Clamp((int)orig.y, Mathf.Min(720, Screen.height), Screen.height));
            }

            private void WindowFunction(int windowId)
            {
                if (Event.current.type == EventType.Repaint)
                    mTooltip = null;

                if (KeyBinding.Ctrl())
                    GUI.DragWindow(new Rect(0, 0, 10000, 10000));
                GUI.DragWindow(new Rect(0, 0, 10000, Scale(36)));

                UnityAction buttons = () => { };

                // MD3 Top App Bar
                GUILayout.BeginHorizontal();
                GUILayout.Label(MD3Localization.T("app.title"), h1, GUILayout.ExpandWidth(false));
                GUILayout.Space(Scale(6));
                GUILayout.Label("v" + version, md3Chip, GUILayout.ExpandWidth(false));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("✕", md3OutlinedButton, GUILayout.Width(Scale(34)), GUILayout.Height(Scale(28))))
                {
                    ToggleWindow();
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(Scale(8));

                // MD3 Navigation Tabs + Search Bar
                string[] localizedTabs =
                {
                    MD3Localization.T("tab.mods"),
                    MD3Localization.T("tab.logs"),
                    MD3Localization.T("tab.settings")
                };
                GUILayout.BeginHorizontal();
                for (int i = 0; i < tabs.Length; i++)
                {
                    var tabLabel = i < localizedTabs.Length ? localizedTabs[i] : tabs[i];
                    var tabStyle = (i == tabId) ? md3TabActive : md3TabNormal;
                    if (GUILayout.Button(tabLabel, tabStyle, GUILayout.ExpandWidth(false)))
                    {
                        tabId = i;
                    }
                }
                GUILayout.FlexibleSpace();
                if (tabId == 0)
                {
                    GUILayout.Label(MD3Localization.T("topbar.search"), md3Subtitle, GUILayout.ExpandWidth(false));
                    GUILayout.Space(Scale(6));
                    mModFilter = GUILayout.TextField(mModFilter, md3SearchField, GUILayout.Width(Scale(180)), GUILayout.Height(Scale(26)));
                    if (!string.IsNullOrEmpty(mModFilter))
                    {
                        if (GUILayout.Button("✕", md3TonalButton, GUILayout.Width(Scale(28)), GUILayout.Height(Scale(26))))
                        {
                            mModFilter = "";
                        }
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(Scale(8));

                if (mScrollPosition.Length != tabs.Length)
                    mScrollPosition = new Vector2[tabs.Length];

                DrawTab(tabId, ref buttons);

                GUILayout.FlexibleSpace();
                GUILayout.Space(Scale(8));

                // MD3 Bottom Action Bar
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(MD3Localization.T("bottom.save"), md3FilledButton, GUILayout.ExpandWidth(false)))
                {
                    SaveSettingsAndParams();
                }

                if (GUILayout.Button(MD3Localization.T("bottom.close"), md3OutlinedButton, GUILayout.ExpandWidth(false)))
                {
                    ToggleWindow();
                }

                GUILayout.Space(Scale(6));
                buttons();
                GUILayout.FlexibleSpace();
                GUILayout.Label(MD3Localization.T("bottom.dragHint"), md3Subtitle, GUILayout.ExpandWidth(false));
                GUILayout.EndHorizontal();

                if (mTooltip != null && Event.current.type == EventType.Repaint)
                {
                    var size =  tooltipBox.CalcSize(mTooltip) + Vector2.one * 10;
                    var pos = Event.current.mousePosition;
                    if (size.x + pos.x < mWindowRect.width)
                    {
                        GUI.Box(new Rect(pos.x + 20, pos.y - 25, size.x, size.y), mTooltip.text, tooltipBox);
                    }
                    else
                    {
                        GUI.Box(new Rect(pos.x - size.x, pos.y - 25, size.x, size.y), mTooltip.text, tooltipBox);
                    }
                }
                else
                {
                    GUI.Box(new Rect(-9999, 0, 0, 0), "");
                }
            }

            static List<string> mJoinList = new List<string>();

            private void DrawTab(int tabId, ref UnityAction buttons)
            {
                var minWidth = GUILayout.MinWidth(mWindowSize.x);

                switch (tabs[tabId])
                {
                    case "Mods":
                        {
                            mScrollPosition[tabId] = GUILayout.BeginScrollView(mScrollPosition[tabId], minWidth, GUILayout.ExpandHeight(false));

                            var amountWidth = mColumns.Where(x => !x.skip).Sum(x => x.width);
                            var expandWidth = mColumns.Where(x => x.expand && !x.skip).Sum(x => x.width);

                            var mods = modEntries;
                            var colWidth = mColumns.Select(x =>
                                x.expand
                                    ? GUILayout.Width(x.width / expandWidth * (mWindowSize.x - 60 + expandWidth - amountWidth))
                                    : GUILayout.Width(x.width)).ToArray();

                            GUILayout.BeginVertical();

                            for (int i = 0, c = mods.Count; i < c; i++)
                            {
                                if (!string.IsNullOrEmpty(mModFilter))
                                {
                                    if (!mods[i].Info.DisplayName.ToLower().Contains(mModFilter.ToLower()))
                                    {
                                        continue;
                                    }
                                }
                                int col = -1;
                                GUILayout.BeginVertical(md3Card);
                                GUILayout.BeginHorizontal();

                                // Status dot
                                Texture2D statusDot;
                                if (mods[i].Active)
                                    statusDot = mods[i].Enabled ? MD3Graphics.StatusActiveDot : MD3Graphics.StatusRestartDot;
                                else
                                    statusDot = !mods[i].Enabled ? MD3Graphics.StatusInactiveDot : MD3Graphics.StatusRestartDot;

                                GUILayout.Box(statusDot, status, GUILayout.Width(Scale(16)), GUILayout.Height(Scale(24)));
                                GUILayout.Space(Scale(6));

                                // Mod title + action icons
                                GUILayout.BeginHorizontal(colWidth[++col]);
                                if (mods[i].OnGUI != null || mods[i].CanReload)
                                {
                                    if (GUILayout.Button(mods[i].Info.DisplayName, bold, GUILayout.ExpandWidth(true)))
                                    {
                                        ShowModSettings = (ShowModSettings == i) ? -1 : i;
                                    }

                                    if (GUILayout.Button(ShowModSettings == i ? Textures.SettingsActive : Textures.SettingsNormal, settings))
                                    {
                                        ShowModSettings = (ShowModSettings == i) ? -1 : i;
                                    }
                                }
                                else
                                {
                                    GUILayout.Label(mods[i].Info.DisplayName, bold);
                                }

                                if (!string.IsNullOrEmpty(mods[i].Info.HomePage))
                                {
                                    GUILayout.Space(Scale(8));
                                    if (GUILayout.Button(Textures.WWW, www))
                                    {
                                        Application.OpenURL(mods[i].Info.HomePage);
                                    }
                                }

                                if (mods[i].NewestVersion != null)
                                {
                                    GUILayout.Space(Scale(8));
                                    GUILayout.Box(Textures.Updates, updates);
                                }

                                GUILayout.Space(Scale(10));
                                GUILayout.EndHorizontal();

                                // Version chip
                                GUILayout.BeginHorizontal(colWidth[++col]);
                                GUILayout.Label("v" + mods[i].Info.Version, md3Chip, GUILayout.ExpandWidth(false));
                                GUILayout.EndHorizontal();

                                // Requirements / status badges
                                if (mods[i].ManagerVersion > GetVersion())
                                {
                                    GUILayout.Label($"<color=\"{mTheme.ErrorHex}\">{MD3Localization.Tf("mods.managerReq", mods[i].Info.ManagerVersion)}</color>", colWidth[++col]);
                                }
                                else if (gameVersion != VER_0 && mods[i].GameVersion > gameVersion)
                                {
                                    GUILayout.Label($"<color=\"{mTheme.ErrorHex}\">{MD3Localization.Tf("mods.gameReq", mods[i].Info.GameVersion)}</color>", colWidth[++col]);
                                }
                                else if (mods[i].Requirements.Count > 0)
                                {
                                    GUILayout.BeginHorizontal(colWidth[++col]);
                                    mJoinList.Clear();
                                    if (!string.IsNullOrEmpty(mods[i].CustomRequirements))
                                    {
                                        mJoinList.Add(mods[i].CustomRequirements);
                                    }
                                    foreach (var item in mods[i].Requirements)
                                    {
                                        var id = item.Key;
                                        var ver = item.Value;
                                        var foundMod = FindMod(id);
                                        mJoinList.Add(
                                            foundMod == null ? $"<color=\"{mTheme.ErrorHex}\">{MD3Localization.Tf("mods.missing", id)}</color>" :
                                            !foundMod.Active ? $"<color=\"{mTheme.ErrorHex}\">{MD3Localization.Tf("mods.inactiveReq", id)}</color>" :
                                            (ver != null && ver > foundMod.Version) ? $"<color=\"{mTheme.ErrorHex}\">{MD3Localization.Tf("mods.outdated", id)}</color>" :
                                            id);
                                    }
                                    GUILayout.Label(string.Join(", ", mJoinList.ToArray()), md3Subtitle);
                                    GUILayout.EndHorizontal();
                                }
                                else if (!string.IsNullOrEmpty(mods[i].CustomRequirements))
                                {
                                    GUILayout.Label(mods[i].CustomRequirements, md3Subtitle, colWidth[++col]);
                                }
                                else
                                {
                                    GUILayout.Label("-", md3Subtitle, colWidth[++col]);
                                }

                                // MD3 Switch toggle
                                if (!forbidDisableMods)
                                {
                                    var action = mods[i].Enabled;
                                    action = GUILayout.Toggle(action, "", md3Switch);
                                    if (action != mods[i].Enabled)
                                    {
                                        mods[i].Enabled = action;
                                        if (mods[i].Toggleable)
                                            mods[i].Active = action;
                                        else if (action && !mods[i].Loaded)
                                            mods[i].Active = action;
                                    }
                                    ++col;
                                }
                                else
                                {
                                    GUILayout.Label("", colWidth[++col]);
                                }

                                if (mods[i].ErrorOnLoading)
                                {
                                    GUILayout.Space(Scale(4));
                                    GUILayout.Label("ERR", md3ChipError, GUILayout.ExpandWidth(false));
                                }

                                GUILayout.EndHorizontal();

                                if (ShowModSettings == i)
                                {
                                    GUILayout.BeginVertical(md3CardNested);
                                    if (mods[i].CanReload)
                                    {
                                        GUILayout.Label(MD3Localization.T("mods.debug"), md3SectionTitle);
                                        if (GUILayout.Button(MD3Localization.T("mods.reload"), md3TonalButton, GUILayout.ExpandWidth(false)))
                                        {
                                            mods[i].Reload();
                                        }
                                        GUILayout.Space(Scale(6));
                                    }
                                    if (mods[i].Active && mods[i].OnGUI != null)
                                    {
                                        GUILayout.Label(MD3Localization.T("mods.options"), md3SectionTitle);
                                        try
                                        {
                                            mods[i].OnGUI(mods[i]);
                                        }
                                        catch (Exception e)
                                        {
                                            mods[i].Logger.LogException("OnGUI", e);
                                            ShowModSettings = -1;
                                            GUIUtility.ExitGUI();
                                        }
                                    }
                                    GUILayout.EndVertical();
                                }

                                GUILayout.EndVertical();
                            }

                            GUILayout.EndVertical();

                            GUILayout.EndScrollView();

                            GUILayout.Space(Scale(6));

                            GUILayout.BeginHorizontal();
                            GUILayout.Space(Scale(4));
                            GUILayout.Box(MD3Graphics.StatusActiveDot, status, GUILayout.Width(Scale(12)), GUILayout.Height(Scale(18)));
                            GUILayout.Space(Scale(4));
                            GUILayout.Label(MD3Localization.T("mods.legend.active"), md3Subtitle, GUILayout.ExpandWidth(false));
                            GUILayout.Space(Scale(12));
                            GUILayout.Box(MD3Graphics.StatusInactiveDot, status, GUILayout.Width(Scale(12)), GUILayout.Height(Scale(18)));
                            GUILayout.Space(Scale(4));
                            GUILayout.Label(MD3Localization.T("mods.legend.inactive"), md3Subtitle, GUILayout.ExpandWidth(false));
                            GUILayout.Space(Scale(12));
                            GUILayout.Box(MD3Graphics.StatusRestartDot, status, GUILayout.Width(Scale(12)), GUILayout.Height(Scale(18)));
                            GUILayout.Space(Scale(4));
                            GUILayout.Label(MD3Localization.T("mods.legend.restart"), md3Subtitle, GUILayout.ExpandWidth(false));
                            GUILayout.Space(Scale(12));
                            GUILayout.Label("ERR", md3ChipError, GUILayout.ExpandWidth(false));
                            GUILayout.Space(Scale(4));
                            GUILayout.Label(MD3Localization.T("mods.legend.error"), md3Subtitle, GUILayout.ExpandWidth(false));
                            GUILayout.FlexibleSpace();
                            GUILayout.EndHorizontal();

                            if (GUI.changed)
                            {
                            }

                            break;
                        }

                    case "Logs":
                        {
                            var scrollToBottom = false;
                            if (Event.current.type == EventType.repaint)
                            {
                                scrollToBottom = mScrollPositionMax == mScrollPosition[tabId];
                            }

                            mScrollPosition[tabId] = GUILayout.BeginScrollView(mScrollPosition[tabId], minWidth);

                            GUILayout.BeginVertical(md3LogSurface);

                            for (int c = Logger.history.Count, i = Mathf.Max(0, c - Logger.historyCapacity); i < c; i++)
                            {
                                var line = Logger.history[i];
                                if (line.Contains("[Error]") || line.Contains("[Exception]"))
                                    GUILayout.Label($"<color=\"{mTheme.ErrorHex}\">{line}</color>");
                                else if (line.Contains("[Warning]"))
                                    GUILayout.Label($"<color=\"{mTheme.WarningHex}\">{line}</color>");
                                else
                                    GUILayout.Label(line);
                            }

                            GUILayout.EndVertical();

                            var verticalHeight = 0f;
                            if (Event.current.type == EventType.repaint)
                            {
                                Rect r = GUILayoutUtility.GetLastRect();
                                verticalHeight = r.height + r.y * 2;
                            }

                            GUILayout.EndScrollView();

                            if (Event.current.type == EventType.repaint)
                            {
                                Rect r = GUILayoutUtility.GetLastRect();
                                mScrollPositionMax = new Vector2(0, verticalHeight - r.height);

                                if (scrollToBottom)
                                {
                                    mScrollPosition[tabId] = mScrollPositionMax;
                                }
                            }

                            buttons += delegate
                            {
                                if (GUILayout.Button(MD3Localization.T("logs.clear"), md3TonalButton, GUILayout.ExpandWidth(false)))
                                {
                                    Logger.Clear();
                                }
                                if (GUILayout.Button(MD3Localization.T("logs.openDetailed"), md3OutlinedButton, GUILayout.ExpandWidth(false)))
                                {
                                    OpenUnityFileLog();
                                }
                            };

                            break;
                        }

                    case "Settings":
                        {
                            mScrollPosition[tabId] = GUILayout.BeginScrollView(mScrollPosition[tabId], minWidth);

                            string[] checkUpdateLabels =
                            {
                                MD3Localization.T("settings.checkUpdates.disabled"),
                                MD3Localization.T("settings.checkUpdates.daily"),
                                MD3Localization.T("settings.checkUpdates.everytime")
                            };
                            string[] showOnStartLabels =
                            {
                                MD3Localization.T("settings.no"),
                                MD3Localization.T("settings.yes")
                            };
                            string[] themeModeLabels =
                            {
                                MD3Localization.T("settings.theme.dark"),
                                MD3Localization.T("settings.theme.light")
                            };
                            string[] paletteLabels =
                            {
                                MD3Localization.T("settings.palette.violet"),
                                MD3Localization.T("settings.palette.blue"),
                                MD3Localization.T("settings.palette.teal"),
                                MD3Localization.T("settings.palette.green"),
                                MD3Localization.T("settings.palette.rose")
                            };

                            // General Card
                            GUILayout.BeginVertical(md3Card);
                            GUILayout.Label(MD3Localization.T("settings.general"), md3SectionTitle);

                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.hotkey"), GUILayout.Width(Scale(200)));
                            DrawKeybindingSmart(Params.Hotkey, MD3Localization.T("settings.ummHotkeyTitle"), null, GUILayout.ExpandWidth(false));
                            GUILayout.EndHorizontal();

                            GUILayout.Space(Scale(6));

                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.checkUpdates"), GUILayout.Width(Scale(200)));
                            ToggleGroup(Params.CheckUpdates, checkUpdateLabels, i => { Params.CheckUpdates = i; }, null, GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(true));
                            GUILayout.EndHorizontal();

                            GUILayout.Space(Scale(6));

                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.showOnStart"), GUILayout.Width(Scale(200)));
                            ToggleGroup(Params.ShowOnStart, showOnStartLabels, i => { Params.ShowOnStart = i; }, null, GUILayout.ExpandWidth(false));
                            GUILayout.EndHorizontal();
                            GUILayout.EndVertical();

                            GUILayout.Space(Scale(6));

                            // Appearance (MD3 Theme + Language + Font + Scale) Card
                            GUILayout.BeginVertical(md3Card);
                            GUILayout.Label(MD3Localization.T("settings.appearance"), md3SectionTitle);

                            // Extensible Language Selector
                            var langCodes = MD3Localization.AvailableCodes;
                            var langNames = MD3Localization.AvailableNames;
                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.language"), GUILayout.Width(Scale(140)));
                            if (langCodes.Length <= 5)
                            {
                                for (int i = 0; i < langCodes.Length; i++)
                                {
                                    bool isSelected = langCodes[i].Equals(MD3Localization.CurrentCode, StringComparison.OrdinalIgnoreCase);
                                    var langStyle = isSelected ? md3FilledButton : md3OutlinedButton;
                                    if (GUILayout.Button(langNames[i], langStyle, GUILayout.ExpandWidth(false)))
                                    {
                                        if (!isSelected)
                                        {
                                            MD3Localization.SetLanguage(langCodes[i]);
                                            Params.UILanguage = MD3Localization.CurrentCode;
                                            mSelectedLanguage = i;
                                            mUIScaleChanged = true;
                                        }
                                    }
                                }
                            }
                            else
                            {
                                int prevLang = mSelectedLanguage;
                                PopupToggleGroup(ref mSelectedLanguage, langNames, null, md3TonalButton, GUILayout.Width(Scale(220)));
                                if (mSelectedLanguage != prevLang && mSelectedLanguage >= 0 && mSelectedLanguage < langCodes.Length)
                                {
                                    MD3Localization.SetLanguage(langCodes[mSelectedLanguage]);
                                    Params.UILanguage = MD3Localization.CurrentCode;
                                    mUIScaleChanged = true;
                                }
                            }
                            GUILayout.EndHorizontal();

                            GUILayout.Space(Scale(6));

                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.themeMode"), GUILayout.Width(Scale(140)));
                            for (int i = 0; i < themeModeLabels.Length; i++)
                            {
                                var modeStyle = (Params.UITheme == i) ? md3FilledButton : md3OutlinedButton;
                                if (GUILayout.Button(themeModeLabels[i], modeStyle, GUILayout.ExpandWidth(false)))
                                {
                                    if (Params.UITheme != i)
                                    {
                                        Params.UITheme = i;
                                        mThemeChanged = true;
                                    }
                                }
                            }
                            GUILayout.EndHorizontal();

                            GUILayout.Space(Scale(6));

                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.colorPalette"), GUILayout.Width(Scale(140)));
                            for (int i = 0; i < paletteLabels.Length; i++)
                            {
                                var palStyle = (Params.UIColorScheme == i) ? md3FilledButton : md3TonalButton;
                                if (GUILayout.Button(paletteLabels[i], palStyle, GUILayout.ExpandWidth(false)))
                                {
                                    if (Params.UIColorScheme != i)
                                    {
                                        Params.UIColorScheme = i;
                                        mThemeChanged = true;
                                    }
                                }
                            }
                            GUILayout.EndHorizontal();

                            GUILayout.Space(Scale(8));

                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.font"), GUILayout.Width(Scale(140)));
                            PopupToggleGroup(ref mSelectedFont, mOSfonts, null, md3TonalButton, GUILayout.Width(Scale(220)));
                            GUILayout.EndHorizontal();

                            GUILayout.Space(Scale(6));

                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.uiScale"), GUILayout.Width(Scale(140)));
                            mExpectedUIScale = GUILayout.HorizontalSlider(mExpectedUIScale, 0.5f, 5f, GUILayout.Width(Scale(220)));
                            GUILayout.Label(" " + mExpectedUIScale.ToString("f2") + "x", md3Chip, GUILayout.ExpandWidth(false));
                            GUILayout.EndHorizontal();

                            GUILayout.Space(Scale(6));
                            if (GUILayout.Button(MD3Localization.T("settings.applyFontScale"), md3FilledButton, GUILayout.ExpandWidth(false)))
                            {
                                var selectedFontName = (mOSfonts != null && mSelectedFont >= 0 && mSelectedFont < mOSfonts.Length)
                                    ? mOSfonts[mSelectedFont]
                                    : DefaultBuiltinFontName;
                                if (mUIScale != mExpectedUIScale || selectedFontName != Params.UIFont)
                                {
                                    mUIScaleChanged = true;
                                    mUIScale = mExpectedUIScale;
                                    Params.UIScale = mUIScale;
                                    Params.UIFont = selectedFontName;
                                }
                            }
                            GUILayout.EndVertical();

                            GUILayout.Space(Scale(6));

                            // Window Size Card
                            GUILayout.BeginVertical(md3Card);
                            GUILayout.Label(MD3Localization.T("settings.windowSize"), md3SectionTitle);
                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.width"), GUILayout.Width(Scale(140)));
                            mExpectedWindowSize.x = GUILayout.HorizontalSlider(mExpectedWindowSize.x, Mathf.Min(Screen.width, 960), Screen.width, GUILayout.Width(Scale(220)));
                            GUILayout.Label(" " + mExpectedWindowSize.x.ToString("f0") + " px", md3Chip, GUILayout.ExpandWidth(false));
                            GUILayout.EndHorizontal();
                            GUILayout.BeginHorizontal();
                            GUILayout.Label(MD3Localization.T("settings.height"), GUILayout.Width(Scale(140)));
                            mExpectedWindowSize.y = GUILayout.HorizontalSlider(mExpectedWindowSize.y, Mathf.Min(Screen.height, 720), Screen.height, GUILayout.Width(Scale(220)));
                            GUILayout.Label(" " + mExpectedWindowSize.y.ToString("f0") + " px", md3Chip, GUILayout.ExpandWidth(false));
                            GUILayout.EndHorizontal();
                            GUILayout.Space(Scale(4));
                            if (GUILayout.Button(MD3Localization.T("settings.applyWindowSize"), md3TonalButton, GUILayout.ExpandWidth(false)))
                            {
                                mWindowSize.x = (int)mExpectedWindowSize.x;
                                mWindowSize.y = (int)mExpectedWindowSize.y;
                                CalculateWindowPos();
                                Params.WindowWidth = mWindowSize.x;
                                Params.WindowHeight = mWindowSize.y;
                            }
                            GUILayout.EndVertical();

                            GUILayout.Space(Scale(6));

                            // Mods Hotkeys Card
                            GUILayout.BeginVertical(md3Card);
                            GUILayout.Label(MD3Localization.T("settings.modsHotkeys"), md3SectionTitle);
                            var mods = modEntries;
                            for (int i = 0, c = mods.Count; i < c; i++)
                            {
                                GUILayout.BeginHorizontal();
                                GUILayout.Label($"{mods[i].Info.DisplayName}", GUILayout.Width(Scale(200)));
                                DrawKeybindingSmart(mods[i].Hotkey, MD3Localization.T("settings.modHotkeyBtn"), null, GUILayout.ExpandWidth(false));
                                GUILayout.EndHorizontal();
                                GUILayout.Space(Scale(4));
                            }
                            GUILayout.EndVertical();
                            GUILayout.EndScrollView();

                            break;
                        }
                }
            }

            private static string[] mCheckUpdateStrings = { "Disabled", "Once a day", "Everytime" };
            
            private static string[] mShowOnStartStrings = { "No", "Yes" };

            [Obsolete]
            private static string[] mHotkeyNames = { "CTRL+F10", "ScrollLock", "Num *", "~" };

            internal bool GameCursorVisible { get; set; }
            internal CursorLockMode GameCursorLockMode { get; set; }

            public void FirstLaunch()
            {
                if (mFirstLaunched || UnityModManager.Params.ShowOnStart == 0 && modEntries.All(x => !x.ErrorOnLoading))
                    return;

                ToggleWindow(true);
            }

            public void ToggleWindow()
            {
                ToggleWindow(!mOpened);
            }

            public void ToggleWindow(bool open)
            {
                if (open == mOpened)
                    return;

                if (open)
                    mFirstLaunched = true;

                if (!open)
                {
                    var i = ShowModSettings;
                    ShowModSettings = -1;
                    mShowModSettings = i;
                }
                else
                {
                    ShowModSettings = mShowModSettings;
                }

                try
                {
                    mOpened = open;
                    BlockGameUI(open);
                    //if (!open)
                    //    SaveSettingsAndParams();
                    if (open)
                    {
                        GameCursorLockMode = Cursor.lockState;
                        GameCursorVisible = Cursor.visible;
                        
                        Cursor.visible = true;
                        Cursor.lockState = CursorLockMode.None;
                    }
                    else
                    {
                        Cursor.visible = GameCursorVisible;
                        Cursor.lockState = GameCursorLockMode;
                    }
                    GameScripts.OnToggleWindow(open);
                }
                catch (Exception e)
                {
                    Logger.LogException("ToggleWindow", e);
                }
            }

            private GameObject mCanvas = null;

            private void BlockGameUI(bool value)
            {
                if (value)
                {
                    mCanvas = new GameObject("UMM blocking UI", typeof(Canvas), typeof(GraphicRaycaster));
                    var canvas = mCanvas.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = Int16.MaxValue;
                    DontDestroyOnLoad(mCanvas);
                    var panel = new GameObject("Image", typeof(Image));
                    panel.transform.SetParent(mCanvas.transform);
                    var rect = panel.GetComponent<RectTransform>();
                    rect.anchorMin = new Vector2(0, 0);
                    rect.anchorMax = new Vector2(1, 1);
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.3f);
                }
                else
                {
                    if (mCanvas)
                        Destroy(mCanvas);
                }
            }

            private static RectOffset RectOffset(int value)
            {
                return new RectOffset(value, value, value, value);
            }

            private static RectOffset RectOffset(int x, int y)
            {
                return new RectOffset(x, x, y, y);
            }

            private static int mLastWindowId = 0;

            public static int GetNextWindowId()
            {
                return ++mLastWindowId;
            }

            /// <summary>
            /// Renders question mark with a tooltip [0.25.0]
            /// </summary>
            public static void RenderTooltip(string str, GUIStyle style = null, params GUILayoutOption[] options)
            {
                BeginTooltip(str);
                EndTooltip(str, style, options);
            }

            /// <summary>
            /// Call after any GUILayout [0.28.2]
            /// </summary>
            public static void Tooltip(string str)
            {
                if (Event.current.type == EventType.Repaint && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                {
                    ShowTooltip(str);
                }
            }
        }

        //        [HarmonyPatch(typeof(Screen), "lockCursor", MethodType.Setter)]
        static class Screen_lockCursor_Patch
        {
            static bool Prefix(bool value)
            {
                if (UI.Instance != null && UI.Instance.Opened)
                {
                    if (value)
                    {
                        UI.Instance.GameCursorVisible = false;
                        UI.Instance.GameCursorLockMode = CursorLockMode.Locked;
                    }
                    else
                    {
                        UI.Instance.GameCursorLockMode = CursorLockMode.None;
                        UI.Instance.GameCursorVisible = true;
                    }
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                    return false;
                }

                return true;
            }
        }
    }
}

