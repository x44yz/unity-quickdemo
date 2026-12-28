using System;
using QuickDemo.Engine;
using QuickDemo.Game;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuickDemo.Editor
{
    public static class PickupInteractionSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string MaterialPath = "Assets/Art/Materials/MAT_ItemOutline.mat";

        [MenuItem("Tools/Quick Demo/Pickup/Setup Main Scene")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before configuring pickups.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.isLoaded;
            if (!openedHere && scene.isDirty)
                throw new InvalidOperationException("Save Main scene changes before configuring pickups.");
            if (openedHere)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                var player = Find<PlayerCharacterController>(scene);
                var hudRect = Find<RectTransform>(scene, "PageHUD");
                var itemTransform = Find<Transform>(scene, "Item");
                var crosshair = Find<Image>(scene, "Crosshair");
                if (player == null || player.PlayerCamera == null || hudRect == null
                    || itemTransform == null || crosshair == null)
                    throw new InvalidOperationException("Main must contain Player, Item, PageHUD and Crosshair.");

                var strings = LocalizationEditorSettings.GetStringTableCollection("UI");
                if (strings == null)
                    throw new InvalidOperationException("Run Localization/Setup before configuring pickups.");
                AddString(strings, "en", "Press E to pick up");
                AddString(strings, "zh-Hans", "按 E 拾取");
                EditorUtility.SetDirty(strings.SharedData);

                var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if (material == null)
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Shaders/ItemOutline.shader");
                    if (shader == null) throw new InvalidOperationException("ItemOutline shader is missing.");
                    material = new Material(shader) { name = "MAT_ItemOutline" };
                    AssetDatabase.CreateAsset(material, MaterialPath);
                }
                var outline = itemTransform.GetComponent<ItemOutline>() ?? itemTransform.gameObject.AddComponent<ItemOutline>();
                outline.OutlineMaterial = material;
                if (itemTransform.GetComponent<PickupItem>() == null)
                    itemTransform.gameObject.AddComponent<PickupItem>();
                if (itemTransform.GetComponentsInChildren<Collider>(true).Length == 0)
                    itemTransform.gameObject.AddComponent<BoxCollider>();

                var hud = hudRect.GetComponent<PickupHUD>() ?? hudRect.gameObject.AddComponent<PickupHUD>();
                hud.Crosshair = crosshair;
                crosshair.raycastTarget = false;
                var prompt = hudRect.Find("PickupPrompt");
                if (prompt == null)
                    prompt = CreatePrompt(hudRect);
                hud.PickupPrompt = prompt.gameObject;
                prompt.gameObject.SetActive(false);

                var hand = player.PlayerCamera.transform.Find("PickupHandTarget");
                if (hand == null)
                {
                    hand = new GameObject("PickupHandTarget").transform;
                    hand.SetParent(player.PlayerCamera.transform, false);
                    hand.localPosition = new Vector3(0.32f, -0.24f, 0.65f);
                }
                var interactor = player.GetComponent<PlayerItemInteractor>() ?? player.gameObject.AddComponent<PlayerItemInteractor>();
                interactor.ViewCamera = player.PlayerCamera;
                interactor.PickupHandTarget = hand;
                interactor.HUD = hud;
                if (PrefabUtility.IsPartOfPrefabInstance(player))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(interactor);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("Pickup ready: center aim, outline, localized E prompt, and DOTween flight to PickupHandTarget.");
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void AddString(StringTableCollection collection, string locale, string value)
        {
            var table = (StringTable)collection.GetTable(locale);
            if (table == null) throw new InvalidOperationException("Missing UI table for " + locale);
            if (table.GetEntry("hud.pickup.prompt") == null)
            {
                table.AddEntry("hud.pickup.prompt", value);
                EditorUtility.SetDirty(table);
            }
        }

        static Transform CreatePrompt(Transform hud)
        {
            var go = new GameObject("PickupPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.SetActive(false);
            go.layer = hud.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(hud, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0, -44);
            rect.sizeDelta = new Vector2(260, 38);
            var background = go.GetComponent<Image>();
            background.color = new Color(0.06f, 0.1f, 0.14f, 0.85f);
            background.raycastTarget = false;

            var label = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            label.layer = go.layer;
            label.transform.SetParent(rect, false);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Fonts/FredokaOne-Regular SDF.asset");
            text.fontSize = 22;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            text.text = string.Empty;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(8, 2);
            text.rectTransform.offsetMax = new Vector2(-8, -2);
            label.AddComponent<LocalizedTMPText>().StringReference.SetReference("UI", "hud.pickup.prompt");
            return rect;
        }

        static T Find<T>(Scene scene, string name = null) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<T>(true))
                if (name == null || string.Equals(component.name, name, StringComparison.OrdinalIgnoreCase))
                    return component;
            return null;
        }
    }
}
