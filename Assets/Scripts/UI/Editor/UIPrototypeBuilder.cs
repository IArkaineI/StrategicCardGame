using StrategicCardGame.UI;
using StrategicCardGame.UI.Testing;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StrategicCardGame.UI.EditorTools
{
    public static class UIPrototypeBuilder
    {
        private const string PrefabsRoot = "Assets/Prefabs";
        private const string UiPrefabsFolder = "Assets/Prefabs/UI";
        private const string ScenesFolder = "Assets/Scenes";

        private const string CardViewPrefabPath = UiPrefabsFolder + "/CardView.prefab";
        private const string CardBackPrefabPath = UiPrefabsFolder + "/CardBackView.prefab";
        private const string GameScenePath = ScenesFolder + "/Game.unity";

        private static readonly Color TableBackgroundColor = new Color(0.06f, 0.08f, 0.13f, 1f);
        private static readonly Color CardBgColor = new Color(0.12f, 0.15f, 0.21f, 1f);
        private static readonly Color CardArtFallbackColor = new Color(0.16f, 0.20f, 0.28f, 1f);
        private static readonly Color CardBackBgColor = new Color(0.11f, 0.15f, 0.24f, 1f);
        private static readonly Color CardBackEmblemColor = new Color(0.19f, 0.26f, 0.40f, 1f);
        private static readonly Color GoldAccentColor = new Color(0.94f, 0.80f, 0.45f, 1f);

        [MenuItem("Tools/StrategicCardGame/Build UI Prefabs and Game Scene")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder("Assets", "Prefabs");
            EnsureFolder(PrefabsRoot, "UI");
            EnsureFolder("Assets", "Scenes");

            BuildCardViewPrefab();
            BuildCardBackPrefab();
            BuildGameScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[UIPrototypeBuilder] Successfully generated:\n" +
                $"- {CardViewPrefabPath}\n" +
                $"- {CardBackPrefabPath}\n" +
                $"- {GameScenePath}");
        }

        private static void BuildCardViewPrefab()
        {
            GameObject root = CreateUiObject("CardView", null);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(160f, 230f);

            LayoutElement layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = 160f;
            layout.preferredHeight = 230f;

            // Highlight frame sits behind Background with a 5px outset to create a crisp outer border.
            GameObject highlightObj = CreateUiObject("HighlightFrame", root.transform);
            RectTransform highlightRect = highlightObj.GetComponent<RectTransform>();
            StretchFull(highlightRect, -5f, -5f, -5f, -5f);
            Image highlightImage = highlightObj.AddComponent<Image>();
            highlightImage.color = GoldAccentColor;
            highlightImage.raycastTarget = false;
            highlightObj.SetActive(false);

            GameObject bgObj = CreateUiObject("Background", root.transform);
            StretchFull(bgObj.GetComponent<RectTransform>());
            Image bgImage = bgObj.AddComponent<Image>();
            bgImage.color = CardBgColor;
            bgImage.raycastTarget = true;

            GameObject artObj = CreateUiObject("Artwork", bgObj.transform);
            SetAnchors(artObj.GetComponent<RectTransform>(), new Vector2(0.06f, 0.41f), new Vector2(0.94f, 0.95f));
            Image artImage = artObj.AddComponent<Image>();
            artImage.color = CardArtFallbackColor;
            artImage.preserveAspect = true;
            artImage.raycastTarget = false;

            GameObject powerBadgeObj = CreateUiObject("PowerBadge", bgObj.transform);
            RectTransform powerBadgeRect = powerBadgeObj.GetComponent<RectTransform>();
            powerBadgeRect.anchorMin = new Vector2(1f, 1f);
            powerBadgeRect.anchorMax = new Vector2(1f, 1f);
            powerBadgeRect.pivot = new Vector2(1f, 1f);
            powerBadgeRect.anchoredPosition = new Vector2(-6f, -6f);
            powerBadgeRect.sizeDelta = new Vector2(44f, 44f);
            Image powerBadgeImage = powerBadgeObj.AddComponent<Image>();
            powerBadgeImage.color = new Color(0.06f, 0.08f, 0.13f, 0.92f);
            powerBadgeImage.raycastTarget = false;

            TMP_Text powerText = CreateTmpText("PowerText", powerBadgeObj.transform, "0", 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(powerText.rectTransform);
            powerText.raycastTarget = false;

            TMP_Text nameText = CreateTmpText("NameText", bgObj.transform, "Card Name", 15f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(nameText.rectTransform, new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.40f));
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 10f;
            nameText.fontSizeMax = 16f;
            nameText.raycastTarget = false;

            TMP_Text descText = CreateTmpText("DescriptionText", bgObj.transform, "Card ability description.", 11f, FontStyles.Normal, new Color(0.84f, 0.88f, 0.94f, 1f), TextAlignmentOptions.Center);
            SetAnchors(descText.rectTransform, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.26f));
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.enableAutoSizing = true;
            descText.fontSizeMin = 8f;
            descText.fontSizeMax = 11f;
            descText.raycastTarget = false;

            CardView cardView = root.AddComponent<CardView>();
            var so = new SerializedObject(cardView);
            so.FindProperty("backgroundImage").objectReferenceValue = bgImage;
            so.FindProperty("artworkImage").objectReferenceValue = artImage;
            so.FindProperty("highlightFrame").objectReferenceValue = highlightImage;
            so.FindProperty("nameText").objectReferenceValue = nameText;
            so.FindProperty("powerText").objectReferenceValue = powerText;
            so.FindProperty("descriptionText").objectReferenceValue = descText;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, CardViewPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildCardBackPrefab()
        {
            GameObject root = CreateUiObject("CardBackView", null);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(110f, 160f);

            LayoutElement layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = 110f;
            layout.preferredHeight = 160f;

            Image bgImage = root.AddComponent<Image>();
            bgImage.color = CardBackBgColor;
            bgImage.raycastTarget = false;

            GameObject emblemObj = CreateUiObject("Emblem", root.transform);
            StretchFull(emblemObj.GetComponent<RectTransform>(), 10f, 10f, 10f, 10f);
            Image emblemImage = emblemObj.AddComponent<Image>();
            emblemImage.color = CardBackEmblemColor;
            emblemImage.raycastTarget = false;

            TMP_Text label = CreateTmpText("LabelText", emblemObj.transform, "SCG", 20f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            StretchFull(label.rectTransform);
            label.raycastTarget = false;

            CardBackView backView = root.AddComponent<CardBackView>();
            var so = new SerializedObject(backView);
            so.FindProperty("backgroundImage").objectReferenceValue = bgImage;
            so.FindProperty("emblemImage").objectReferenceValue = emblemImage;
            so.FindProperty("labelText").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, CardBackPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildGameScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateMainCamera();
            CreateEventSystem();
            CreateMockMatchSystems();
            CreateGameCanvas();

            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        private static void CreateMainCamera()
        {
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = TableBackgroundColor;

            camObj.AddComponent<AudioListener>();
        }

        private static void CreateEventSystem()
        {
            var eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = eventObj.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private static void CreateMockMatchSystems()
        {
            var systemsObj = new GameObject("MockMatchSystems");
            CoreCardCatalogAdapter catalog = systemsObj.AddComponent<CoreCardCatalogAdapter>();
            catalog.PopulateFromCardsFolder();

            MockCommandGateway gateway = systemsObj.AddComponent<MockCommandGateway>();
            var so = new SerializedObject(gateway);
            so.FindProperty("cardCatalogSource").objectReferenceValue = catalog;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateGameCanvas()
        {
            var canvasObj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // 1. EnemyHandPanel (top strip)
            GameObject enemyHand = CreatePanel("EnemyHandPanel", canvasObj.transform, new Vector2(0.02f, 0.84f), new Vector2(0.98f, 0.99f), new Color(0.04f, 0.06f, 0.10f, 0.50f));
            AddHorizontalCardLayout(enemyHand, 10f);

            // 2. EnemyBoardPanel (upper-mid battlefield)
            GameObject enemyBoard = CreatePanel("EnemyBoardPanel", canvasObj.transform, new Vector2(0.02f, 0.59f), new Vector2(0.98f, 0.83f), new Color(0.18f, 0.09f, 0.12f, 0.55f));
            AddHorizontalCardLayout(enemyBoard, 14f);

            // 3. StatusPanel (center HUD strip)
            BuildStatusPanel(canvasObj.transform);

            // 4. OwnBoardPanel (lower-mid battlefield)
            GameObject ownBoard = CreatePanel("OwnBoardPanel", canvasObj.transform, new Vector2(0.02f, 0.25f), new Vector2(0.98f, 0.49f), new Color(0.08f, 0.15f, 0.20f, 0.55f));
            AddHorizontalCardLayout(ownBoard, 14f);

            // 5. OwnHandPanel (bottom strip)
            GameObject ownHand = CreatePanel("OwnHandPanel", canvasObj.transform, new Vector2(0.02f, 0.01f), new Vector2(0.98f, 0.24f), new Color(0.04f, 0.06f, 0.10f, 0.60f));
            AddHorizontalCardLayout(ownHand, 12f);

            // 6. MulliganPanel (overlay, inactive by default)
            BuildMulliganPanel(canvasObj.transform);

            // 7. ResultPanel (overlay, inactive by default)
            BuildResultPanel(canvasObj.transform);
        }

        private static void BuildStatusPanel(Transform canvasTransform)
        {
            GameObject statusPanel = CreatePanel("StatusPanel", canvasTransform, new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.58f), new Color(0.08f, 0.11f, 0.17f, 0.94f));

            // Left: Enemy stats
            TMP_Text enemyStats = CreateTmpText("EnemyStatsText", statusPanel.transform, "Enemy  |  Score: 0  |  Deck: 15  |  Grave: 0", 20f, FontStyles.Bold, new Color(0.95f, 0.58f, 0.58f, 1f), TextAlignmentOptions.MidlineLeft);
            SetAnchors(enemyStats.rectTransform, new Vector2(0.01f, 0.08f), new Vector2(0.27f, 0.92f));
            enemyStats.enableAutoSizing = true;
            enemyStats.fontSizeMin = 14f;
            enemyStats.fontSizeMax = 20f;

            // Center: Turn/Phase + Target/Error Banner
            TMP_Text turnPhaseText = CreateTmpText("TurnPhaseText", statusPanel.transform, "PHASE: MULLIGAN", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchors(turnPhaseText.rectTransform, new Vector2(0.28f, 0.50f), new Vector2(0.60f, 0.96f));
            turnPhaseText.enableAutoSizing = true;
            turnPhaseText.fontSizeMin = 14f;
            turnPhaseText.fontSizeMax = 22f;

            TMP_Text bannerText = CreateTmpText("BannerText", statusPanel.transform, string.Empty, 17f, FontStyles.Italic, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(bannerText.rectTransform, new Vector2(0.28f, 0.04f), new Vector2(0.60f, 0.48f));
            bannerText.enableAutoSizing = true;
            bannerText.fontSizeMin = 12f;
            bannerText.fontSizeMax = 18f;

            // Mid-right: Own stats
            TMP_Text ownStats = CreateTmpText("OwnStatsText", statusPanel.transform, "You  |  Score: 0  |  Deck: 15  |  Grave: 0", 20f, FontStyles.Bold, new Color(0.55f, 0.88f, 0.96f, 1f), TextAlignmentOptions.MidlineRight);
            SetAnchors(ownStats.rectTransform, new Vector2(0.61f, 0.08f), new Vector2(0.82f, 0.92f));
            ownStats.enableAutoSizing = true;
            ownStats.fontSizeMin = 14f;
            ownStats.fontSizeMax = 20f;

            // Far-right: Action buttons
            GameObject cancelBtnObj = CreateButton("CancelTargetButton", statusPanel.transform, "Cancel", new Color(0.62f, 0.23f, 0.23f, 1f), Color.white, 18f);
            SetAnchors(cancelBtnObj.GetComponent<RectTransform>(), new Vector2(0.83f, 0.14f), new Vector2(0.905f, 0.86f));
            cancelBtnObj.SetActive(false);

            GameObject passBtnObj = CreateButton("PassButton", statusPanel.transform, "PASS", new Color(0.76f, 0.53f, 0.16f, 1f), Color.white, 20f);
            SetAnchors(passBtnObj.GetComponent<RectTransform>(), new Vector2(0.915f, 0.14f), new Vector2(0.99f, 0.86f));
        }

        private static void BuildMulliganPanel(Transform canvasTransform)
        {
            GameObject overlay = CreatePanel("MulliganPanel", canvasTransform, Vector2.zero, Vector2.one, new Color(0.03f, 0.04f, 0.07f, 0.90f));
            GameObject modal = CreatePanel("Content", overlay.transform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), new Color(0.10f, 0.13f, 0.20f, 0.98f));

            TMP_Text title = CreateTmpText("MulliganTitleText", modal.transform, "MULLIGAN PHASE", 36f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));

            TMP_Text remaining = CreateTmpText("MulliganRemainingText", modal.transform, "Click a card to redraw  |  Remaining: 3", 22f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            SetAnchors(remaining.rectTransform, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.87f));

            GameObject cardsArea = CreatePanel("MulliganCardsContainer", modal.transform, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.78f), new Color(0.06f, 0.08f, 0.13f, 0.70f));
            GridLayoutGroup grid = cardsArea.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(160f, 230f);
            grid.spacing = new Vector2(18f, 18f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.MiddleCenter;

            GameObject finishBtn = CreateButton("FinishMulliganButton", modal.transform, "Finish Mulligan", new Color(0.18f, 0.56f, 0.34f, 1f), Color.white, 24f);
            SetAnchors(finishBtn.GetComponent<RectTransform>(), new Vector2(0.38f, 0.04f), new Vector2(0.62f, 0.13f));

            overlay.SetActive(false);
        }

        private static void BuildResultPanel(Transform canvasTransform)
        {
            GameObject overlay = CreatePanel("ResultPanel", canvasTransform, Vector2.zero, Vector2.one, new Color(0.03f, 0.04f, 0.07f, 0.90f));
            GameObject modal = CreatePanel("Content", overlay.transform, new Vector2(0.28f, 0.25f), new Vector2(0.72f, 0.75f), new Color(0.10f, 0.13f, 0.20f, 0.98f));

            TMP_Text title = CreateTmpText("ResultTitleText", modal.transform, "MATCH OVER", 46f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.88f));

            TMP_Text score = CreateTmpText("ResultScoreText", modal.transform, "You 0  -  0 Enemy", 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchors(score.rectTransform, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.62f));

            TMP_Text detail = CreateTmpText("ResultDetailText", modal.transform, string.Empty, 20f, FontStyles.Normal, new Color(0.78f, 0.83f, 0.90f, 1f), TextAlignmentOptions.Center);
            SetAnchors(detail.rectTransform, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.42f));

            GameObject restartBtn = CreateButton("RestartButton", modal.transform, "Play Again", new Color(0.20f, 0.46f, 0.74f, 1f), Color.white, 24f);
            SetAnchors(restartBtn.GetComponent<RectTransform>(), new Vector2(0.30f, 0.08f), new Vector2(0.70f, 0.24f));

            overlay.SetActive(false);
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject obj = CreateUiObject(name, parent);
            SetAnchors(obj.GetComponent<RectTransform>(), anchorMin, anchorMax);
            Image image = obj.AddComponent<Image>();
            image.color = color;
            return obj;
        }

        private static void AddHorizontalCardLayout(GameObject target, float spacing)
        {
            HorizontalLayoutGroup layout = target.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(16, 16, 8, 8);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private static GameObject CreateButton(string name, Transform parent, string label, Color backgroundColor, Color textColor, float fontSize)
        {
            GameObject obj = CreateUiObject(name, parent);
            Image image = obj.AddComponent<Image>();
            image.color = backgroundColor;

            Button button = obj.AddComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
            button.colors = colors;

            TMP_Text tmp = CreateTmpText("Label", obj.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            StretchFull(tmp.rectTransform, 6f, 6f, 4f, 4f);
            tmp.raycastTarget = false;
            return obj;
        }

        private static TMP_Text CreateTmpText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment)
        {
            GameObject obj = CreateUiObject(name, parent);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            return tmp;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            if (parent != null)
            {
                obj.transform.SetParent(parent, false);
            }
            return obj;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void StretchFull(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string fullPath = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
