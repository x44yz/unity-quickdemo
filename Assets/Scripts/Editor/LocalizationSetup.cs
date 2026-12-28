using System;
using System.IO;
using QuickDemo.Engine;
using QuickDemo.Game;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuickDemo.Editor
{
    /// <summary>Creates the initial Localization assets and wires the existing Main scene.</summary>
    public static class LocalizationSetup
    {
        const string Root = "Assets/Localization";
        const string MainScenePath = "Assets/Scenes/Main.unity";
        const string EnglishFontPath = "Assets/Art/Fonts/FredokaOne-Regular SDF.asset";
        const string ChineseFontPath = "Assets/Art/Fonts/HuiwenGanghei SDF.asset";

        [MenuItem("Tools/Quick Demo/Localization/Setup")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before setting up localization.");

            var mainScene = SceneManager.GetSceneByPath(MainScenePath);
            if (mainScene.isLoaded && mainScene.isDirty)
                throw new InvalidOperationException("Save Main scene changes before running localization setup.");

            EnsureFolder(Root);
            EnsureFolder(Root + "/Locales");
            EnsureFolder(Root + "/Tables");

            var englishFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(EnglishFontPath);
            var chineseFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChineseFontPath);
            if (englishFont == null || chineseFont == null)
                throw new InvalidOperationException("Both TMP font assets must exist in Assets/Art/Fonts.");

            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, Root + "/Localization Settings.asset");
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
                ConfigureStartupSelectors(settings);
            }
            else if (HasInvalidStartupSelectors(settings))
                ConfigureStartupSelectors(settings);

            var english = EnsureLocale(LocalizationManager.EnglishLocaleCode, "English");
            var chinese = EnsureLocale(LocalizationManager.ChineseLocaleCode, "简体中文");
            var locales = new[] { english, chinese };

            var strings = LocalizationEditorSettings.GetStringTableCollection("UI")
                ?? LocalizationEditorSettings.CreateStringTableCollection("UI", Root + "/Tables", locales);
            foreach (var locale in locales)
            {
                if (!strings.ContainsTable(locale.Identifier))
                    strings.AddNewTable(locale.Identifier);
            }

            AddString(strings, english, "hud.debug.language", "Language: English [F8]");
            AddString(strings, chinese, "hud.debug.language", "语言: 中文 [F8]");
            AddString(strings, english, "hud.debug.language_hint", "F8: language | Esc: unlock/lock cursor");
            AddString(strings, chinese, "hud.debug.language_hint", "F8 切换语言 | Esc 解锁/锁定鼠标");
            strings.SetPreloadTableFlag(true);
            EditorUtility.SetDirty(strings.SharedData);
            EditorUtility.SetDirty(strings);

            var fonts = LocalizationEditorSettings.GetAssetTableCollection("UI Fonts")
                ?? LocalizationEditorSettings.CreateAssetTableCollection("UI Fonts", Root + "/Tables", locales);
            foreach (var locale in locales)
            {
                if (!fonts.ContainsTable(locale.Identifier))
                    fonts.AddNewTable(locale.Identifier);
            }

            fonts.AddAssetToTable(english.Identifier, "Default", englishFont);
            fonts.AddAssetToTable(chinese.Identifier, "Default", chineseFont);
            fonts.SetPreloadTableFlag(true);
            EditorUtility.SetDirty(fonts.SharedData);
            EditorUtility.SetDirty(fonts);
            settings.GetStringDatabase().DefaultTable = "UI";
            settings.GetAssetDatabase().DefaultTable = "UI Fonts";
            EditorUtility.SetDirty(settings);

            SetupScene(englishFont);
            AssetDatabase.SaveAssets();
            Debug.Log("Localization setup complete: en / zh-Hans, UI strings, UI Fonts and PageHUD debug button.");
        }

        [MenuItem("Tools/Quick Demo/Localization/Repair Startup Selectors")]
        public static void RepairStartupSelectors()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before repairing localization settings.");

            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
                throw new InvalidOperationException("Localization Settings are missing. Run Localization/Setup first.");

            if (HasInvalidStartupSelectors(settings))
            {
                ConfigureStartupSelectors(settings);
                AssetDatabase.SaveAssets();
                Debug.Log("Repaired Localization startup selectors: saved language, system language, Chinese fallback.");
            }
            else
                Debug.Log("Localization startup selectors are valid.");
        }

        static bool HasInvalidStartupSelectors(LocalizationSettings settings)
        {
            var selectors = settings.GetStartupLocaleSelectors();
            return selectors.Count == 0 || selectors.Exists(selector => selector == null);
        }

        static void ConfigureStartupSelectors(LocalizationSettings settings)
        {
            var selectors = settings.GetStartupLocaleSelectors();
            selectors.Clear();
            selectors.Add(new PlayerPrefLocaleSelector
            {
                PlayerPreferenceKey = LocalizationManager.LanguagePreferenceKey
            });
            selectors.Add(new SystemLocaleSelector());
            selectors.Add(new SpecificLocaleSelector { LocaleId = LocalizationManager.ChineseLocaleCode });
            EditorUtility.SetDirty(settings);
        }

        static Locale EnsureLocale(string code, string displayName)
        {
            var locale = LocalizationEditorSettings.GetLocale(code);
            if (locale == null)
            {
                locale = Locale.CreateLocale(code);
                locale.name = code;
                locale.LocaleName = displayName;
                AssetDatabase.CreateAsset(locale, Root + "/Locales/" + code + ".asset");
                LocalizationEditorSettings.AddLocale(locale);
            }

            return locale;
        }

        static void AddString(StringTableCollection collection, Locale locale, string key, string value)
        {
            var table = (StringTable)collection.GetTable(locale.Identifier);
            if (table.GetEntry(key) == null)
            {
                table.AddEntry(key, value);
                EditorUtility.SetDirty(table);
            }
        }

        static void SetupScene(TMP_FontAsset initialFont)
        {
            var scene = SceneManager.GetSceneByPath(MainScenePath);
            bool openedHere = !scene.isLoaded;
            if (!openedHere && scene.isDirty)
                throw new InvalidOperationException("Save Main scene changes before running localization setup.");
            if (openedHere)
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);

            try
            {
                var hud = FindInScene<RectTransform>(scene, "PageHUD");
                if (hud == null)
                    throw new InvalidOperationException("Main scene must contain a PageHUD RectTransform.");

                var canvas = hud.GetComponentInParent<Canvas>();
                // This HUD is an overlay; Main currently has no camera assigned to its UI canvas.
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                var manager = FindInScene<LocalizationManager>(scene);
                if (manager == null)
                {
                    var managerObject = new GameObject("LocalizationManager", typeof(LocalizationManager));
                    SceneManager.MoveGameObjectToScene(managerObject, scene);
                }

                if (hud.Find("LocalizationDebugButton") == null)
                {
                    var buttonObject = new GameObject("LocalizationDebugButton", typeof(RectTransform),
                        typeof(CanvasRenderer), typeof(Image), typeof(Button));
                    buttonObject.SetActive(false);
                    buttonObject.layer = hud.gameObject.layer;
                    var rect = (RectTransform)buttonObject.transform;
                    rect.SetParent(hud, false);
                    rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
                    rect.anchoredPosition = new Vector2(-20, -20);
                    rect.sizeDelta = new Vector2(300, 48);
                    buttonObject.GetComponent<Image>().color = new Color(0.1f, 0.16f, 0.23f, 0.95f);

                    var label = CreateLabel(rect, "Label", "hud.debug.language", initialFont, 22);
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = new Vector2(8, 4);
                    label.rectTransform.offsetMax = new Vector2(-8, -4);

                    var hint = CreateLabel(rect, "Hint", "hud.debug.language_hint", initialFont, 14);
                    hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(1, 0);
                    hint.rectTransform.pivot = new Vector2(1, 1);
                    hint.rectTransform.anchoredPosition = new Vector2(0, -8);
                    hint.rectTransform.sizeDelta = new Vector2(380, 26);
                    hint.alignment = TextAlignmentOptions.TopRight;
                    hint.color = new Color(0.88f, 0.92f, 1f);
                    buttonObject.AddComponent<LocalizationDebugButton>();
                    buttonObject.SetActive(true);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (openedHere)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        static TextMeshProUGUI CreateLabel(Transform parent, string name, string key, TMP_FontAsset font, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            text.text = ((StringTable)LocalizationEditorSettings.GetStringTableCollection("UI")
                .GetTable(LocalizationManager.EnglishLocaleCode)).GetEntry(key).LocalizedValue;
            var localized = go.AddComponent<LocalizedTMPText>();
            localized.StringReference.SetReference("UI", key);
            return text;
        }

        static T FindInScene<T>(Scene scene, string name = null) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<T>(true))
            {
                if (name == null || component.name == name)
                    return component;
            }
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }
    }
}
