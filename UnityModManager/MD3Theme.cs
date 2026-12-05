using System;
using UnityEngine;

namespace UnityModManagerNet
{
    public partial class UnityModManager
    {
        internal static class MD3Theme
        {
            public static readonly string[] ThemeModeNames = { "Dark", "Light" };
            public static readonly string[] PaletteNames = { "Violet", "Blue", "Teal", "Green", "Rose" };

            public struct ColorScheme
            {
                public bool IsDark;

                public Color Surface;
                public Color SurfaceContainerLowest;
                public Color SurfaceContainerLow;
                public Color SurfaceContainer;
                public Color SurfaceContainerHigh;
                public Color SurfaceContainerHighest;

                public Color Primary;
                public Color OnPrimary;
                public Color PrimaryContainer;
                public Color OnPrimaryContainer;

                public Color SecondaryContainer;
                public Color OnSecondaryContainer;

                public Color OnSurface;
                public Color OnSurfaceVariant;
                public Color Outline;
                public Color OutlineVariant;

                public Color Error;
                public Color OnError;
                public Color ErrorContainer;
                public Color OnErrorContainer;

                public Color Success;
                public Color Warning;
                public Color InverseSurface;
                public Color InverseOnSurface;

                public string ErrorHex;
                public string WarningHex;
                public string SuccessHex;
                public string PrimaryHex;
                public string MutedHex;
            }

            public static ColorScheme GetScheme(int themeMode, int paletteIndex)
            {
                bool isDark = themeMode != 1;
                int palette = Mathf.Clamp(paletteIndex, 0, PaletteNames.Length - 1);

                var s = isDark ? CreateBaseDark() : CreateBaseLight();
                ApplyPalette(ref s, isDark, palette);

                s.ErrorHex = ColorToHex(s.Error);
                s.WarningHex = ColorToHex(s.Warning);
                s.SuccessHex = ColorToHex(s.Success);
                s.PrimaryHex = ColorToHex(s.Primary);
                s.MutedHex = ColorToHex(s.OnSurfaceVariant);
                return s;
            }

            private static ColorScheme CreateBaseDark()
            {
                return new ColorScheme
                {
                    IsDark = true,
                    Surface = Hex(0x141218, 0.97f),
                    SurfaceContainerLowest = Hex(0x0F0D13, 0.98f),
                    SurfaceContainerLow = Hex(0x1D1B20, 0.98f),
                    SurfaceContainer = Hex(0x211F26, 0.98f),
                    SurfaceContainerHigh = Hex(0x2B2930, 0.98f),
                    SurfaceContainerHighest = Hex(0x36343B, 0.98f),
                    OnSurface = Hex(0xE6E0E9),
                    OnSurfaceVariant = Hex(0xCAC4D0),
                    Outline = Hex(0x938F99),
                    OutlineVariant = Hex(0x49454F),
                    Error = Hex(0xF2B8B5),
                    OnError = Hex(0x601410),
                    ErrorContainer = Hex(0x8C1D18),
                    OnErrorContainer = Hex(0xF9DEDC),
                    Success = Hex(0x81C784),
                    Warning = Hex(0xFFB74D),
                    InverseSurface = Hex(0xE6E0E9),
                    InverseOnSurface = Hex(0x322F35),
                };
            }

            private static ColorScheme CreateBaseLight()
            {
                return new ColorScheme
                {
                    IsDark = false,
                    Surface = Hex(0xFEF7FF, 0.97f),
                    SurfaceContainerLowest = Hex(0xFFFFFF, 0.98f),
                    SurfaceContainerLow = Hex(0xF7F2FA, 0.98f),
                    SurfaceContainer = Hex(0xF3EDF7, 0.98f),
                    SurfaceContainerHigh = Hex(0xECE6F0, 0.98f),
                    SurfaceContainerHighest = Hex(0xE6E0E9, 0.98f),
                    OnSurface = Hex(0x1D1B20),
                    OnSurfaceVariant = Hex(0x49454F),
                    Outline = Hex(0x79747E),
                    OutlineVariant = Hex(0xCAC4D0),
                    Error = Hex(0xB3261E),
                    OnError = Hex(0xFFFFFF),
                    ErrorContainer = Hex(0xF9DEDC),
                    OnErrorContainer = Hex(0x410E0B),
                    Success = Hex(0x2E7D32),
                    Warning = Hex(0xE65100),
                    InverseSurface = Hex(0x322F35),
                    InverseOnSurface = Hex(0xF5EFF7),
                };
            }

