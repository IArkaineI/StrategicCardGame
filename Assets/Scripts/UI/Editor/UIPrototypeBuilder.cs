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
        private const string GameUICanvasPrefabPath = UiPrefabsFolder + "/GameUICanvas.prefab";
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

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            bool prefabBuilt = BuildGameUICanvasPrefab();
            if (!prefabBuilt)
            {
                return;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            bool sceneBuilt = BuildGameScene();
            if (!sceneBuilt)
            {
                return;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[UIPrototypeBuilder] Successfully built and verified:\n" +
                $"- {CardViewPrefabPath}\n" +
                $"- {CardBackPrefabPath}\n" +
                $"- {GameUICanvasPrefabPath} (self-contained drag-and-drop UI prefab)\n" +
                $"- {GameScenePath} (instantiates GameUICanvas.prefab, all references verified)");
        }

        private static void BuildCardViewPrefab()
        {
            GameObject root = CreateUiObject("CardView", null);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(160f, 230f);

            LayoutElement layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = 160f;
            layout.preferredHeight = 230f;

            // Highlight frame sits behind Background with a 5px outset to form a crisp outer border.
            GameObject highlightObj = CreateUiObject("HighlightFrame", root.transform);
            StretchFull(highlightObj.GetComponent<RectTransform>(), -5f, -5f, -5f, -5f);
            Image highlightImage = highlightObj.AddComponent<Image>();
            highlightImage.color = GoldAccentColor;
            highlightImage.raycastTarget = false;
            highlightObj.SetActive(false);

            GameObject bgObj = CreateUiObject("Background", root.transform);
            StretchFull(bgObj.GetComponent<RectTransform>());
            Image bgImage = bgObj.AddComponent<Image>();
            bgImage.color = CardBgColor;
            bgImage.raycastTarget = true;

            // Enlarged artwork area (full card face art already contains title; nameText is fallback only).
            GameObject artObj = CreateUiObject("Artwork", bgObj.transform);
            SetAnchors(artObj.GetComponent<RectTransform>(), new Vector2(0.04f, 0.25f), new Vector2(0.96f, 0.97f));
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
            powerBadgeImage.color = new Color(0.06f, 0.08f, 0.13f, 0.94f);
            powerBadgeImage.raycastTarget = false;

            TMP_Text powerText = CreateTmpText("PowerText", powerBadgeObj.transform, "0", 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(powerText.rectTransform);
            powerText.raycastTarget = false;

            // Fallback name overlay shown only when Artwork is null (e.g. Siren).
            TMP_Text nameText = CreateTmpText("NameText", bgObj.transform, "Card Name", 18f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(nameText.rectTransform, new Vector2(0.06f, 0.48f), new Vector2(0.94f, 0.70f));
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 12f;
            nameText.fontSizeMax = 19f;
            nameText.raycastTarget = false;

            TMP_Text descText = CreateTmpText("DescriptionText", bgObj.transform, "Card ability description.", 11f, FontStyles.Normal, new Color(0.84f, 0.88f, 0.94f, 1f), TextAlignmentOptions.Center);
            SetAnchors(descText.rectTransform, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.24f));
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

        private static bool BuildGameUICanvasPrefab()
        {
            GameObject cardViewGo = AssetDatabase.LoadAssetAtPath<GameObject>(CardViewPrefabPath);
            GameObject cardBackGo = AssetDatabase.LoadAssetAtPath<GameObject>(CardBackPrefabPath);
            CardView cardViewPrefab = cardViewGo != null ? cardViewGo.GetComponent<CardView>() : null;
            CardBackView cardBackPrefab = cardBackGo != null ? cardBackGo.GetComponent<CardBackView>() : null;

            if (cardViewPrefab == null || cardBackPrefab == null)
            {
                Debug.LogError(
                    $"[UIPrototypeBuilder] Failed to load card prefabs for GameUICanvas. " +
                    $"CardView={cardViewPrefab != null}, CardBackView={cardBackPrefab != null}.");
                return false;
            }

            GameObject canvasRoot = CreateSelfContainedGameUICanvas(cardViewPrefab, cardBackPrefab);
            bool validBeforeSave = VerifyGameUICanvas(canvasRoot, "GameUICanvas (pre-save)");

            if (!validBeforeSave)
            {
                Object.DestroyImmediate(canvasRoot);
                Debug.LogError("[UIPrototypeBuilder] GameUICanvas failed pre-save verification. Prefab was NOT saved.");
                return false;
            }

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(canvasRoot, GameUICanvasPrefabPath);
            Object.DestroyImmediate(canvasRoot);

            if (savedPrefab == null)
            {
                Debug.LogError($"[UIPrototypeBuilder] Failed to save prefab at '{GameUICanvasPrefabPath}'.");
                return false;
            }

            return true;
        }

        private static bool BuildGameScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Load GameUICanvas prefab AFTER NewScene because NewScene unloads unreferenced assets.
            GameObject uiCanvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameUICanvasPrefabPath);
            if (uiCanvasPrefab == null)
            {
                Debug.LogError($"[UIPrototypeBuilder] Failed to load '{GameUICanvasPrefabPath}' after NewScene.");
                return false;
            }

            CreateMainCamera();
            CreateEventSystem();

            GameObject uiCanvasInstance = (GameObject)PrefabUtility.InstantiatePrefab(uiCanvasPrefab);
            if (uiCanvasInstance == null)
            {
                Debug.LogError("[UIPrototypeBuilder] Failed to instantiate GameUICanvas prefab into Game.unity.");
                return false;
            }

            if (!VerifyGameUICanvas(uiCanvasInstance, "Game.unity -> GameUICanvas"))
            {
                Debug.LogError("[UIPrototypeBuilder] One or more UI references failed verification in Game.unity. Scene was NOT saved.");
                return false;
            }

            EditorSceneManager.SaveScene(scene, GameScenePath);
            return true;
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

        private static GameObject CreateSelfContainedGameUICanvas(CardView cardViewPrefab, CardBackView cardBackPrefab)
        {
            var canvasObj = new GameObject("GameUICanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Self-contained catalog (25 cards) + offline MockCommandGateway (starts idle until Offline Demo is clicked).
            CoreCardCatalogAdapter catalog = canvasObj.AddComponent<CoreCardCatalogAdapter>();
            catalog.PopulateFromCardsFolder();

            MockCommandGateway gateway = canvasObj.AddComponent<MockCommandGateway>();
            var gwSo = new SerializedObject(gateway);
            gwSo.FindProperty("cardCatalogSource").objectReferenceValue = catalog;
            gwSo.FindProperty("startMatchOnStart").boolValue = false;
            gwSo.ApplyModifiedPropertiesWithoutUndo();

            // 1. EnemyHandPanel (top strip)
            GameObject enemyHandObj = CreatePanel("EnemyHandPanel", canvasObj.transform, new Vector2(0.02f, 0.84f), new Vector2(0.98f, 0.99f), new Color(0.04f, 0.06f, 0.10f, 0.50f));
            HorizontalLayoutGroup enemyHandLayout = AddHorizontalCardLayout(enemyHandObj, 8f);
            EnemyHandUI enemyHandUI = enemyHandObj.AddComponent<EnemyHandUI>();
            var enemyHandSo = new SerializedObject(enemyHandUI);
            enemyHandSo.FindProperty("cardsContainer").objectReferenceValue = enemyHandObj.transform;
            enemyHandSo.FindProperty("cardBackPrefab").objectReferenceValue = cardBackPrefab;
            enemyHandSo.FindProperty("layoutGroup").objectReferenceValue = enemyHandLayout;
            enemyHandSo.ApplyModifiedPropertiesWithoutUndo();

            // 2. EnemyBoardPanel (upper-mid battlefield)
            GameObject enemyBoardObj = CreatePanel("EnemyBoardPanel", canvasObj.transform, new Vector2(0.02f, 0.59f), new Vector2(0.98f, 0.83f), new Color(0.18f, 0.09f, 0.12f, 0.55f));
            HorizontalLayoutGroup enemyBoardLayout = AddHorizontalCardLayout(enemyBoardObj, 12f);

            // 3. StatusPanel (center HUD strip)
            StatusPanelUI statusPanelUI = BuildStatusPanel(canvasObj.transform);

            // 4. OwnBoardPanel (lower-mid battlefield)
            GameObject ownBoardObj = CreatePanel("OwnBoardPanel", canvasObj.transform, new Vector2(0.02f, 0.25f), new Vector2(0.98f, 0.49f), new Color(0.08f, 0.15f, 0.20f, 0.55f));
            HorizontalLayoutGroup ownBoardLayout = AddHorizontalCardLayout(ownBoardObj, 12f);

            BoardUI boardUI = canvasObj.AddComponent<BoardUI>();
            var boardSo = new SerializedObject(boardUI);
            boardSo.FindProperty("ownBoardContainer").objectReferenceValue = ownBoardObj.transform;
            boardSo.FindProperty("enemyBoardContainer").objectReferenceValue = enemyBoardObj.transform;
            boardSo.FindProperty("cardViewPrefab").objectReferenceValue = cardViewPrefab;
            boardSo.FindProperty("ownLayoutGroup").objectReferenceValue = ownBoardLayout;
            boardSo.FindProperty("enemyLayoutGroup").objectReferenceValue = enemyBoardLayout;
            boardSo.ApplyModifiedPropertiesWithoutUndo();

            // 5. OwnHandPanel (bottom strip)
            GameObject ownHandObj = CreatePanel("OwnHandPanel", canvasObj.transform, new Vector2(0.02f, 0.01f), new Vector2(0.98f, 0.24f), new Color(0.04f, 0.06f, 0.10f, 0.60f));
            HorizontalLayoutGroup ownHandLayout = AddHorizontalCardLayout(ownHandObj, 6f);
            HandUI handUI = ownHandObj.AddComponent<HandUI>();
            var handSo = new SerializedObject(handUI);
            handSo.FindProperty("cardsContainer").objectReferenceValue = ownHandObj.transform;
            handSo.FindProperty("cardViewPrefab").objectReferenceValue = cardViewPrefab;
            handSo.FindProperty("layoutGroup").objectReferenceValue = ownHandLayout;
            handSo.FindProperty("defaultSpacing").floatValue = 6f;
            handSo.ApplyModifiedPropertiesWithoutUndo();

            // 6. MulliganPanel (overlay, 2x5 GridLayoutGroup)
            MulliganPanelUI mulliganPanelUI = BuildMulliganPanel(canvasObj.transform, cardViewPrefab);

            // 7. CardPreviewPanel (right-edge non-blocking hover preview; renders above Mulligan & board)
            CardPreviewPanelUI previewPanelUI = BuildCardPreviewPanel(canvasObj.transform);

            // 8. ResultPanel (overlay with Restart + Back to Lobby)
            ResultPanelUI resultPanelUI = BuildResultPanel(canvasObj.transform);

            // 9. LobbyPanel (top-most startup overlay, active by default)
            LobbyPanelUI lobbyPanelUI = BuildLobbyPanel(canvasObj.transform);

            // 10. GameUIController orchestrator
            GameUIController controller = canvasObj.AddComponent<GameUIController>();
            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("gatewaySource").objectReferenceValue = gateway;
            ctrlSo.FindProperty("catalogSource").objectReferenceValue = catalog;
            ctrlSo.FindProperty("statusPanel").objectReferenceValue = statusPanelUI;
            ctrlSo.FindProperty("handUI").objectReferenceValue = handUI;
            ctrlSo.FindProperty("enemyHandUI").objectReferenceValue = enemyHandUI;
            ctrlSo.FindProperty("boardUI").objectReferenceValue = boardUI;
            ctrlSo.FindProperty("mulliganPanel").objectReferenceValue = mulliganPanelUI;
            ctrlSo.FindProperty("resultPanel").objectReferenceValue = resultPanelUI;
            ctrlSo.FindProperty("cardPreviewPanel").objectReferenceValue = previewPanelUI;
            ctrlSo.FindProperty("lobbyPanel").objectReferenceValue = lobbyPanelUI;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            return canvasObj;
        }

        private static bool VerifyGameUICanvas(GameObject canvasObj, string context)
        {
            if (canvasObj == null)
            {
                Debug.LogError($"[UIPrototypeBuilder] ({context}) canvasObj is null.");
                return false;
            }

            CoreCardCatalogAdapter catalog = canvasObj.GetComponent<CoreCardCatalogAdapter>();
            MockCommandGateway gateway = canvasObj.GetComponent<MockCommandGateway>();
            GameUIController controller = canvasObj.GetComponent<GameUIController>();
            BoardUI boardUI = canvasObj.GetComponent<BoardUI>();
            MulliganPanelUI mulliganPanelUI = canvasObj.GetComponent<MulliganPanelUI>();
            CardPreviewPanelUI previewPanelUI = canvasObj.GetComponent<CardPreviewPanelUI>();
            ResultPanelUI resultPanelUI = canvasObj.GetComponent<ResultPanelUI>();
            LobbyPanelUI lobbyPanelUI = canvasObj.GetComponent<LobbyPanelUI>();
            HandUI handUI = canvasObj.GetComponentInChildren<HandUI>(true);
            EnemyHandUI enemyHandUI = canvasObj.GetComponentInChildren<EnemyHandUI>(true);
            StatusPanelUI statusPanelUI = canvasObj.GetComponentInChildren<StatusPanelUI>(true);

            bool ok = true;
            ok &= VerifyObjectReference(gateway, "cardCatalogSource");
            ok &= VerifyObjectReference(boardUI, "cardViewPrefab");
            ok &= VerifyObjectReference(mulliganPanelUI, "cardViewPrefab");
            ok &= VerifyObjectReference(handUI, "cardViewPrefab");
            ok &= VerifyObjectReference(enemyHandUI, "cardBackPrefab");
            ok &= VerifyObjectReference(statusPanelUI, "passButton");
            ok &= VerifyObjectReference(previewPanelUI, "panelRoot");
            ok &= VerifyObjectReference(lobbyPanelUI, "panelRoot");
            ok &= VerifyObjectReference(lobbyPanelUI, "offlineDemoButton");
            ok &= VerifyObjectReference(lobbyPanelUI, "roomCodeInput");
            ok &= VerifyObjectReference(resultPanelUI, "backToLobbyButton");
            ok &= VerifyObjectReference(controller, "gatewaySource");
            ok &= VerifyObjectReference(controller, "catalogSource");
            ok &= VerifyObjectReference(controller, "cardPreviewPanel");
            ok &= VerifyObjectReference(controller, "lobbyPanel");

            if (catalog != null)
            {
                var catalogSo = new SerializedObject(catalog);
                SerializedProperty cardsProp = catalogSo.FindProperty("cardAssets");
                if (cardsProp == null || cardsProp.arraySize < 25)
                {
                    Debug.LogError($"[UIPrototypeBuilder] ({context}) CoreCardCatalogAdapter expected 25 cards, found {cardsProp?.arraySize ?? 0}.");
                    ok = false;
                }
            }
            else
            {
                Debug.LogError($"[UIPrototypeBuilder] ({context}) Missing CoreCardCatalogAdapter.");
                ok = false;
            }

            return ok;
        }

        private static StatusPanelUI BuildStatusPanel(Transform canvasTransform)
        {
            GameObject statusPanel = CreatePanel("StatusPanel", canvasTransform, new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.58f), new Color(0.08f, 0.11f, 0.17f, 0.94f));

            TMP_Text enemyStats = CreateTmpText("EnemyStatsText", statusPanel.transform, "Enemy | Score: 0 | Deck: 15 | Grave: 0", 19f, FontStyles.Bold, new Color(0.95f, 0.58f, 0.58f, 1f), TextAlignmentOptions.MidlineLeft);
            SetAnchors(enemyStats.rectTransform, new Vector2(0.01f, 0.08f), new Vector2(0.29f, 0.92f));
            enemyStats.textWrappingMode = TextWrappingModes.NoWrap;
            enemyStats.enableAutoSizing = true;
            enemyStats.fontSizeMin = 12f;
            enemyStats.fontSizeMax = 19f;

            TMP_Text turnPhaseText = CreateTmpText("TurnPhaseText", statusPanel.transform, "PHASE: LOBBY", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchors(turnPhaseText.rectTransform, new Vector2(0.30f, 0.50f), new Vector2(0.55f, 0.96f));
            turnPhaseText.textWrappingMode = TextWrappingModes.NoWrap;
            turnPhaseText.enableAutoSizing = true;
            turnPhaseText.fontSizeMin = 13f;
            turnPhaseText.fontSizeMax = 22f;

            TMP_Text bannerText = CreateTmpText("BannerText", statusPanel.transform, string.Empty, 16f, FontStyles.Italic, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(bannerText.rectTransform, new Vector2(0.30f, 0.04f), new Vector2(0.55f, 0.48f));
            bannerText.textWrappingMode = TextWrappingModes.NoWrap;
            bannerText.enableAutoSizing = true;
            bannerText.fontSizeMin = 11f;
            bannerText.fontSizeMax = 17f;

            TMP_Text ownStats = CreateTmpText("OwnStatsText", statusPanel.transform, "You | Score: 0 | Deck: 15 | Grave: 0", 19f, FontStyles.Bold, new Color(0.55f, 0.88f, 0.96f, 1f), TextAlignmentOptions.MidlineRight);
            SetAnchors(ownStats.rectTransform, new Vector2(0.56f, 0.08f), new Vector2(0.83f, 0.92f));
            ownStats.textWrappingMode = TextWrappingModes.NoWrap;
            ownStats.enableAutoSizing = true;
            ownStats.fontSizeMin = 12f;
            ownStats.fontSizeMax = 19f;

            Button cancelButton = CreateButton("CancelTargetButton", statusPanel.transform, "Cancel", new Color(0.62f, 0.23f, 0.23f, 1f), Color.white, 18f, out _);
            SetAnchors(cancelButton.GetComponent<RectTransform>(), new Vector2(0.84f, 0.14f), new Vector2(0.91f, 0.86f));
            cancelButton.gameObject.SetActive(false);

            Button passButton = CreateButton("PassButton", statusPanel.transform, "PASS", new Color(0.76f, 0.53f, 0.16f, 1f), Color.white, 20f, out _);
            SetAnchors(passButton.GetComponent<RectTransform>(), new Vector2(0.918f, 0.14f), new Vector2(0.99f, 0.86f));

            StatusPanelUI statusUI = statusPanel.AddComponent<StatusPanelUI>();
            var so = new SerializedObject(statusUI);
            so.FindProperty("enemyStatsText").objectReferenceValue = enemyStats;
            so.FindProperty("ownStatsText").objectReferenceValue = ownStats;
            so.FindProperty("turnPhaseText").objectReferenceValue = turnPhaseText;
            so.FindProperty("bannerText").objectReferenceValue = bannerText;
            so.FindProperty("passButton").objectReferenceValue = passButton;
            so.FindProperty("cancelTargetButton").objectReferenceValue = cancelButton;
            so.ApplyModifiedPropertiesWithoutUndo();

            return statusUI;
        }

        private static MulliganPanelUI BuildMulliganPanel(Transform canvasTransform, CardView cardViewPrefab)
        {
            GameObject overlay = CreatePanel("MulliganPanel", canvasTransform, Vector2.zero, Vector2.one, new Color(0.03f, 0.04f, 0.07f, 0.90f));
            GameObject modal = CreatePanel("Content", overlay.transform, new Vector2(0.05f, 0.06f), new Vector2(0.79f, 0.94f), new Color(0.10f, 0.13f, 0.20f, 0.98f));

            TMP_Text title = CreateTmpText("MulliganTitleText", modal.transform, "MULLIGAN PHASE", 36f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.89f), new Vector2(0.95f, 0.97f));

            TMP_Text remaining = CreateTmpText("MulliganRemainingText", modal.transform, "Click a card to redraw  |  Remaining: 3", 22f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            SetAnchors(remaining.rectTransform, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.88f));

            GameObject cardsArea = CreatePanel("MulliganCardsContainer", modal.transform, new Vector2(0.03f, 0.15f), new Vector2(0.97f, 0.80f), new Color(0.06f, 0.08f, 0.13f, 0.70f));
            GridLayoutGroup grid = cardsArea.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(160f, 230f);
            grid.spacing = new Vector2(16f, 16f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.MiddleCenter;

            Button finishBtn = CreateButton("FinishMulliganButton", modal.transform, "Finish Mulligan", new Color(0.18f, 0.56f, 0.34f, 1f), Color.white, 24f, out TMP_Text finishLabel);
            SetAnchors(finishBtn.GetComponent<RectTransform>(), new Vector2(0.36f, 0.03f), new Vector2(0.64f, 0.12f));

            MulliganPanelUI mulliganUI = canvasTransform.gameObject.AddComponent<MulliganPanelUI>();
            var so = new SerializedObject(mulliganUI);
            so.FindProperty("panelRoot").objectReferenceValue = overlay;
            so.FindProperty("cardsContainer").objectReferenceValue = cardsArea.transform;
            so.FindProperty("cardViewPrefab").objectReferenceValue = cardViewPrefab;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("remainingText").objectReferenceValue = remaining;
            so.FindProperty("finishMulliganButton").objectReferenceValue = finishBtn;
            so.FindProperty("finishButtonLabel").objectReferenceValue = finishLabel;
            so.ApplyModifiedPropertiesWithoutUndo();

            overlay.SetActive(false);
            return mulliganUI;
        }

        private static CardPreviewPanelUI BuildCardPreviewPanel(Transform canvasTransform)
        {
            GameObject previewRoot = CreatePanel("CardPreviewPanel", canvasTransform, new Vector2(0.805f, 0.24f), new Vector2(0.99f, 0.84f), new Color(0.08f, 0.10f, 0.16f, 0.96f));
            Image rootImg = previewRoot.GetComponent<Image>();
            rootImg.raycastTarget = false;

            CanvasGroup cg = previewRoot.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            // Subtle gold top accent strip
            GameObject borderStrip = CreatePanel("TopAccent", previewRoot.transform, new Vector2(0f, 0.985f), Vector2.one, GoldAccentColor);
            borderStrip.GetComponent<Image>().raycastTarget = false;

            GameObject artObj = CreateUiObject("PreviewArtwork", previewRoot.transform);
            SetAnchors(artObj.GetComponent<RectTransform>(), new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.96f));
            Image artImg = artObj.AddComponent<Image>();
            artImg.color = CardArtFallbackColor;
            artImg.preserveAspect = true;
            artImg.raycastTarget = false;

            TMP_Text nameText = CreateTmpText("PreviewNameText", previewRoot.transform, "Card Name", 28f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(nameText.rectTransform, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.42f));
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 18f;
            nameText.fontSizeMax = 28f;
            nameText.raycastTarget = false;

            TMP_Text powerText = CreateTmpText("PreviewPowerText", previewRoot.transform, "Güç: 0", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchors(powerText.rectTransform, new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.34f));
            powerText.enableAutoSizing = true;
            powerText.fontSizeMin = 16f;
            powerText.fontSizeMax = 22f;
            powerText.raycastTarget = false;

            TMP_Text abilityText = CreateTmpText("PreviewAbilityText", previewRoot.transform, "Yetenek", 17f, FontStyles.Bold, new Color(0.55f, 0.86f, 0.98f, 1f), TextAlignmentOptions.Center);
            SetAnchors(abilityText.rectTransform, new Vector2(0.05f, 0.20f), new Vector2(0.95f, 0.27f));
            abilityText.enableAutoSizing = true;
            abilityText.fontSizeMin = 13f;
            abilityText.fontSizeMax = 17f;
            abilityText.raycastTarget = false;

            TMP_Text descText = CreateTmpText("PreviewDescriptionText", previewRoot.transform, "Açıklama", 19f, FontStyles.Normal, new Color(0.90f, 0.93f, 0.97f, 1f), TextAlignmentOptions.Top);
            SetAnchors(descText.rectTransform, new Vector2(0.07f, 0.03f), new Vector2(0.93f, 0.19f));
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.enableAutoSizing = true;
            descText.fontSizeMin = 14f;
            descText.fontSizeMax = 20f;
            descText.raycastTarget = false;

            CardPreviewPanelUI previewUI = canvasTransform.gameObject.AddComponent<CardPreviewPanelUI>();
            var so = new SerializedObject(previewUI);
            so.FindProperty("panelRoot").objectReferenceValue = previewRoot;
            so.FindProperty("artworkImage").objectReferenceValue = artImg;
            so.FindProperty("nameText").objectReferenceValue = nameText;
            so.FindProperty("powerText").objectReferenceValue = powerText;
            so.FindProperty("abilityText").objectReferenceValue = abilityText;
            so.FindProperty("descriptionText").objectReferenceValue = descText;
            so.ApplyModifiedPropertiesWithoutUndo();

            previewRoot.SetActive(false);
            return previewUI;
        }

        private static ResultPanelUI BuildResultPanel(Transform canvasTransform)
        {
            GameObject overlay = CreatePanel("ResultPanel", canvasTransform, Vector2.zero, Vector2.one, new Color(0.03f, 0.04f, 0.07f, 0.90f));
            GameObject modal = CreatePanel("Content", overlay.transform, new Vector2(0.26f, 0.25f), new Vector2(0.74f, 0.75f), new Color(0.10f, 0.13f, 0.20f, 0.98f));

            TMP_Text title = CreateTmpText("ResultTitleText", modal.transform, "MATCH OVER", 46f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.88f));

            TMP_Text score = CreateTmpText("ResultScoreText", modal.transform, "You 0  -  0 Enemy", 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchors(score.rectTransform, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.62f));

            TMP_Text detail = CreateTmpText("ResultDetailText", modal.transform, string.Empty, 20f, FontStyles.Normal, new Color(0.78f, 0.83f, 0.90f, 1f), TextAlignmentOptions.Center);
            SetAnchors(detail.rectTransform, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.42f));

            Button restartBtn = CreateButton("RestartButton", modal.transform, "Play Again", new Color(0.20f, 0.46f, 0.74f, 1f), Color.white, 22f, out _);
            SetAnchors(restartBtn.GetComponent<RectTransform>(), new Vector2(0.10f, 0.08f), new Vector2(0.47f, 0.24f));

            Button backToLobbyBtn = CreateButton("BackToLobbyButton", modal.transform, "Back to Lobby", new Color(0.32f, 0.36f, 0.46f, 1f), Color.white, 22f, out _);
            SetAnchors(backToLobbyBtn.GetComponent<RectTransform>(), new Vector2(0.53f, 0.08f), new Vector2(0.90f, 0.24f));

            ResultPanelUI resultUI = canvasTransform.gameObject.AddComponent<ResultPanelUI>();
            var so = new SerializedObject(resultUI);
            so.FindProperty("panelRoot").objectReferenceValue = overlay;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("scoreText").objectReferenceValue = score;
            so.FindProperty("detailText").objectReferenceValue = detail;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.FindProperty("backToLobbyButton").objectReferenceValue = backToLobbyBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            overlay.SetActive(false);
            return resultUI;
        }

        private static LobbyPanelUI BuildLobbyPanel(Transform canvasTransform)
        {
            GameObject overlay = CreatePanel("LobbyPanel", canvasTransform, Vector2.zero, Vector2.one, new Color(0.03f, 0.05f, 0.09f, 0.95f));
            GameObject modal = CreatePanel("Content", overlay.transform, new Vector2(0.24f, 0.10f), new Vector2(0.76f, 0.90f), new Color(0.10f, 0.13f, 0.20f, 0.98f));

            VerticalLayoutGroup vLayout = modal.AddComponent<VerticalLayoutGroup>();
            vLayout.padding = new RectOffset(56, 56, 36, 36);
            vLayout.spacing = 18f;
            vLayout.childAlignment = TextAnchor.MiddleCenter;
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = true;
            vLayout.childForceExpandWidth = true;
            vLayout.childForceExpandHeight = false;

            // 1. Title
            TMP_Text title = CreateTmpText("LobbyTitleText", modal.transform, "STRATEGIC CARD GAME", 42f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.Center);
            title.enableAutoSizing = true;
            title.fontSizeMin = 28f;
            title.fontSizeMax = 44f;
            AddLayoutElement(title.gameObject, preferredHeight: 64f);

            // 2. Offline Demo button
            Button offlineBtn = CreateButton("OfflineDemoButton", modal.transform, "Play Offline Demo (Mock AI)", new Color(0.18f, 0.56f, 0.34f, 1f), Color.white, 24f, out _);
            AddLayoutElement(offlineBtn.gameObject, preferredHeight: 68f);

            // 3. Divider
            GameObject divider = CreateUiObject("Divider", modal.transform);
            Image dividerImg = divider.AddComponent<Image>();
            dividerImg.color = new Color(0.32f, 0.38f, 0.50f, 0.65f);
            dividerImg.raycastTarget = false;
            AddLayoutElement(divider, preferredHeight: 2f);

            // 4. Online section header
            TMP_Text onlineHeader = CreateTmpText("OnlineSectionHeader", modal.transform, "ONLINE MULTIPLAYER", 20f, FontStyles.Bold, new Color(0.70f, 0.80f, 0.94f, 1f), TextAlignmentOptions.Center);
            AddLayoutElement(onlineHeader.gameObject, preferredHeight: 34f);

            // 5. Create Room button
            Button createRoomBtn = CreateButton("CreateRoomButton", modal.transform, "Create Online Room (Host)", new Color(0.22f, 0.44f, 0.72f, 1f), Color.white, 22f, out _);
            AddLayoutElement(createRoomBtn.gameObject, preferredHeight: 62f);

            // 6. RoomCodeText + CopyCodeButton row
            GameObject roomCodeRow = CreateHorizontalRow("RoomCodeRow", modal.transform, 12f, 56f);
            TMP_Text roomCodeText = CreateTmpText("RoomCodeText", roomCodeRow.transform, "Oda Kodu: -", 22f, FontStyles.Bold, GoldAccentColor, TextAlignmentOptions.MidlineLeft);
            roomCodeText.enableAutoSizing = true;
            roomCodeText.fontSizeMin = 15f;
            roomCodeText.fontSizeMax = 22f;
            AddLayoutElement(roomCodeText.gameObject, preferredHeight: 56f, flexibleWidth: 1f);

            Button copyCodeBtn = CreateButton("CopyCodeButton", roomCodeRow.transform, "Copy Code", new Color(0.45f, 0.36f, 0.16f, 1f), Color.white, 19f, out _);
            AddLayoutElement(copyCodeBtn.gameObject, preferredWidth: 180f, preferredHeight: 56f);
            copyCodeBtn.gameObject.SetActive(false);

            // 7. RoomCodeInput + JoinRoomButton row
            GameObject joinRow = CreateHorizontalRow("JoinRoomRow", modal.transform, 12f, 60f);
            TMP_InputField roomCodeInput = CreateTmpInputField("RoomCodeInput", joinRow.transform, "Oda kodunu girin...");
            AddLayoutElement(roomCodeInput.gameObject, preferredHeight: 60f, flexibleWidth: 1f);

            Button joinRoomBtn = CreateButton("JoinRoomButton", joinRow.transform, "Join Room (Client)", new Color(0.54f, 0.34f, 0.66f, 1f), Color.white, 20f, out _);
            AddLayoutElement(joinRoomBtn.gameObject, preferredWidth: 250f, preferredHeight: 60f);

            // 8. StatusText
            TMP_Text statusText = CreateTmpText("StatusText", modal.transform, "Hazır.", 18f, FontStyles.Normal, new Color(0.84f, 0.89f, 0.96f, 1f), TextAlignmentOptions.Center);
            statusText.textWrappingMode = TextWrappingModes.Normal;
            statusText.enableAutoSizing = true;
            statusText.fontSizeMin = 14f;
            statusText.fontSizeMax = 19f;
            AddLayoutElement(statusText.gameObject, preferredHeight: 88f, flexibleHeight: 1f);

            LobbyPanelUI lobbyUI = canvasTransform.gameObject.AddComponent<LobbyPanelUI>();
            var so = new SerializedObject(lobbyUI);
            so.FindProperty("panelRoot").objectReferenceValue = overlay;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.FindProperty("roomCodeText").objectReferenceValue = roomCodeText;
            so.FindProperty("roomCodeInput").objectReferenceValue = roomCodeInput;
            so.FindProperty("offlineDemoButton").objectReferenceValue = offlineBtn;
            so.FindProperty("createRoomButton").objectReferenceValue = createRoomBtn;
            so.FindProperty("copyCodeButton").objectReferenceValue = copyCodeBtn;
            so.FindProperty("joinRoomButton").objectReferenceValue = joinRoomBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            overlay.SetActive(true);
            return lobbyUI;
        }

        private static GameObject CreateHorizontalRow(string name, Transform parent, float spacing, float preferredHeight)
        {
            GameObject row = CreateUiObject(name, parent);
            HorizontalLayoutGroup hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = spacing;
            hLayout.childAlignment = TextAnchor.MiddleCenter;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = true;
            AddLayoutElement(row, preferredHeight: preferredHeight);
            return row;
        }

        private static LayoutElement AddLayoutElement(
            GameObject target,
            float preferredWidth = -1f,
            float preferredHeight = -1f,
            float flexibleWidth = -1f,
            float flexibleHeight = -1f)
        {
            LayoutElement le = target.AddComponent<LayoutElement>();
            le.preferredWidth = preferredWidth;
            le.preferredHeight = preferredHeight;
            le.flexibleWidth = flexibleWidth;
            le.flexibleHeight = flexibleHeight;
            return le;
        }

        private static TMP_InputField CreateTmpInputField(string name, Transform parent, string placeholderText)
        {
            GameObject root = CreateUiObject(name, parent);
            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.13f, 1f);

            GameObject textArea = CreateUiObject("Text Area", root.transform);
            RectTransform textAreaRect = textArea.GetComponent<RectTransform>();
            StretchFull(textAreaRect, 14f, 14f, 8f, 8f);
            textArea.AddComponent<RectMask2D>();

            TMP_Text placeholder = CreateTmpText("Placeholder", textArea.transform, placeholderText, 20f, FontStyles.Italic, new Color(0.55f, 0.60f, 0.70f, 0.85f), TextAlignmentOptions.MidlineLeft);
            StretchFull(placeholder.rectTransform);
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;

            TMP_Text textComp = CreateTmpText("Text", textArea.transform, string.Empty, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
            StretchFull(textComp.rectTransform);
            textComp.textWrappingMode = TextWrappingModes.NoWrap;

            if (TMP_Settings.defaultFontAsset != null)
            {
                placeholder.font = TMP_Settings.defaultFontAsset;
                textComp.font = TMP_Settings.defaultFontAsset;
            }

            // Assign viewport, textComponent and placeholder directly; never call inputField.fontAsset before wiring.
            TMP_InputField inputField = root.AddComponent<TMP_InputField>();
            inputField.targetGraphic = bg;
            inputField.textViewport = textAreaRect;
            inputField.textComponent = textComp;
            inputField.placeholder = placeholder;
            inputField.characterLimit = 16;

            return inputField;
        }

        private static bool VerifyObjectReference(Object target, string propertyName)
        {
            if (target == null)
            {
                Debug.LogError($"[UIPrototypeBuilder] Verification failed: target is null for property '{propertyName}'.");
                return false;
            }

            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
            {
                Debug.LogError($"[UIPrototypeBuilder] Verification failed: property '{propertyName}' not found on {target.GetType().Name}.");
                return false;
            }

            if (prop.objectReferenceValue == null)
            {
                Debug.LogError($"[UIPrototypeBuilder] Verification failed: {target.GetType().Name}.{propertyName} is null after assignment!");
                return false;
            }

            return true;
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject obj = CreateUiObject(name, parent);
            SetAnchors(obj.GetComponent<RectTransform>(), anchorMin, anchorMax);
            Image image = obj.AddComponent<Image>();
            image.color = color;
            return obj;
        }

        private static HorizontalLayoutGroup AddHorizontalCardLayout(GameObject target, float spacing)
        {
            HorizontalLayoutGroup layout = target.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(16, 16, 8, 8);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return layout;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color backgroundColor,
            Color textColor,
            float fontSize,
            out TMP_Text labelText)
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

            labelText = CreateTmpText("Label", obj.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
            StretchFull(labelText.rectTransform, 6f, 6f, 4f, 4f);
            labelText.raycastTarget = false;
            return button;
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
