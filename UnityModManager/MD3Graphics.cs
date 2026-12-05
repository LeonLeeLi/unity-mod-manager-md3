using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityModManagerNet
{
    public partial class UnityModManager
    {
        internal static class MD3Graphics
        {
            private static readonly List<Texture2D> sCreatedTextures = new List<Texture2D>();

            public static Texture2D WindowBg;
            public static Texture2D CardBg;
            public static Texture2D CardNestedBg;
            public static Texture2D LogSurfaceBg;
            public static Texture2D TooltipBg;

            public static Texture2D FilledBtnNormal;
            public static Texture2D FilledBtnHover;
            public static Texture2D FilledBtnActive;

            public static Texture2D TonalBtnNormal;
            public static Texture2D TonalBtnHover;
            public static Texture2D TonalBtnActive;

            public static Texture2D OutlinedBtnNormal;
            public static Texture2D OutlinedBtnHover;
            public static Texture2D OutlinedBtnActive;

            public static Texture2D TabActiveBg;
            public static Texture2D TabNormalBg;
            public static Texture2D TabHoverBg;

            public static Texture2D TextFieldNormal;
            public static Texture2D TextFieldFocused;

            public static Texture2D ChipBg;
            public static Texture2D ChipErrorBg;

            public static Texture2D SwitchOffNormal;
            public static Texture2D SwitchOffHover;
            public static Texture2D SwitchOnNormal;
            public static Texture2D SwitchOnHover;

            public static Texture2D SliderTrack;
            public static Texture2D SliderThumbNormal;
            public static Texture2D SliderThumbHover;

            public static Texture2D ScrollbarTrack;
            public static Texture2D ScrollbarThumbNormal;
            public static Texture2D ScrollbarThumbHover;

            public static Texture2D StatusActiveDot;
            public static Texture2D StatusInactiveDot;
            public static Texture2D StatusRestartDot;

            public static void Rebuild(MD3Theme.ColorScheme s)
            {
                DisposeAll();

                WindowBg = CreateRoundedRect(64, 64, 16f, s.Surface, s.OutlineVariant, 1.5f);
                CardBg = CreateRoundedRect(48, 48, 12f, s.SurfaceContainer, s.OutlineVariant, 1f);
                CardNestedBg = CreateRoundedRect(48, 48, 10f, s.SurfaceContainerHigh, s.OutlineVariant, 1f);
                LogSurfaceBg = CreateRoundedRect(48, 48, 10f, s.SurfaceContainerLowest, s.OutlineVariant, 1f);
                TooltipBg = CreateRoundedRect(32, 32, 8f, s.InverseSurface, Color.clear, 0f);

                FilledBtnNormal = CreateRoundedRect(40, 40, 16f, s.Primary, Color.clear, 0f);
                FilledBtnHover = CreateRoundedRect(40, 40, 16f, MD3Theme.Blend(s.Primary, s.OnPrimary, 0.08f), Color.clear, 0f);
                FilledBtnActive = CreateRoundedRect(40, 40, 16f, MD3Theme.Blend(s.Primary, s.OnPrimary, 0.14f), Color.clear, 0f);

                TonalBtnNormal = CreateRoundedRect(40, 40, 16f, s.SecondaryContainer, Color.clear, 0f);
                TonalBtnHover = CreateRoundedRect(40, 40, 16f, MD3Theme.Blend(s.SecondaryContainer, s.OnSecondaryContainer, 0.08f), Color.clear, 0f);
                TonalBtnActive = CreateRoundedRect(40, 40, 16f, MD3Theme.Blend(s.SecondaryContainer, s.OnSecondaryContainer, 0.14f), Color.clear, 0f);

                OutlinedBtnNormal = CreateRoundedRect(40, 40, 16f, new Color(0, 0, 0, 0), s.Outline, 1.2f);
                OutlinedBtnHover = CreateRoundedRect(40, 40, 16f, new Color(s.OnSurface.r, s.OnSurface.g, s.OnSurface.b, 0.08f), s.Outline, 1.2f);
                OutlinedBtnActive = CreateRoundedRect(40, 40, 16f, new Color(s.OnSurface.r, s.OnSurface.g, s.OnSurface.b, 0.14f), s.Primary, 1.4f);

                TabActiveBg = CreateRoundedRect(40, 40, 16f, s.SecondaryContainer, Color.clear, 0f);
                TabNormalBg = CreateRoundedRect(40, 40, 16f, new Color(0, 0, 0, 0), Color.clear, 0f);
                TabHoverBg = CreateRoundedRect(40, 40, 16f, new Color(s.OnSurface.r, s.OnSurface.g, s.OnSurface.b, 0.08f), Color.clear, 0f);

                TextFieldNormal = CreateRoundedRect(36, 36, 8f, s.SurfaceContainerHighest, s.Outline, 1.2f);
                TextFieldFocused = CreateRoundedRect(36, 36, 8f, s.SurfaceContainerHighest, s.Primary, 2f);

                ChipBg = CreateRoundedRect(32, 32, 8f, s.SurfaceContainerHighest, s.OutlineVariant, 1f);
                ChipErrorBg = CreateRoundedRect(32, 32, 8f, s.ErrorContainer, Color.clear, 0f);

                SwitchOffNormal = CreateSwitch(48, 28, false, s, 0f);
                SwitchOffHover = CreateSwitch(48, 28, false, s, 0.08f);
                SwitchOnNormal = CreateSwitch(48, 28, true, s, 0f);
                SwitchOnHover = CreateSwitch(48, 28, true, s, 0.08f);

                SliderTrack = CreateRoundedRect(24, 10, 5f, s.SurfaceContainerHighest, Color.clear, 0f);
                SliderThumbNormal = CreateCircle(20, s.Primary, Color.clear, 0f);
                SliderThumbHover = CreateCircle(20, MD3Theme.Blend(s.Primary, s.OnPrimary, 0.12f), Color.clear, 0f);

                ScrollbarTrack = CreateRoundedRect(14, 24, 7f, new Color(s.SurfaceContainerHighest.r, s.SurfaceContainerHighest.g, s.SurfaceContainerHighest.b, 0.45f), Color.clear, 0f);
                ScrollbarThumbNormal = CreateRoundedRect(14, 24, 7f, new Color(s.Outline.r, s.Outline.g, s.Outline.b, 0.7f), Color.clear, 0f);
                ScrollbarThumbHover = CreateRoundedRect(14, 24, 7f, s.Primary, Color.clear, 0f);

                StatusActiveDot = CreateCircle(16, s.Success, Color.clear, 0f);
                StatusInactiveDot = CreateCircle(16, s.Outline, Color.clear, 0f);
                StatusRestartDot = CreateCircle(16, s.Warning, Color.clear, 0f);
            }

            public static void DisposeAll()
            {
                for (int i = 0; i < sCreatedTextures.Count; i++)
                {
                    if (sCreatedTextures[i] != null)
                        UnityEngine.Object.Destroy(sCreatedTextures[i]);
                }
                sCreatedTextures.Clear();
            }

            private static Texture2D Register(Texture2D tex)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                tex.hideFlags = HideFlags.HideAndDontSave;
                sCreatedTextures.Add(tex);
                return tex;
            }

            private static float RoundedBoxSdf(float px, float py, float cx, float cy, float halfW, float halfH, float radius)
            {
                float qx = Mathf.Abs(px - cx) - (halfW - radius);
                float qy = Mathf.Abs(py - cy) - (halfH - radius);
                float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                return outside + inside - radius;
            }

            public static Texture2D CreateRoundedRect(int width, int height, float radius, Color fill, Color border, float borderWidth)
            {
                var tex = new Texture2D(width, height, TextureFormat.ARGB32, false);
                var pixels = new Color[width * height];
                float cx = (width - 1) * 0.5f;
                float cy = (height - 1) * 0.5f;
                float halfW = width * 0.5f - 0.5f;
                float halfH = height * 0.5f - 0.5f;
                float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        float d = RoundedBoxSdf(x, y, cx, cy, halfW, halfH, r);
                        float outerCoverage = Mathf.Clamp01(0.5f - d);
                        if (outerCoverage <= 0f)
                        {
                            pixels[y * width + x] = Color.clear;
                            continue;
                        }

                        Color col;
                        if (borderWidth > 0f && border.a > 0f)
                        {
                            float innerCoverage = Mathf.Clamp01(0.5f - (d + borderWidth));
                            if (fill.a <= 0f)
                            {
                                float ring = Mathf.Clamp01(outerCoverage - innerCoverage);
                                col = new Color(border.r, border.g, border.b, border.a * ring);
                            }
                            else
                            {
                                col = Color.Lerp(border, fill, innerCoverage);
                                col.a = Mathf.Lerp(border.a, fill.a, innerCoverage) * outerCoverage;
                            }
                        }
                        else
                        {
                            col = new Color(fill.r, fill.g, fill.b, fill.a * outerCoverage);
                        }

                        pixels[y * width + x] = col;
                    }
                }

                tex.SetPixels(pixels);
                tex.Apply(false, false);
                return Register(tex);
            }

            public static Texture2D CreateCircle(int size, Color fill, Color border, float borderWidth)
            {
                return CreateRoundedRect(size, size, size * 0.5f, fill, border, borderWidth);
            }

            private static Texture2D CreateSwitch(int width, int height, bool isOn, MD3Theme.ColorScheme s, float hoverAlpha)
            {
                var tex = new Texture2D(width, height, TextureFormat.ARGB32, false);
                var pixels = new Color[width * height];

                float cx = (width - 1) * 0.5f;
                float cy = (height - 1) * 0.5f;
                float halfW = width * 0.5f - 1f;
                float halfH = height * 0.5f - 1f;
                float trackRadius = halfH;

                Color trackFill = isOn ? s.Primary : s.SurfaceContainerHighest;
                Color trackBorder = isOn ? Color.clear : s.Outline;
                float borderW = isOn ? 0f : 1.6f;

                Color thumbColor = isOn ? s.OnPrimary : s.Outline;
                if (hoverAlpha > 0f)
                {
                    trackFill = MD3Theme.Blend(trackFill, isOn ? s.OnPrimary : s.OnSurface, hoverAlpha);
                    thumbColor = MD3Theme.Blend(thumbColor, isOn ? s.PrimaryContainer : s.OnSurface, hoverAlpha * 1.5f);
                }

                float thumbRadius = isOn ? (halfH - 3.2f) : (halfH - 5.2f);
                float thumbCx = isOn ? (width - 1f - halfH) : (1f + halfH);
                float thumbCy = cy;

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        float dTrack = RoundedBoxSdf(x, y, cx, cy, halfW, halfH, trackRadius);
                        float trackCov = Mathf.Clamp01(0.5f - dTrack);
                        Color col = Color.clear;

                        if (trackCov > 0f)
                        {
                            if (borderW > 0f && trackBorder.a > 0f)
                            {
                                float innerCov = Mathf.Clamp01(0.5f - (dTrack + borderW));
                                col = Color.Lerp(trackBorder, trackFill, innerCov);
                                col.a = Mathf.Lerp(trackBorder.a, trackFill.a, innerCov) * trackCov;
                            }
                            else
                            {
                                col = new Color(trackFill.r, trackFill.g, trackFill.b, trackFill.a * trackCov);
                            }
                        }

                        float dx = x - thumbCx;
                        float dy = y - thumbCy;
                        float dThumb = Mathf.Sqrt(dx * dx + dy * dy) - thumbRadius;
                        float thumbCov = Mathf.Clamp01(0.5f - dThumb);
                        if (thumbCov > 0f)
                        {
                            float a = thumbColor.a * thumbCov;
                            col = new Color(
                                Mathf.Lerp(col.r, thumbColor.r, a),
                                Mathf.Lerp(col.g, thumbColor.g, a),
                                Mathf.Lerp(col.b, thumbColor.b, a),
                                Mathf.Clamp01(col.a + a * (1f - col.a))
                            );
                        }

                        pixels[y * width + x] = col;
                    }
                }

                tex.SetPixels(pixels);
                tex.Apply(false, false);
                return Register(tex);
            }
        }
    }
}
