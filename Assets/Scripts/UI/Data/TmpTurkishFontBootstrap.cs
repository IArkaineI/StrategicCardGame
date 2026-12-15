using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace StrategicCardGame.UI
{
    public static class TmpTurkishFontBootstrap
    {
        private const string TurkishCharacters = "ğĞıİşŞçÇöÖüÜ";
        private static readonly string[] WindowsFontFileNames = { "segoeui.ttf", "arial.ttf", "tahoma.ttf", "verdana.ttf" };
        private static readonly string[] SystemFontFamilies = { "Segoe UI", "Arial", "Tahoma", "Liberation Sans" };

        private static TMP_FontAsset _runtimeFallbackFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeRuntimeFallback()
        {
            EnsureTurkishFallback();
#if UNITY_EDITOR
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
#endif
        }

        public static void EnsureTurkishFallback()
        {
            if (_runtimeFallbackFont == null)
            {
                _runtimeFallbackFont = CreateDynamicTurkishFontAsset();
                if (_runtimeFallbackFont == null)
                {
                    Debug.LogWarning("[TmpTurkishFontBootstrap] Unable to create dynamic Turkish fallback font.");
                    return;
                }

                _runtimeFallbackFont.name = "RuntimeTurkishFallback_SDF";
                _runtimeFallbackFont.hideFlags = HideFlags.HideAndDontSave;
                _runtimeFallbackFont.TryAddCharacters(TurkishCharacters);
            }

            RegisterIntoList(TMP_Settings.fallbackFontAssets, _runtimeFallbackFont);

            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            if (defaultFont != null)
            {
                if (defaultFont.fallbackFontAssetTable == null)
                {
                    defaultFont.fallbackFontAssetTable = new List<TMP_FontAsset>();
                }

                RegisterIntoList(defaultFont.fallbackFontAssetTable, _runtimeFallbackFont);
            }
        }

        private static TMP_FontAsset CreateDynamicTurkishFontAsset()
        {
            // 1. Direct OS font file path (fast, zero-warning on Windows via FontEngine.LoadFontFace(filePath)).
            string fontsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            if (!string.IsNullOrEmpty(fontsFolder) && Directory.Exists(fontsFolder))
            {
                for (int i = 0; i < WindowsFontFileNames.Length; i++)
                {
                    string fontPath = Path.Combine(fontsFolder, WindowsFontFileNames[i]);
                    if (!File.Exists(fontPath)) continue;

                    TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(
                        fontPath,
                        0,
                        90,
                        9,
                        GlyphRenderMode.SDFAA,
                        1024,
                        1024);

                    if (asset != null)
                    {
                        return asset;
                    }
                }
            }

            // 2. Cross-platform fallback via system font family lookup.
            for (int i = 0; i < SystemFontFamilies.Length; i++)
            {
                TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(SystemFontFamilies[i], "Regular", 90);
                if (asset != null)
                {
                    return asset;
                }
            }

            return null;
        }

        private static void RegisterIntoList(List<TMP_FontAsset> list, TMP_FontAsset fallback)
        {
            if (list == null || fallback == null) return;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] == null)
                {
                    list.RemoveAt(i);
                }
            }

            if (!list.Contains(fallback))
            {
                list.Add(fallback);
            }
        }

#if UNITY_EDITOR
        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingPlayMode) return;

            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            CleanupRuntimeFallback();
        }

        private static void CleanupRuntimeFallback()
        {
            if (_runtimeFallbackFont == null) return;

            TMP_Settings.fallbackFontAssets?.Remove(_runtimeFallbackFont);
            TMP_Settings.defaultFontAsset?.fallbackFontAssetTable?.Remove(_runtimeFallbackFont);
            UnityEngine.Object.DestroyImmediate(_runtimeFallbackFont);
            _runtimeFallbackFont = null;
        }
#endif
    }
}
