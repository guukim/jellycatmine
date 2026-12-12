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
        private const string IsoTileSpritePath = SpriteFolder + "/ProtoIsoTile.png";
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
                out Sprite isoTileSprite,
                out Sprite oreSprite,
                out Sprite catSprite,
                out Sprite truckSprite,
                out Sprite uiSquareSprite);

            CleanupExistingPrototypeObjects();
            SetupTransparentCamera();
            SetupEventSystem();

            GameObject managersRoot = new GameObject(ManagersRootName);

            WindowController windowController = CreateManager<WindowController>("창제어매니저", managersRoot.transform);
            GameManager gameManager = CreateManager<GameManager>("게임매니저", managersRoot.transform);
            MarketManager marketManager = CreateManager<MarketManager>("시세매니저", managersRoot.transform);
            SaveSystem saveSystem = CreateManager<SaveSystem>("저장시스템", managersRoot.transform);
            GridManager gridManager = CreateManager<GridManager>("그리드매니저", managersRoot.transform);
            DesktopInputWatcher inputWatcher = CreateManager<DesktopInputWatcher>("입력감지매니저", managersRoot.transform);
            ProductivityManager productivityManager = CreateProductivityManager(managersRoot.transform);

            ConfigureSaveSystem(saveSystem, gameManager, marketManager);
            ConfigureGridManager(gridManager, isoTileSprite, oreSprite);
            ConfigureInputWatcher(inputWatcher, gridManager, gameManager);

            CreateStarterCats(gridManager, gameManager, catSprite, uiSquareSprite);

            MarketPopupUI marketPopupUI = CreateMinimalHudCanvas(
                gameManager,
                marketManager,
                windowController,
                productivityManager,
                inputWatcher,
                uiSquareSprite);

            CreateGoldenTruck(marketManager, marketPopupUI, truckSprite, uiSquareSprite);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log(
                "[씬 자동 배치] 젤리 광산 고양이 — 투명 배경 5x5 아이소메트릭 디오라마 씬 배치가 완료되었습니다! " +
                "단축키: F1(시세 갱신), F2(황금 트럭), F3(골드 +1000), F4(세이브 초기화), F5(자리비움 테스트), F6(집중 완료 피버 테스트).");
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

        private static void SetupTransparentCamera()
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
            cam.orthographicSize = 5.0f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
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

        private static ProductivityManager CreateProductivityManager(Transform parent)
        {
            GameObject obj = new GameObject("집중오디오매니저");
            obj.transform.SetParent(parent, false);
            ProductivityManager manager = obj.AddComponent<ProductivityManager>();

            GameObject bgmObj = new GameObject("LoFi_BGM_오디오");
            bgmObj.transform.SetParent(obj.transform, false);
            AudioSource bgmSource = bgmObj.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            bgmSource.volume = 0.45f;

            GameObject rainObj = new GameObject("빗소리_환경음_오디오");
            rainObj.transform.SetParent(obj.transform, false);
            AudioSource rainSource = rainObj.AddComponent<AudioSource>();
            rainSource.loop = true;
            rainSource.playOnAwake = false;
            rainSource.volume = 0.35f;

            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("bgmAudioSource").objectReferenceValue = bgmSource;
            so.FindProperty("rainAudioSource").objectReferenceValue = rainSource;
            so.ApplyModifiedPropertiesWithoutUndo();

            return manager;
        }

        private static void ConfigureSaveSystem(SaveSystem saveSystem, GameManager gameManager, MarketManager marketManager)
        {
            SerializedObject so = new SerializedObject(saveSystem);
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
            so.FindProperty("marketManager").objectReferenceValue = marketManager;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureGridManager(GridManager gridManager, Sprite isoTileSprite, Sprite oreSprite)
        {
            SerializedObject so = new SerializedObject(gridManager);
            so.FindProperty("tileSprite").objectReferenceValue = isoTileSprite;
            so.FindProperty("oreSprite").objectReferenceValue = oreSprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureInputWatcher(
            DesktopInputWatcher inputWatcher,
            GridManager gridManager,
            GameManager gameManager)
        {
            SerializedObject so = new SerializedObject(inputWatcher);
            so.FindProperty("gridManager").objectReferenceValue = gridManager;
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateStarterCats(
            GridManager gridManager,
            GameManager gameManager,
            Sprite catSprite,
            Sprite uiSquareSprite)
        {
            GameObject catsRoot = new GameObject(CatsRootName);
            Font defaultFont = GetDefaultBuiltinFont();

            CreateCat(
                "고양이_크림",
                catsRoot.transform,
                gridManager.GridToIsoWorld(1, 2) + new Vector3(0f, 0.16f, 0f),
                new Color(1.00f, 0.94f, 0.82f, 1f),
                catSprite,
                uiSquareSprite,
                defaultFont,
                gridManager,
                gameManager);

            CreateCat(
                "고양이_치즈",
                catsRoot.transform,
                gridManager.GridToIsoWorld(3, 2) + new Vector3(0f, 0.16f, 0f),
                new Color(0.98f, 0.72f, 0.42f, 1f),
                catSprite,
                uiSquareSprite,
                defaultFont,
                gridManager,
                gameManager);
        }

        private static void CreateCat(
            string catName,
            Transform parent,
            Vector3 position,
            Color coatColor,
            Sprite catSprite,
            Sprite uiSquareSprite,
            Font defaultFont,
            GridManager gridManager,
            GameManager gameManager)
        {
            GameObject catObj = new GameObject(catName);
            catObj.transform.SetParent(parent, false);
            catObj.transform.position = position;
            catObj.transform.localScale = new Vector3(0.82f, 0.82f, 1f);

            SpriteRenderer sr = catObj.AddComponent<SpriteRenderer>();
            sr.sprite = catSprite;
            sr.color = coatColor;
            sr.sortingOrder = gridManager.GetIsoSortingOrderForWorld(position, 4);

            // 고양이 머리 위 상태 말풍선 (zzZ / ! / 보너스 젤리)
            GameObject bubbleObj = new GameObject("상태말풍선", typeof(RectTransform), typeof(Canvas));
            bubbleObj.transform.SetParent(catObj.transform, false);
            bubbleObj.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            bubbleObj.transform.localScale = new Vector3(0.015f, 0.015f, 1f);

            Canvas bubbleCanvas = bubbleObj.GetComponent<Canvas>();
            bubbleCanvas.renderMode = RenderMode.WorldSpace;
            bubbleCanvas.sortingOrder = sr.sortingOrder + 6;

            RectTransform bubbleRect = bubbleObj.GetComponent<RectTransform>();
            bubbleRect.sizeDelta = new Vector2(88f, 28f);

            GameObject bubbleBg = CreateUiPanel(
                "말풍선배경",
                bubbleObj.transform,
                uiSquareSprite,
                new Color(0.11f, 0.10f, 0.17f, 0.88f));
            RectTransform bgRect = bubbleBg.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            Text bubbleText = CreateUiText(
                "말풍선글자",
                bubbleBg.transform,
                defaultFont,
                "!",
                15,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white);
            RectTransform textRect = bubbleText.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            bubbleObj.SetActive(false);

            CatAgent agent = catObj.AddComponent<CatAgent>();
            SerializedObject so = new SerializedObject(agent);
            so.FindProperty("gridManager").objectReferenceValue = gridManager;
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
            so.FindProperty("statusBubbleRoot").objectReferenceValue = bubbleObj;
            so.FindProperty("statusBubbleText").objectReferenceValue = bubbleText;
            so.FindProperty("statusBubbleCanvas").objectReferenceValue = bubbleCanvas;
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
            truckObj.transform.position = new Vector3(6.5f, -2.25f, 0f);
            truckObj.transform.localScale = new Vector3(0.88f, 0.88f, 1f);

            SpriteRenderer sr = truckObj.AddComponent<SpriteRenderer>();
            sr.sprite = truckSprite;
            sr.color = Color.white;
            sr.sortingOrder = 50;

            BoxCollider2D col = truckObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.0f, 1.0f);

            GameObject bannerObj = new GameObject("트럭보너스배너", typeof(RectTransform), typeof(Canvas));
            bannerObj.transform.SetParent(truckObj.transform, false);
            bannerObj.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            bannerObj.transform.localScale = new Vector3(0.015f, 0.015f, 1f);

            Canvas bannerCanvas = bannerObj.GetComponent<Canvas>();
            bannerCanvas.renderMode = RenderMode.WorldSpace;
            bannerCanvas.sortingOrder = 55;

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
            truckSo.FindProperty("laneY").floatValue = -2.25f;
            truckSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MarketPopupUI CreateMinimalHudCanvas(
            GameManager gameManager,
            MarketManager marketManager,
            WindowController windowController,
            ProductivityManager productivityManager,
            DesktopInputWatcher inputWatcher,
            Sprite uiSquareSprite)
        {
            Font defaultFont = GetDefaultBuiltinFont();

            GameObject canvasObj = new GameObject(HudCanvasName);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(420f, 420f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            HUDController hudController = canvasObj.AddComponent<HUDController>();
            MarketPopupUI marketPopupUI = canvasObj.AddComponent<MarketPopupUI>();

            // 디오라마 하단 미니멀 플로팅 바 (404x84)
            GameObject floatingBarObj = CreateUiPanel(
                "미니멀플로팅바",
                canvasObj.transform,
                uiSquareSprite,
                new Color(0.11f, 0.10f, 0.17f, 0.90f));
            RectTransform barRect = floatingBarObj.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, 8f);
            barRect.sizeDelta = new Vector2(404f, 84f);

            // 1행: 드래그 이동 겸용 정보/오디오/고정 줄 (높이 32px)
            GameObject infoRowObj = CreateUiPanel(
                "상단정보줄_드래그가능",
                floatingBarObj.transform,
                uiSquareSprite,
                new Color(0.16f, 0.15f, 0.24f, 0.95f));
            RectTransform infoRowRect = infoRowObj.GetComponent<RectTransform>();
            infoRowRect.anchorMin = new Vector2(0f, 1f);
            infoRowRect.anchorMax = new Vector2(1f, 1f);
            infoRowRect.pivot = new Vector2(0.5f, 1f);
            infoRowRect.anchoredPosition = Vector2.zero;
            infoRowRect.sizeDelta = new Vector2(0f, 32f);

            WindowDragBar dragBar = infoRowObj.AddComponent<WindowDragBar>();
            SerializedObject dragSo = new SerializedObject(dragBar);
            dragSo.FindProperty("windowController").objectReferenceValue = windowController;
            dragSo.ApplyModifiedPropertiesWithoutUndo();

            Text goldText = CreateUiText(
                "골드표시",
                infoRowObj.transform,
                defaultFont,
                "0G",
                12,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(1.00f, 0.85f, 0.38f, 1f));
            RectTransform goldRect = goldText.GetComponent<RectTransform>();
            goldRect.anchorMin = new Vector2(0f, 0f);
            goldRect.anchorMax = new Vector2(0f, 1f);
            goldRect.pivot = new Vector2(0f, 0.5f);
            goldRect.anchoredPosition = new Vector2(8f, 0f);
            goldRect.sizeDelta = new Vector2(86f, 0f);

            Text countdownText = CreateUiText(
                "상태및시세표시",
                infoRowObj.transform,
                defaultFont,
                "시세 00:00 · 입력 0/100",
                10,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.85f, 0.94f, 1f));
            RectTransform statusRect = countdownText.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0f, 0f);
            statusRect.anchorMax = new Vector2(0f, 1f);
            statusRect.pivot = new Vector2(0f, 0.5f);
            statusRect.anchoredPosition = new Vector2(96f, 0f);
            statusRect.sizeDelta = new Vector2(176f, 0f);

            Button pinButton = CreateUiButton(
                "항상위버튼",
                infoRowObj.transform,
                uiSquareSprite,
                defaultFont,
                "고정",
                10,
                new Color(0.90f, 0.62f, 0.22f, 1f),
                out Text pinButtonText,
                out Image pinButtonImage);
            RectTransform pinRect = pinButton.GetComponent<RectTransform>();
            pinRect.anchorMin = new Vector2(1f, 0.5f);
            pinRect.anchorMax = new Vector2(1f, 0.5f);
            pinRect.pivot = new Vector2(1f, 0.5f);
            pinRect.anchoredPosition = new Vector2(-94f, 0f);
            pinRect.sizeDelta = new Vector2(36f, 22f);

            Button bgmButton = CreateUiButton(
                "BGM버튼",
                infoRowObj.transform,
                uiSquareSprite,
                defaultFont,
                "BGM",
                10,
                new Color(0.26f, 0.25f, 0.36f, 1f),
                out Text bgmButtonText,
                out Image bgmButtonImage);
            RectTransform bgmRect = bgmButton.GetComponent<RectTransform>();
            bgmRect.anchorMin = new Vector2(1f, 0.5f);
            bgmRect.anchorMax = new Vector2(1f, 0.5f);
            bgmRect.pivot = new Vector2(1f, 0.5f);
            bgmRect.anchoredPosition = new Vector2(-52f, 0f);
            bgmRect.sizeDelta = new Vector2(38f, 22f);

            Button rainButton = CreateUiButton(
                "빗소리버튼",
                infoRowObj.transform,
                uiSquareSprite,
                defaultFont,
                "빗소리",
                10,
                new Color(0.26f, 0.25f, 0.36f, 1f),
                out Text rainButtonText,
                out Image rainButtonImage);
            RectTransform rainRect = rainButton.GetComponent<RectTransform>();
            rainRect.anchorMin = new Vector2(1f, 0.5f);
            rainRect.anchorMax = new Vector2(1f, 0.5f);
            rainRect.pivot = new Vector2(1f, 0.5f);
            rainRect.anchoredPosition = new Vector2(-6f, 0f);
            rainRect.sizeDelta = new Vector2(42f, 22f);

            // 2행: 미니 시세표 3종(클릭 시 판매소 팝업) + 뽀모도로 25분 집중 버튼
            Text strawberryText = CreateMarketSlot(
                "딸기시세칸",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Strawberry),
                new Vector2(6f, 6f),
                86f,
                out Button strawberrySlotBtn);

            Text lemonText = CreateMarketSlot(
                "레몬시세칸",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Lemon),
                new Vector2(96f, 6f),
                86f,
                out Button lemonSlotBtn);

            Text grapeText = CreateMarketSlot(
                "포도시세칸",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Grape),
                new Vector2(186f, 6f),
                86f,
                out Button grapeSlotBtn);

            Button focusTimerButton = CreateUiButton(
                "뽀모도로집중버튼",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                "25분 집중\n25:00",
                11,
                new Color(0.24f, 0.56f, 0.45f, 1f),
                out Text focusTimerButtonText,
                out Image focusTimerButtonImage);
            RectTransform focusRect = focusTimerButton.GetComponent<RectTransform>();
            focusRect.anchorMin = new Vector2(1f, 0f);
            focusRect.anchorMax = new Vector2(1f, 0f);
            focusRect.pivot = new Vector2(1f, 0f);
            focusRect.anchoredPosition = new Vector2(-6f, 6f);
            focusRect.sizeDelta = new Vector2(120f, 38f);

            // 젤리 판매소 팝업 (미니멀 플로팅 바 바로 위)
            BuildMarketPopupPanel(
                canvasObj.transform,
                marketPopupUI,
                gameManager,
                marketManager,
                uiSquareSprite,
                defaultFont);

            // HUDController 참조 연결
            SerializedObject hudSo = new SerializedObject(hudController);
            hudSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            hudSo.FindProperty("marketManager").objectReferenceValue = marketManager;
            hudSo.FindProperty("windowController").objectReferenceValue = windowController;
            hudSo.FindProperty("productivityManager").objectReferenceValue = productivityManager;
            hudSo.FindProperty("inputWatcher").objectReferenceValue = inputWatcher;
            hudSo.FindProperty("marketPopupUI").objectReferenceValue = marketPopupUI;
            hudSo.FindProperty("goldText").objectReferenceValue = goldText;
            hudSo.FindProperty("countdownText").objectReferenceValue = countdownText;
            hudSo.FindProperty("alwaysOnTopButton").objectReferenceValue = pinButton;
            hudSo.FindProperty("alwaysOnTopButtonText").objectReferenceValue = pinButtonText;
            hudSo.FindProperty("alwaysOnTopButtonImage").objectReferenceValue = pinButtonImage;
            hudSo.FindProperty("bgmButton").objectReferenceValue = bgmButton;
            hudSo.FindProperty("bgmButtonText").objectReferenceValue = bgmButtonText;
            hudSo.FindProperty("bgmButtonImage").objectReferenceValue = bgmButtonImage;
            hudSo.FindProperty("rainButton").objectReferenceValue = rainButton;
            hudSo.FindProperty("rainButtonText").objectReferenceValue = rainButtonText;
            hudSo.FindProperty("rainButtonImage").objectReferenceValue = rainButtonImage;
            hudSo.FindProperty("strawberryPriceText").objectReferenceValue = strawberryText;
            hudSo.FindProperty("lemonPriceText").objectReferenceValue = lemonText;
            hudSo.FindProperty("grapePriceText").objectReferenceValue = grapeText;

            SerializedProperty openButtonsProp = hudSo.FindProperty("marketOpenButtons");
            openButtonsProp.arraySize = 3;
            openButtonsProp.GetArrayElementAtIndex(0).objectReferenceValue = strawberrySlotBtn;
            openButtonsProp.GetArrayElementAtIndex(1).objectReferenceValue = lemonSlotBtn;
            openButtonsProp.GetArrayElementAtIndex(2).objectReferenceValue = grapeSlotBtn;

            hudSo.FindProperty("focusTimerButton").objectReferenceValue = focusTimerButton;
            hudSo.FindProperty("focusTimerButtonText").objectReferenceValue = focusTimerButtonText;
            hudSo.FindProperty("focusTimerButtonImage").objectReferenceValue = focusTimerButtonImage;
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
                new Color(0.11f, 0.10f, 0.17f, 0.96f));
            RectTransform popupRect = popupPanel.GetComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(0.5f, 0f);
            popupRect.anchorMax = new Vector2(0.5f, 0f);
            popupRect.pivot = new Vector2(0.5f, 0f);
            popupRect.anchoredPosition = new Vector2(0f, 96f);
            popupRect.sizeDelta = new Vector2(404f, 256f);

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
                12,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white);
            RectTransform titleRect = titleText.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 0.5f);
            titleRect.anchoredPosition = new Vector2(10f, 0f);
            titleRect.sizeDelta = new Vector2(88f, 0f);

            Text truckStatusText = CreateUiText(
                "트럭보너스상태",
                headerObj.transform,
                defaultFont,
                "현재 일반 시세 적용 중",
                10,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.72f, 0.71f, 0.82f, 1f));
            RectTransform statusRect = truckStatusText.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0f);
            statusRect.anchorMax = new Vector2(0.5f, 1f);
            statusRect.pivot = new Vector2(0.5f, 0.5f);
            statusRect.anchoredPosition = new Vector2(10f, 0f);
            statusRect.sizeDelta = new Vector2(210f, 0f);

            Button closeButton = CreateUiButton(
                "닫기버튼",
                headerObj.transform,
                uiSquareSprite,
                defaultFont,
                "닫기",
                10,
                new Color(0.45f, 0.24f, 0.30f, 1f),
                out _,
                out _);
            RectTransform closeRect = closeButton.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 0.5f);
            closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.pivot = new Vector2(1f, 0.5f);
            closeRect.anchoredPosition = new Vector2(-6f, 0f);
            closeRect.sizeDelta = new Vector2(46f, 22f);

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

            float topOffset = -38f;
            float rowHeight = 41f;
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
                    $"{displayName} 보유 0개",
                    11,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    Color.white);
                RectTransform ncRect = nameCountText.GetComponent<RectTransform>();
                ncRect.anchorMin = new Vector2(0f, 1f);
                ncRect.anchorMax = new Vector2(0f, 1f);
                ncRect.pivot = new Vector2(0f, 1f);
                ncRect.anchoredPosition = new Vector2(10f, -3f);
                ncRect.sizeDelta = new Vector2(124f, 17f);

                Text priceText = CreateUiText(
                    "판매단가",
                    rowObj.transform,
                    defaultFont,
                    "단가 10골드",
                    10,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    new Color(0.92f, 0.93f, 0.98f, 1f));
                RectTransform priceRect = priceText.GetComponent<RectTransform>();
                priceRect.anchorMin = new Vector2(0f, 1f);
                priceRect.anchorMax = new Vector2(0f, 1f);
                priceRect.pivot = new Vector2(0f, 1f);
                priceRect.anchoredPosition = new Vector2(136f, -3f);
                priceRect.sizeDelta = new Vector2(176f, 17f);

                Text historyText = CreateUiText(
                    "시세기록",
                    rowObj.transform,
                    defaultFont,
                    "최근5시: 1.0x",
                    9,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    new Color(0.70f, 0.69f, 0.80f, 1f));
                RectTransform histRect = historyText.GetComponent<RectTransform>();
                histRect.anchorMin = new Vector2(0f, 0f);
                histRect.anchorMax = new Vector2(1f, 0f);
                histRect.pivot = new Vector2(0f, 0f);
                histRect.offsetMin = new Vector2(10f, 3f);
                histRect.offsetMax = new Vector2(-76f, 18f);

                Button rowSellBtn = CreateUiButton(
                    "개별판매버튼",
                    rowObj.transform,
                    uiSquareSprite,
                    defaultFont,
                    "판매",
                    10,
                    new Color(0.28f, 0.56f, 0.78f, 1f),
                    out Text rowSellBtnText,
                    out _);
                RectTransform rowBtnRect = rowSellBtn.GetComponent<RectTransform>();
                rowBtnRect.anchorMin = new Vector2(1f, 0.5f);
                rowBtnRect.anchorMax = new Vector2(1f, 0.5f);
                rowBtnRect.pivot = new Vector2(1f, 0.5f);
                rowBtnRect.anchoredPosition = new Vector2(-6f, 0f);
                rowBtnRect.sizeDelta = new Vector2(64f, 31f);

                SerializedProperty rowProp = rowsProp.GetArrayElementAtIndex(i);
                rowProp.FindPropertyRelative("jellyType").enumValueIndex = (int)type;
                rowProp.FindPropertyRelative("nameAndCountText").objectReferenceValue = nameCountText;
                rowProp.FindPropertyRelative("priceText").objectReferenceValue = priceText;
                rowProp.FindPropertyRelative("historyText").objectReferenceValue = historyText;
                rowProp.FindPropertyRelative("sellButton").objectReferenceValue = rowSellBtn;
                rowProp.FindPropertyRelative("sellButtonText").objectReferenceValue = rowSellBtnText;
            }

            Button popupSellAllBtn = CreateUiButton(
                "팝업전체판매버튼",
                popupPanel.transform,
                uiSquareSprite,
                defaultFont,
                "전체 판매 (보유 젤리 없음)",
                11,
                new Color(0.24f, 0.62f, 0.46f, 1f),
                out Text popupSellAllBtnText,
                out _);
            RectTransform sellAllRect = popupSellAllBtn.GetComponent<RectTransform>();
            sellAllRect.anchorMin = new Vector2(0f, 0f);
            sellAllRect.anchorMax = new Vector2(1f, 0f);
            sellAllRect.pivot = new Vector2(0.5f, 0f);
            sellAllRect.anchoredPosition = new Vector2(0f, 6f);
            sellAllRect.sizeDelta = new Vector2(-12f, 31f);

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
            GameObject slotObj = CreateUiPanel(slotName, parent, uiSquareSprite, new Color(0.20f, 0.18f, 0.28f, 1f));
            RectTransform slotRect = slotObj.GetComponent<RectTransform>();
            slotRect.anchorMin = new Vector2(0f, 0f);
            slotRect.anchorMax = new Vector2(0f, 0f);
            slotRect.pivot = new Vector2(0f, 0f);
            slotRect.anchoredPosition = anchoredPos;
            slotRect.sizeDelta = new Vector2(width, 38f);

            slotButton = slotObj.AddComponent<Button>();
            slotButton.targetGraphic = slotObj.GetComponent<Image>();

            GameObject barObj = CreateUiPanel("색상띠", slotObj.transform, uiSquareSprite, accentColor);
            RectTransform barRect = barObj.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 0.5f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(4f, 0f);
            barObj.GetComponent<Image>().raycastTarget = false;

            Text label = CreateUiText(
                "시세글자",
                slotObj.transform,
                font,
                "딸기 0\n10G -",
                10,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white);
            RectTransform textRect = label.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(8f, 2f);
            textRect.offsetMax = new Vector2(-3f, -2f);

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
            out Sprite isoTileSprite,
            out Sprite oreSprite,
            out Sprite catSprite,
            out Sprite truckSprite,
            out Sprite uiSquareSprite)
        {
            if (!Directory.Exists(SpriteFolder))
            {
                Directory.CreateDirectory(SpriteFolder);
            }

            // 96x64 @ 60 PPU -> 마름모 윗면 폭 1.6, 높이 0.8 + 아래 입체 두께 16px, 피벗은 윗면 중심(0.5, 0.625)
            isoTileSprite = CreateOrLoadSprite(
                IsoTileSpritePath,
                96,
                64,
                60f,
                new Vector2(0.5f, 0.625f),
                GenerateIsoTileTexture);

            oreSprite = CreateOrLoadSprite(
                OreSpritePath,
                48,
                48,
                48f,
                new Vector2(0.5f, 0.5f),
                (w, _) => GenerateJellyOreTexture(w));

            catSprite = CreateOrLoadSprite(
                CatSpritePath,
                48,
                48,
                48f,
                new Vector2(0.5f, 0.35f),
                (w, _) => GenerateCatTexture(w));

            truckSprite = CreateOrLoadSprite(
                TruckSpritePath,
                96,
                48,
                48f,
                new Vector2(0.5f, 0.5f),
                GenerateGoldenTruckTexture);

            uiSquareSprite = CreateOrLoadSprite(
                UiSquarePath,
                16,
                16,
                100f,
                new Vector2(0.5f, 0.5f),
                (w, _) => GenerateSolidSquareTexture(w));
        }

        private static Sprite CreateOrLoadSprite(
            string assetPath,
            int width,
            int height,
            float pixelsPerUnit,
            Vector2 pivot,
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

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                    (settings.spritePivot - pivot).sqrMagnitude > 0.0001f)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot;
                    importer.SetTextureSettings(settings);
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

        private static Texture2D GenerateIsoTileTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            float cx = (width - 1) * 0.5f;
            float cyTop = 40f; // 윗면 마름모 중심 (위 24px, 아래 24px -> 높이 48px)
            float halfW = width * 0.5f - 1f;
            float halfH = 24f;
            float blockThickness = 15f;

            Color topFace = new Color(0.96f, 0.97f, 1.00f, 1f);
            Color topBorder = new Color(0.80f, 0.83f, 0.90f, 1f);
            Color sideLeft = new Color(0.62f, 0.60f, 0.72f, 1f);
            Color sideRight = new Color(0.46f, 0.44f, 0.56f, 1f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = Mathf.Abs(x - cx) / halfW;
                    float ny = Mathf.Abs(y - cyTop) / halfH;
                    float diamond = nx + ny;

                    if (diamond <= 1.0f)
                    {
                        tex.SetPixel(x, y, diamond > 0.92f ? topBorder : topFace);
                        continue;
                    }

                    // 윗면 마름모 아래 변에서 수직으로 내려오는 입체 블록 측면
                    if (nx <= 1.0f)
                    {
                        float bottomEdgeY = cyTop - (1.0f - nx) * halfH;
                        if (y < bottomEdgeY && y >= bottomEdgeY - blockThickness)
                        {
                            tex.SetPixel(x, y, x < cx ? sideLeft : sideRight);
                            continue;
                        }
                    }

                    tex.SetPixel(x, y, Color.clear);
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

                    bool inCab = x >= 6 && x <= 32 && y >= 11 && y <= 34;
                    bool inWindow = x >= 10 && x <= 26 && y >= 21 && y <= 31;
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
