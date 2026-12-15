using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace StrategicCardGame.UI
{
    public static class TmpTurkishFontBootstrap
    {
        private const string TurkishCharacters = "ğĞıİşŞçÇöÖüÜ";
        private static readonly string[] PreferredOsFonts = { "Segoe UI", "Arial", "Tahoma", "Verdana" };

        private static TMP_FontAsset _runtimeFallbackFont;
        private static Font _runtimeOsFont;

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
                _runtimeOsFont = Font.CreateDynamicFontFromOSFont(PreferredOsFonts, 32);
                if (_runtimeOsFont == null)
                {
                    Debug.LogWarning("[TmpTurkishFontBootstrap] Could not load an OS font for Turkish fallback.");
                    return;
                }

                _runtimeFallbackFont = TMP_FontAsset.CreateFontAsset(_runtimeOsFont);
                if (_runtimeFallbackFont == null)
                {
                    Debug.LogWarning("[TmpTurkishFontBootstrap] Failed to create dynamic TMP_FontAsset.");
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
            if (_runtimeFallbackFont != null)
            {
                TMP_Settings.fallbackFontAssets?.Remove(_runtimeFallbackFont);
                TMP_Settings.defaultFontAsset?.fallbackFontAssetTable?.Remove(_runtimeFallbackFont);
                Object.DestroyImmediate(_runtimeFallbackFont);
                _runtimeFallbackFont = null;
            }

            if (_runtimeOsFont != null)
            {
                Object.DestroyImmediate(_runtimeOsFont);
                _runtimeOsFont = null;
            }
        }
#endif
    }
}
