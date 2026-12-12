#if UNITY_EDITOR
using System.IO;
using JellyMine.Cat;
using JellyMine.Core;
using JellyMine.Grid;
using JellyMine.Market;
using JellyMine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace JellyMine.Editor
{
    public static class PrototypeSceneBuilder
    {
        private const string SpriteFolder = "Assets/Sprites/Prototype";
        private const string TileSpritePath = SpriteFolder + "/ProtoTile.png";
        private const string OreSpritePath = SpriteFolder + "/ProtoJellyOre.png";
        private const string CatSpritePath = SpriteFolder + "/ProtoCat.png";
        private const string TruckSpritePath = SpriteFolder + "/ProtoTruck.png";
        private const string UiSquarePath = SpriteFolder + "/ProtoUISquare.png";

        private const string ManagersRootName = "--- 젤리광산 매니저 ---";
        private const string CatsRootName = "--- 젤리광산 고양이들 ---";
        private const string TruckRootName = "황금트럭";
        private const string HudCanvasName = "화면UI캔버스";
        private const string EventSystemName = "이벤트시스템";

        [MenuItem("Tools/JellyMine/Setup Prototype Scene")]
        public static void SetupPrototypeScene()
        {
            BuildSceneInternal();
        }

        [MenuItem("젤리광산/프로토타입 씬 자동 배치")]
        public static void SetupPrototypeSceneKoreanMenu()
        {
            BuildSceneInternal();
        }

        private static void BuildSceneInternal()
        {
            EnsurePrototypeSprites(
                out Sprite tileSprite,
                out Sprite oreSprite,
                out Sprite catSprite,
                out Sprite truckSprite,
                out Sprite uiSquareSprite);

            CleanupExistingPrototypeObjects();
            SetupCamera();
            SetupEventSystem();

            GameObject managersRoot = new GameObject(ManagersRootName);

            WindowController windowController = CreateManager<WindowController>("창제어매니저", managersRoot.transform);
            GameManager gameManager = CreateManager<GameManager>("게임매니저", managersRoot.transform);
            MarketManager marketManager = CreateManager<MarketManager>("시세매니저", managersRoot.transform);
            SaveSystem saveSystem = CreateManager<SaveSystem>("저장시스템", managersRoot.transform);
            GridManager gridManager = CreateManager<GridManager>("그리드매니저", managersRoot.transform);

            ConfigureSaveSystem(saveSystem, gameManager, marketManager);
            ConfigureGridManager(gridManager, tileSprite, oreSprite);
            CreateStarterCats(gridManager, gameManager, catSprite);

            MarketPopupUI marketPopupUI = CreateHudCanvas(
                gameManager,
                marketManager,
                windowController,
                uiSquareSprite);

            CreateGoldenTruck(marketManager, marketPopupUI, truckSprite, uiSquareSprite);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log(
                "[씬 자동 배치] 젤리 광산 고양이 v0.1 (Step 1~3) 프로토타입 씬 배치가 완료되었습니다! " +
                "재생(Play) 버튼을 눌러 테스트하세요. " +
                "단축키: F1(시세 갱신), F2(황금 트럭 출현/퇴장), F3(골드 +1000), F4(세이브 초기화).");
        }

        private static void CleanupExistingPrototypeObjects()
        {
            string[] targetNames =
            {
                ManagersRootName,
                CatsRootName,
                TruckRootName,
                HudCanvasName,
                EventSystemName,
                "--- JellyMine Managers ---",
                "--- JellyMine Cats ---",
                "GoldenTruck",
                "HUDCanvas",
                "EventSystem"
            };

            Scene activeScene = SceneManager.GetActiveScene();
            GameObject[] roots = activeScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                for (int j = 0; j < targetNames.Length; j++)
                {
                    if (roots[i].name == targetNames[j])
                    {
                        Object.DestroyImmediate(roots[i]);
                        break;
                    }
                }
            }
        }

        private static void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = Object.FindFirstObjectByType<Camera>();
            }

            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            // 480px 창 높이 / 48 PPU = 10 유니티 유닛 -> orthographicSize = 5.
            cam.orthographicSize = 5.0f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.14f, 0.13f, 0.19f, 1f);
        }

        private static void SetupEventSystem()
        {
            GameObject eventSystemObj = new GameObject(EventSystemName);
            eventSystemObj.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
            eventSystemObj.AddComponent<InputSystemUIInputModule>();
#else
            eventSystemObj.AddComponent<StandaloneInputModule>();
#endif
        }

        private static T CreateManager<T>(string objectName, Transform parent) where T : Component
        {
            GameObject obj = new GameObject(objectName);
            obj.transform.SetParent(parent, false);
            return obj.AddComponent<T>();
        }

        private static void ConfigureSaveSystem(SaveSystem saveSystem, GameManager gameManager, MarketManager marketManager)
        {
            SerializedObject so = new SerializedObject(saveSystem);
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
            so.FindProperty("marketManager").objectReferenceValue = marketManager;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureGridManager(GridManager gridManager, Sprite tileSprite, Sprite oreSprite)
        {
            SerializedObject so = new SerializedObject(gridManager);
            so.FindProperty("tileSprite").objectReferenceValue = tileSprite;
            so.FindProperty("oreSprite").objectReferenceValue = oreSprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateStarterCats(GridManager gridManager, GameManager gameManager, Sprite catSprite)
        {
            GameObject catsRoot = new GameObject(CatsRootName);

            CreateCat(
                "고양이_크림",
                catsRoot.transform,
                new Vector3(-1.2f, 0.1f, 0f),
                new Color(1.00f, 0.93f, 0.80f, 1f),
                catSprite,
                gridManager,
                gameManager);

            CreateCat(
                "고양이_치즈",
                catsRoot.transform,
                new Vector3(1.2f, 0.1f, 0f),
                new Color(0.98f, 0.72f, 0.42f, 1f),
                catSprite,
                gridManager,
                gameManager);
        }

        private static void CreateCat(
            string catName,
            Transform parent,
            Vector3 position,
            Color coatColor,
            Sprite catSprite,
            GridManager gridManager,
            GameManager gameManager)
        {
            GameObject catObj = new GameObject(catName);
            catObj.transform.SetParent(parent, false);
            catObj.transform.position = position;
            catObj.transform.localScale = new Vector3(0.88f, 0.88f, 1f);

            SpriteRenderer sr = catObj.AddComponent<SpriteRenderer>();
            sr.sprite = catSprite;
            sr.color = coatColor;
            sr.sortingOrder = 20;

            CatAgent agent = catObj.AddComponent<CatAgent>();
            SerializedObject so = new SerializedObject(agent);
            so.FindProperty("gridManager").objectReferenceValue = gridManager;
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateGoldenTruck(
            MarketManager marketManager,
            MarketPopupUI marketPopupUI,
            Sprite truckSprite,
            Sprite uiSquareSprite)
        {
            Font defaultFont = GetDefaultBuiltinFont();

            GameObject truckObj = new GameObject(TruckRootName);
            truckObj.transform.position = new Vector3(6.5f, -3.45f, 0f);
            truckObj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            SpriteRenderer sr = truckObj.AddComponent<SpriteRenderer>();
            sr.sprite = truckSprite;
            sr.color = Color.white;
            sr.sortingOrder = 30;

            BoxCollider2D col = truckObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.0f, 1.0f);

            // 트럭 위 '+20% 매입!' 월드 공간 말풍선 배너
            GameObject bannerObj = new GameObject("트럭보너스배너", typeof(RectTransform), typeof(Canvas));
            bannerObj.transform.SetParent(truckObj.transform, false);
            bannerObj.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            bannerObj.transform.localScale = new Vector3(0.015f, 0.015f, 1f);

            Canvas bannerCanvas = bannerObj.GetComponent<Canvas>();
            bannerCanvas.renderMode = RenderMode.WorldSpace;
            bannerCanvas.sortingOrder = 35;

            RectTransform bannerRect = bannerObj.GetComponent<RectTransform>();
            bannerRect.sizeDelta = new Vector2(124f, 32f);

            GameObject bannerBg = CreateUiPanel(
                "배너배경",
                bannerObj.transform,
                uiSquareSprite,
                new Color(0.14f, 0.11f, 0.05f, 0.92f));
            RectTransform bannerBgRect = bannerBg.GetComponent<RectTransform>();
            bannerBgRect.anchorMin = Vector2.zero;
            bannerBgRect.anchorMax = Vector2.one;
            bannerBgRect.offsetMin = Vector2.zero;
            bannerBgRect.offsetMax = Vector2.zero;

            Text bannerText = CreateUiText(
                "배너글자",
                bannerBg.transform,
                defaultFont,
                "+20% 매입!",
                16,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(1.00f, 0.86f, 0.25f, 1f));
            RectTransform bannerTextRect = bannerText.GetComponent<RectTransform>();
            bannerTextRect.anchorMin = Vector2.zero;
            bannerTextRect.anchorMax = Vector2.one;
            bannerTextRect.offsetMin = Vector2.zero;
            bannerTextRect.offsetMax = Vector2.zero;

            GoldenTruckController controller = truckObj.AddComponent<GoldenTruckController>();
            SerializedObject truckSo = new SerializedObject(controller);
            truckSo.FindProperty("marketManager").objectReferenceValue = marketManager;
            truckSo.FindProperty("marketPopupUI").objectReferenceValue = marketPopupUI;
            truckSo.FindProperty("bonusBannerRoot").objectReferenceValue = bannerObj;
            truckSo.FindProperty("bonusBannerText").objectReferenceValue = bannerText;
            truckSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MarketPopupUI CreateHudCanvas(
            GameManager gameManager,
            MarketManager marketManager,
            WindowController windowController,
            Sprite uiSquareSprite)
        {
            Font defaultFont = GetDefaultBuiltinFont();

            GameObject canvasObj = new GameObject(HudCanvasName);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(480f, 480f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            HUDController hudController = canvasObj.AddComponent<HUDController>();
            MarketPopupUI marketPopupUI = canvasObj.AddComponent<MarketPopupUI>();

            // 상단 바 (480x44)
            GameObject topBarObj = CreateUiPanel(
                "상단바",
                canvasObj.transform,
                uiSquareSprite,
                new Color(0.13f, 0.12f, 0.19f, 0.96f));
            RectTransform topBarRect = topBarObj.GetComponent<RectTransform>();
            topBarRect.anchorMin = new Vector2(0f, 1f);
            topBarRect.anchorMax = new Vector2(1f, 1f);
            topBarRect.pivot = new Vector2(0.5f, 1f);
            topBarRect.anchoredPosition = Vector2.zero;
            topBarRect.sizeDelta = new Vector2(0f, 44f);

            WindowDragBar dragBar = topBarObj.AddComponent<WindowDragBar>();
            SerializedObject dragSo = new SerializedObject(dragBar);
            dragSo.FindProperty("windowController").objectReferenceValue = windowController;
            dragSo.ApplyModifiedPropertiesWithoutUndo();

            Text goldText = CreateUiText(
                "골드표시",
                topBarObj.transform,
                defaultFont,
                "0 골드",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(1.00f, 0.85f, 0.38f, 1f));
            RectTransform goldRect = goldText.GetComponent<RectTransform>();
            goldRect.anchorMin = new Vector2(0f, 0f);
            goldRect.anchorMax = new Vector2(0f, 1f);
            goldRect.pivot = new Vector2(0f, 0.5f);
            goldRect.anchoredPosition = new Vector2(10f, 0f);
            goldRect.sizeDelta = new Vector2(130f, 0f);

            Text countdownText = CreateUiText(
                "시세카운트다운",
                topBarObj.transform,
                defaultFont,
                "다음 시세 00:00",
                12,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.85f, 0.94f, 1f));
            RectTransform countdownRect = countdownText.GetComponent<RectTransform>();
            countdownRect.anchorMin = new Vector2(0.5f, 0f);
            countdownRect.anchorMax = new Vector2(0.5f, 1f);
            countdownRect.pivot = new Vector2(0.5f, 0.5f);
            countdownRect.anchoredPosition = new Vector2(12f, 0f);
            countdownRect.sizeDelta = new Vector2(180f, 0f);

            Button pinButton = CreateUiButton(
                "항상위버튼",
                topBarObj.transform,
                uiSquareSprite,
                defaultFont,
                "항상 위 꺼짐",
                11,
                new Color(0.28f, 0.26f, 0.37f, 1f),
                out Text pinButtonText,
                out Image pinButtonImage);
            RectTransform pinRect = pinButton.GetComponent<RectTransform>();
            pinRect.anchorMin = new Vector2(1f, 0.5f);
            pinRect.anchorMax = new Vector2(1f, 0.5f);
            pinRect.pivot = new Vector2(1f, 0.5f);
            pinRect.anchoredPosition = new Vector2(-8f, 0f);
            pinRect.sizeDelta = new Vector2(92f, 28f);

            // 하단 독 (480x52)
            GameObject bottomDockObj = CreateUiPanel(
                "하단독",
                canvasObj.transform,
                uiSquareSprite,
                new Color(0.13f, 0.12f, 0.19f, 0.96f));
            RectTransform bottomRect = bottomDockObj.GetComponent<RectTransform>();
            bottomRect.anchorMin = new Vector2(0f, 0f);
            bottomRect.anchorMax = new Vector2(1f, 0f);
            bottomRect.pivot = new Vector2(0.5f, 0f);
            bottomRect.anchoredPosition = Vector2.zero;
            bottomRect.sizeDelta = new Vector2(0f, 52f);

            Text strawberryText = CreateMarketSlot(
                "딸기시세칸",
                bottomDockObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Strawberry),
                new Vector2(6f, 0f),
                114f,
                out Button strawberrySlotBtn);

            Text lemonText = CreateMarketSlot(
                "레몬시세칸",
                bottomDockObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Lemon),
                new Vector2(126f, 0f),
                114f,
                out Button lemonSlotBtn);

            Text grapeText = CreateMarketSlot(
                "포도시세칸",
                bottomDockObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Grape),
                new Vector2(246f, 0f),
                114f,
                out Button grapeSlotBtn);

            Button sellAllButton = CreateUiButton(
                "전량판매버튼",
                bottomDockObj.transform,
                uiSquareSprite,
                defaultFont,
                "전량 판매\n(0개)",
                11,
                new Color(0.24f, 0.62f, 0.46f, 1f),
                out Text sellAllButtonText,
                out _);
            RectTransform sellRect = sellAllButton.GetComponent<RectTransform>();
            sellRect.anchorMin = new Vector2(1f, 0.5f);
            sellRect.anchorMax = new Vector2(1f, 0.5f);
            sellRect.pivot = new Vector2(1f, 0.5f);
            sellRect.anchoredPosition = new Vector2(-6f, 0f);
            sellRect.sizeDelta = new Vector2(108f, 40f);

            // 젤리 판매소 팝업 (하단 독 바로 위, 높이 260px)
            BuildMarketPopupPanel(
                canvasObj.transform,
                marketPopupUI,
                gameManager,
                marketManager,
                uiSquareSprite,
                defaultFont);

            // HUDController 직렬화 필드 연결
            SerializedObject hudSo = new SerializedObject(hudController);
            hudSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            hudSo.FindProperty("marketManager").objectReferenceValue = marketManager;
            hudSo.FindProperty("windowController").objectReferenceValue = windowController;
            hudSo.FindProperty("marketPopupUI").objectReferenceValue = marketPopupUI;
            hudSo.FindProperty("goldText").objectReferenceValue = goldText;
            hudSo.FindProperty("countdownText").objectReferenceValue = countdownText;
            hudSo.FindProperty("alwaysOnTopButton").objectReferenceValue = pinButton;
            hudSo.FindProperty("alwaysOnTopButtonText").objectReferenceValue = pinButtonText;
            hudSo.FindProperty("alwaysOnTopButtonImage").objectReferenceValue = pinButtonImage;
            hudSo.FindProperty("strawberryPriceText").objectReferenceValue = strawberryText;
            hudSo.FindProperty("lemonPriceText").objectReferenceValue = lemonText;
            hudSo.FindProperty("grapePriceText").objectReferenceValue = grapeText;

            SerializedProperty openButtonsProp = hudSo.FindProperty("marketOpenButtons");
            openButtonsProp.arraySize = 3;
            openButtonsProp.GetArrayElementAtIndex(0).objectReferenceValue = strawberrySlotBtn;
            openButtonsProp.GetArrayElementAtIndex(1).objectReferenceValue = lemonSlotBtn;
            openButtonsProp.GetArrayElementAtIndex(2).objectReferenceValue = grapeSlotBtn;

            hudSo.FindProperty("sellAllButton").objectReferenceValue = sellAllButton;
            hudSo.FindProperty("sellAllButtonText").objectReferenceValue = sellAllButtonText;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            return marketPopupUI;
        }

        private static void BuildMarketPopupPanel(
            Transform canvasTransform,
            MarketPopupUI marketPopupUI,
            GameManager gameManager,
            MarketManager marketManager,
            Sprite uiSquareSprite,
            Font defaultFont)
        {
            GameObject popupPanel = CreateUiPanel(
                "젤리판매소팝업",
                canvasTransform,
                uiSquareSprite,
                new Color(0.11f, 0.10f, 0.17f, 0.97f));
            RectTransform popupRect = popupPanel.GetComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(0f, 0f);
            popupRect.anchorMax = new Vector2(1f, 0f);
            popupRect.pivot = new Vector2(0.5f, 0f);
            popupRect.anchoredPosition = new Vector2(0f, 54f);
            popupRect.sizeDelta = new Vector2(-12f, 260f);

            // 상단 헤더 (높이 34px)
            GameObject headerObj = CreateUiPanel(
                "팝업헤더",
                popupPanel.transform,
                uiSquareSprite,
                new Color(0.18f, 0.16f, 0.27f, 1f));
            RectTransform headerRect = headerObj.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.sizeDelta = new Vector2(0f, 34f);

            Text titleText = CreateUiText(
                "팝업제목",
                headerObj.transform,
                defaultFont,
                "젤리 판매소",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white);
            RectTransform titleRect = titleText.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 0.5f);
            titleRect.anchoredPosition = new Vector2(10f, 0f);
            titleRect.sizeDelta = new Vector2(96f, 0f);

            Text truckStatusText = CreateUiText(
                "트럭보너스상태",
                headerObj.transform,
                defaultFont,
                "현재 일반 시세 적용 중",
                11,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.72f, 0.71f, 0.82f, 1f));
            RectTransform statusRect = truckStatusText.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0f);
            statusRect.anchorMax = new Vector2(0.5f, 1f);
            statusRect.pivot = new Vector2(0.5f, 0.5f);
            statusRect.anchoredPosition = new Vector2(14f, 0f);
            statusRect.sizeDelta = new Vector2(230f, 0f);

            Button closeButton = CreateUiButton(
                "닫기버튼",
                headerObj.transform,
                uiSquareSprite,
                defaultFont,
                "닫기",
                11,
                new Color(0.45f, 0.24f, 0.30f, 1f),
                out _,
                out _);
            RectTransform closeRect = closeButton.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 0.5f);
            closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.pivot = new Vector2(1f, 0.5f);
            closeRect.anchoredPosition = new Vector2(-6f, 0f);
            closeRect.sizeDelta = new Vector2(52f, 24f);

            // 중앙 젤리 4종 행 배치
            JellyType[] popupTypes =
            {
                JellyType.Strawberry,
                JellyType.Lemon,
                JellyType.Grape,
                JellyType.Golden
            };

            SerializedObject popupSo = new SerializedObject(marketPopupUI);
            popupSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            popupSo.FindProperty("marketManager").objectReferenceValue = marketManager;
            popupSo.FindProperty("popupPanel").objectReferenceValue = popupPanel;
            popupSo.FindProperty("truckBonusStatusText").objectReferenceValue = truckStatusText;
            popupSo.FindProperty("closeButton").objectReferenceValue = closeButton;

            SerializedProperty rowsProp = popupSo.FindProperty("jellyRows");
            rowsProp.arraySize = popupTypes.Length;

            float topOffset = -39f;
            float rowHeight = 42f;
            float rowGap = 3f;

            for (int i = 0; i < popupTypes.Length; i++)
            {
                JellyType type = popupTypes[i];
                string displayName = JellyMetadata.GetDisplayName(type);

                GameObject rowObj = CreateUiPanel(
                    $"판매행_{displayName}",
                    popupPanel.transform,
                    uiSquareSprite,
                    new Color(0.18f, 0.17f, 0.25f, 1f));
                RectTransform rowRect = rowObj.GetComponent<RectTransform>();
                rowRect.anchorMin = new Vector2(0f, 1f);
                rowRect.anchorMax = new Vector2(1f, 1f);
                rowRect.pivot = new Vector2(0.5f, 1f);
                rowRect.anchoredPosition = new Vector2(0f, topOffset - i * (rowHeight + rowGap));
                rowRect.sizeDelta = new Vector2(-12f, rowHeight);

                GameObject accentBar = CreateUiPanel(
                    "색상띠",
                    rowObj.transform,
                    uiSquareSprite,
                    JellyMetadata.GetColor(type));
                RectTransform accentRect = accentBar.GetComponent<RectTransform>();
                accentRect.anchorMin = new Vector2(0f, 0f);
                accentRect.anchorMax = new Vector2(0f, 1f);
                accentRect.pivot = new Vector2(0f, 0.5f);
                accentRect.anchoredPosition = Vector2.zero;
                accentRect.sizeDelta = new Vector2(5f, 0f);

                Text nameCountText = CreateUiText(
                    "이름보유량",
                    rowObj.transform,
                    defaultFont,
                    $"{displayName}  보유 0개",
                    12,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    Color.white);
                RectTransform ncRect = nameCountText.GetComponent<RectTransform>();
                ncRect.anchorMin = new Vector2(0f, 1f);
                ncRect.anchorMax = new Vector2(0f, 1f);
                ncRect.pivot = new Vector2(0f, 1f);
                ncRect.anchoredPosition = new Vector2(12f, -3f);
                ncRect.sizeDelta = new Vector2(145f, 18f);

                Text priceText = CreateUiText(
                    "판매단가",
                    rowObj.transform,
                    defaultFont,
                    "단가 10골드",
                    11,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    new Color(0.92f, 0.93f, 0.98f, 1f));
                RectTransform priceRect = priceText.GetComponent<RectTransform>();
                priceRect.anchorMin = new Vector2(0f, 1f);
                priceRect.anchorMax = new Vector2(0f, 1f);
                priceRect.pivot = new Vector2(0f, 1f);
                priceRect.anchoredPosition = new Vector2(160f, -3f);
                priceRect.sizeDelta = new Vector2(210f, 18f);

                Text historyText = CreateUiText(
                    "시세기록",
                    rowObj.transform,
                    defaultFont,
                    "최근5시: 1.0x",
                    10,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    new Color(0.70f, 0.69f, 0.80f, 1f));
                RectTransform histRect = historyText.GetComponent<RectTransform>();
                histRect.anchorMin = new Vector2(0f, 0f);
                histRect.anchorMax = new Vector2(1f, 0f);
                histRect.pivot = new Vector2(0f, 0f);
                histRect.offsetMin = new Vector2(12f, 3f);
                histRect.offsetMax = new Vector2(-82f, 19f);

                Button rowSellBtn = CreateUiButton(
                    "개별판매버튼",
                    rowObj.transform,
                    uiSquareSprite,
                    defaultFont,
                    "판매",
                    11,
                    new Color(0.28f, 0.56f, 0.78f, 1f),
                    out Text rowSellBtnText,
                    out _);
                RectTransform rowBtnRect = rowSellBtn.GetComponent<RectTransform>();
                rowBtnRect.anchorMin = new Vector2(1f, 0.5f);
                rowBtnRect.anchorMax = new Vector2(1f, 0.5f);
                rowBtnRect.pivot = new Vector2(1f, 0.5f);
                rowBtnRect.anchoredPosition = new Vector2(-6f, 0f);
                rowBtnRect.sizeDelta = new Vector2(70f, 32f);

                SerializedProperty rowProp = rowsProp.GetArrayElementAtIndex(i);
                rowProp.FindPropertyRelative("jellyType").enumValueIndex = (int)type;
                rowProp.FindPropertyRelative("nameAndCountText").objectReferenceValue = nameCountText;
                rowProp.FindPropertyRelative("priceText").objectReferenceValue = priceText;
                rowProp.FindPropertyRelative("historyText").objectReferenceValue = historyText;
                rowProp.FindPropertyRelative("sellButton").objectReferenceValue = rowSellBtn;
                rowProp.FindPropertyRelative("sellButtonText").objectReferenceValue = rowSellBtnText;
            }

            // 하단 [전체 판매] 버튼
            Button popupSellAllBtn = CreateUiButton(
                "팝업전체판매버튼",
                popupPanel.transform,
                uiSquareSprite,
                defaultFont,
                "전체 판매 (보유 젤리 없음)",
                12,
                new Color(0.24f, 0.62f, 0.46f, 1f),
                out Text popupSellAllBtnText,
                out _);
            RectTransform sellAllRect = popupSellAllBtn.GetComponent<RectTransform>();
            sellAllRect.anchorMin = new Vector2(0f, 0f);
            sellAllRect.anchorMax = new Vector2(1f, 0f);
            sellAllRect.pivot = new Vector2(0.5f, 0f);
            sellAllRect.anchoredPosition = new Vector2(0f, 6f);
            sellAllRect.sizeDelta = new Vector2(-12f, 32f);

            popupSo.FindProperty("sellAllButton").objectReferenceValue = popupSellAllBtn;
            popupSo.FindProperty("sellAllButtonText").objectReferenceValue = popupSellAllBtnText;
            popupSo.ApplyModifiedPropertiesWithoutUndo();

            popupPanel.SetActive(false);
        }

        private static Text CreateMarketSlot(
            string slotName,
            Transform parent,
            Sprite uiSquareSprite,
            Font font,
            Color accentColor,
            Vector2 anchoredPos,
            float width,
            out Button slotButton)
        {
            GameObject slotObj = CreateUiPanel(slotName, parent, uiSquareSprite, new Color(0.20f, 0.18f, 0.27f, 1f));
            RectTransform slotRect = slotObj.GetComponent<RectTransform>();
            slotRect.anchorMin = new Vector2(0f, 0.5f);
            slotRect.anchorMax = new Vector2(0f, 0.5f);
            slotRect.pivot = new Vector2(0f, 0.5f);
            slotRect.anchoredPosition = anchoredPos;
            slotRect.sizeDelta = new Vector2(width, 40f);

            slotButton = slotObj.AddComponent<Button>();
            slotButton.targetGraphic = slotObj.GetComponent<Image>();

            GameObject barObj = CreateUiPanel("색상띠", slotObj.transform, uiSquareSprite, accentColor);
            RectTransform barRect = barObj.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 0.5f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(5f, 0f);
            barObj.GetComponent<Image>().raycastTarget = false;

            Text label = CreateUiText(
                "시세글자",
                slotObj.transform,
                font,
                "딸기 0개\n10골드 -",
                11,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white);
            RectTransform textRect = label.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(10f, 2f);
            textRect.offsetMax = new Vector2(-4f, -2f);

            return label;
        }

        private static GameObject CreateUiPanel(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image image = obj.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return obj;
        }

        private static Text CreateUiText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle fontStyle,
            TextAnchor alignment,
            Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            obj.transform.SetParent(parent, false);

            Text text = obj.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.alignment = alignment;
            text.color = color;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateUiButton(
            string name,
            Transform parent,
            Sprite sprite,
            Font font,
            string label,
            int fontSize,
            Color backgroundColor,
            out Text labelText,
            out Image buttonImage)
        {
            GameObject obj = CreateUiPanel(name, parent, sprite, backgroundColor);
            buttonImage = obj.GetComponent<Image>();
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = buttonImage;

            labelText = CreateUiText(
                "버튼글자",
                obj.transform,
                font,
                label,
                fontSize,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white);
            RectTransform labelRect = labelText.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            return button;
        }

        private static Font GetDefaultBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            return font;
        }

        private static void EnsurePrototypeSprites(
            out Sprite tileSprite,
            out Sprite oreSprite,
            out Sprite catSprite,
            out Sprite truckSprite,
            out Sprite uiSquareSprite)
        {
            if (!Directory.Exists(SpriteFolder))
            {
                Directory.CreateDirectory(SpriteFolder);
            }

            tileSprite = CreateOrLoadSprite(TileSpritePath, 48, 48, 48f, (w, _) => GenerateTileTexture(w));
            oreSprite = CreateOrLoadSprite(OreSpritePath, 48, 48, 48f, (w, _) => GenerateJellyOreTexture(w));
            catSprite = CreateOrLoadSprite(CatSpritePath, 48, 48, 48f, (w, _) => GenerateCatTexture(w));
            truckSprite = CreateOrLoadSprite(TruckSpritePath, 96, 48, 48f, GenerateGoldenTruckTexture);
            uiSquareSprite = CreateOrLoadSprite(UiSquarePath, 16, 16, 100f, (w, _) => GenerateSolidSquareTexture(w));
        }

        private static Sprite CreateOrLoadSprite(
            string assetPath,
            int width,
            int height,
            float pixelsPerUnit,
            System.Func<int, int, Texture2D> generator)
        {
            if (!File.Exists(assetPath))
            {
                Texture2D texture = generator(width, height);
                byte[] pngBytes = texture.EncodeToPNG();
                Object.DestroyImmediate(texture);
                File.WriteAllBytes(assetPath, pngBytes);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.Refresh();
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }

            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }

                if (!Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit))
                {
                    importer.spritePixelsPerUnit = pixelsPerUnit;
                    dirty = true;
                }

                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Texture2D GenerateSolidSquareTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateTileTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isCornerCut =
                        (x < 3 && y < 3) ||
                        (x >= size - 3 && y < 3) ||
                        (x < 3 && y >= size - 3) ||
                        (x >= size - 3 && y >= size - 3);

                    if (isCornerCut)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool isBorder = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    tex.SetPixel(x, y, isBorder ? new Color(0.82f, 0.82f, 0.88f, 1f) : Color.white);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateJellyOreTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float radiusX = size * 0.40f;
            float radiusY = size * 0.36f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / radiusX;
                    float dy = (y - (center - 2f)) / radiusY;
                    float dist = dx * dx + dy * dy;

                    if (dist <= 1.0f)
                    {
                        float hlDx = (x - (center - size * 0.13f)) / (size * 0.11f);
                        float hlDy = (y - (center + size * 0.10f)) / (size * 0.08f);
                        bool isHighlight = (hlDx * hlDx + hlDy * hlDy) <= 1.0f;

                        Color pixel = isHighlight
                            ? new Color(1f, 1f, 1f, 1f)
                            : dist > 0.80f
                                ? new Color(0.80f, 0.80f, 0.85f, 1f)
                                : new Color(0.95f, 0.95f, 0.95f, 1f);

                        tex.SetPixel(x, y, pixel);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCatTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            Color eyeColor = new Color(0.16f, 0.14f, 0.20f, 1f);
            Color blushColor = new Color(1.00f, 0.72f, 0.76f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / (size * 0.36f);
                    float dy = (y - (center - 3f)) / (size * 0.32f);
                    bool inHead = (dx * dx + dy * dy) <= 1.0f;

                    bool inLeftEar = y >= size * 0.58f && y <= size * 0.88f &&
                                     x >= size * 0.18f && x <= size * 0.42f &&
                                     (y - size * 0.58f) <= (x - size * 0.18f) * 1.6f &&
                                     (y - size * 0.58f) <= (size * 0.42f - x) * 1.6f;

                    bool inRightEar = y >= size * 0.58f && y <= size * 0.88f &&
                                      x >= size * 0.58f && x <= size * 0.82f &&
                                      (y - size * 0.58f) <= (x - size * 0.58f) * 1.6f &&
                                      (y - size * 0.58f) <= (size * 0.82f - x) * 1.6f;

                    if (!inHead && !inLeftEar && !inRightEar)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool leftEye = Mathf.Abs(x - size * 0.38f) <= 2.1f && Mathf.Abs(y - size * 0.46f) <= 2.6f;
                    bool rightEye = Mathf.Abs(x - size * 0.62f) <= 2.1f && Mathf.Abs(y - size * 0.46f) <= 2.6f;
                    bool nose = Mathf.Abs(x - center) <= 1.5f && Mathf.Abs(y - size * 0.37f) <= 1.2f;

                    if (leftEye || rightEye)
                    {
                        tex.SetPixel(x, y, eyeColor);
                    }
                    else if (nose)
                    {
                        tex.SetPixel(x, y, blushColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateGoldenTruckTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color goldBody = new Color(1.00f, 0.78f, 0.18f, 1f);
            Color goldLight = new Color(1.00f, 0.90f, 0.46f, 1f);
            Color goldBorder = new Color(0.76f, 0.52f, 0.08f, 1f);
            Color cabColor = new Color(0.98f, 0.66f, 0.14f, 1f);
            Color glassColor = new Color(0.72f, 0.92f, 1.00f, 1f);
            Color wheelOuter = new Color(0.18f, 0.18f, 0.22f, 1f);
            Color wheelInner = new Color(0.78f, 0.80f, 0.86f, 1f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // 앞바퀴 / 뒷바퀴 (원형)
                    float wlDx = x - 26f;
                    float wlDy = y - 10f;
                    float wrDx = x - 70f;
                    float wrDy = y - 10f;
                    float wlDist = wlDx * wlDx + wlDy * wlDy;
                    float wrDist = wrDx * wrDx + wrDy * wrDy;

                    if (wlDist <= 64f || wrDist <= 64f)
                    {
                        bool hub = wlDist <= 16f || wrDist <= 16f;
                        tex.SetPixel(x, y, hub ? wheelInner : wheelOuter);
                        continue;
                    }

                    // 운전석 (좌측, 트럭이 오른쪽에서 왼쪽으로 들어오는 방향)
                    bool inCab = x >= 6 && x <= 32 && y >= 11 && y <= 34;
                    bool inWindow = x >= 10 && x <= 26 && y >= 21 && y <= 31;

                    // 화물칸 (우측)
                    bool inCargo = x >= 33 && x <= 90 && y >= 11 && y <= 42;

                    if (inWindow)
                    {
                        tex.SetPixel(x, y, glassColor);
                    }
                    else if (inCab)
                    {
                        bool border = x <= 8 || x >= 31 || y <= 12 || y >= 33;
                        tex.SetPixel(x, y, border ? goldBorder : cabColor);
                    }
                    else if (inCargo)
                    {
                        bool border = x <= 34 || x >= 89 || y <= 12 || y >= 41;
                        bool stripe = y >= 26 && y <= 30 && x >= 38 && x <= 85;
                        tex.SetPixel(x, y, border ? goldBorder : (stripe ? goldLight : goldBody));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return tex;
        }
    }
}
#endif