            private static void ApplyPalette(ref ColorScheme s, bool isDark, int palette)
            {
                switch (palette)
                {
                    case 1: // Blue
                        if (isDark)
                        {
                            s.Primary = Hex(0xA8C7FA);
                            s.OnPrimary = Hex(0x062E6F);
                            s.PrimaryContainer = Hex(0x0842A0);
                            s.OnPrimaryContainer = Hex(0xD3E3FD);
                            s.SecondaryContainer = Hex(0x334B69);
                            s.OnSecondaryContainer = Hex(0xD3E4FF);
                        }
                        else
                        {
                            s.Primary = Hex(0x0B57D0);
                            s.OnPrimary = Hex(0xFFFFFF);
                            s.PrimaryContainer = Hex(0xD3E3FD);
                            s.OnPrimaryContainer = Hex(0x041E49);
                            s.SecondaryContainer = Hex(0xD3E4FF);
                            s.OnSecondaryContainer = Hex(0x0C1D35);
                        }
                        break;

                    case 2: // Teal
                        if (isDark)
                        {
                            s.Primary = Hex(0x80D5D4);
                            s.OnPrimary = Hex(0x003737);
                            s.PrimaryContainer = Hex(0x004F50);
                            s.OnPrimaryContainer = Hex(0x9CF1F0);
                            s.SecondaryContainer = Hex(0x324B4B);
                            s.OnSecondaryContainer = Hex(0xCCE8E7);
                        }
                        else
                        {
                            s.Primary = Hex(0x006A6A);
                            s.OnPrimary = Hex(0xFFFFFF);
                            s.PrimaryContainer = Hex(0x9CF1F0);
                            s.OnPrimaryContainer = Hex(0x002020);
                            s.SecondaryContainer = Hex(0xCCE8E7);
                            s.OnSecondaryContainer = Hex(0x051F1F);
                        }
                        break;

                    case 3: // Green
                        if (isDark)
                        {
                            s.Primary = Hex(0xA6D396);
                            s.OnPrimary = Hex(0x12380B);
                            s.PrimaryContainer = Hex(0x285020);
                            s.OnPrimaryContainer = Hex(0xC1F0B0);
                            s.SecondaryContainer = Hex(0x3D4B38);
                            s.OnSecondaryContainer = Hex(0xD7E8CD);
                        }
                        else
                        {
                            s.Primary = Hex(0x3F6936);
                            s.OnPrimary = Hex(0xFFFFFF);
                            s.PrimaryContainer = Hex(0xC1F0B0);
                            s.OnPrimaryContainer = Hex(0x002200);
                            s.SecondaryContainer = Hex(0xD7E8CD);
                            s.OnSecondaryContainer = Hex(0x121F0E);
                        }
                        break;

                    case 4: // Rose
                        if (isDark)
                        {
                            s.Primary = Hex(0xFFB1C8);
                            s.OnPrimary = Hex(0x5E1133);
                            s.PrimaryContainer = Hex(0x7B2949);
                            s.OnPrimaryContainer = Hex(0xFFD9E2);
                            s.SecondaryContainer = Hex(0x5B3F47);
                            s.OnSecondaryContainer = Hex(0xFFD9E2);
                        }
                        else
                        {
                            s.Primary = Hex(0x984061);
                            s.OnPrimary = Hex(0xFFFFFF);
                            s.PrimaryContainer = Hex(0xFFD9E2);
                            s.OnPrimaryContainer = Hex(0x3E001D);
                            s.SecondaryContainer = Hex(0xFFD9E2);
                            s.OnSecondaryContainer = Hex(0x2B151C);
                        }
                        break;

                    default: // 0: Violet (Official MD3 Baseline)
                        if (isDark)
                        {
                            s.Primary = Hex(0xD0BCFF);
                            s.OnPrimary = Hex(0x381E72);
                            s.PrimaryContainer = Hex(0x4F378B);
                            s.OnPrimaryContainer = Hex(0xEADDFF);
                            s.SecondaryContainer = Hex(0x4A4458);
                            s.OnSecondaryContainer = Hex(0xE8DEF8);
                        }
                        else
                        {
                            s.Primary = Hex(0x6750A4);
                            s.OnPrimary = Hex(0xFFFFFF);
                            s.PrimaryContainer = Hex(0xEADDFF);
                            s.OnPrimaryContainer = Hex(0x21005D);
                            s.SecondaryContainer = Hex(0xE8DEF8);
                            s.OnSecondaryContainer = Hex(0x1D192B);
                        }
                        break;
                }
            }

            public static Color Blend(Color baseColor, Color overlay, float overlayAlpha)
            {
                float a = Mathf.Clamp01(overlayAlpha);
                return new Color(
                    Mathf.Lerp(baseColor.r, overlay.r, a),
                    Mathf.Lerp(baseColor.g, overlay.g, a),
                    Mathf.Lerp(baseColor.b, overlay.b, a),
                    baseColor.a
                );
            }

            public static Color Hex(int rgb, float alpha = 1f)
            {
                return new Color(
                    ((rgb >> 16) & 0xFF) / 255f,
                    ((rgb >> 8) & 0xFF) / 255f,
                    (rgb & 0xFF) / 255f,
                    alpha
                );
            }

            public static string ColorToHex(Color c)
            {
                int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255);
                int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255);
                int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255);
                return $"#{r:X2}{g:X2}{b:X2}";
            }
        }
    }
}
