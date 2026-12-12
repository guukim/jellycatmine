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
        private const string UiSquarePath = SpriteFolder + "/ProtoUISquare.png";

        private const string ManagersRootName = "--- JellyMine Managers ---";
        private const string CatsRootName = "--- JellyMine Cats ---";
        private const string HudCanvasName = "HUDCanvas";
        private const string EventSystemName = "EventSystem";

        [MenuItem("Tools/JellyMine/Setup Prototype Scene")]
        public static void SetupPrototypeScene()
        {
            EnsurePrototypeSprites(
                out Sprite tileSprite,
                out Sprite oreSprite,
                out Sprite catSprite,
                out Sprite uiSquareSprite);

            CleanupExistingPrototypeObjects();
            SetupCamera();
            SetupEventSystem();

            GameObject managersRoot = new GameObject(ManagersRootName);

            WindowController windowController = CreateManager<WindowController>("WindowController", managersRoot.transform);
            GameManager gameManager = CreateManager<GameManager>("GameManager", managersRoot.transform);
            MarketManager marketManager = CreateManager<MarketManager>("MarketManager", managersRoot.transform);
            GridManager gridManager = CreateManager<GridManager>("GridManager", managersRoot.transform);

            ConfigureGridManager(gridManager, tileSprite, oreSprite);
            CreateStarterCats(gridManager, gameManager, catSprite);
            CreateHudCanvas(gameManager, marketManager, windowController, uiSquareSprite);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log(
                "[PrototypeSceneBuilder] JellyMine v0.1 prototype scene setup complete! " +
                "Press Play to test. Hotkeys: F1 (Refresh Prices), F2 (Toggle Golden Truck), F3 (+1000G).");
        }

        private static void CleanupExistingPrototypeObjects()
        {
            string[] targetNames =
            {
                ManagersRootName,
                CatsRootName,
                HudCanvasName,
                EventSystemName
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
            // 480px window height / 48 PPU = 10 Unity units -> orthographicSize = 5.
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
                "Cat_Cream",
                catsRoot.transform,
                new Vector3(-1.2f, 0.1f, 0f),
                new Color(1.00f, 0.93f, 0.80f, 1f),
                catSprite,
                gridManager,
                gameManager);

            CreateCat(
                "Cat_Cheese",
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

        private static void CreateHudCanvas(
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

            // Top Bar (480x44)
            GameObject topBarObj = CreateUiPanel(
                "TopBar",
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
                "GoldText",
                topBarObj.transform,
                defaultFont,
                "0 G",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(1.00f, 0.85f, 0.38f, 1f));
            RectTransform goldRect = goldText.GetComponent<RectTransform>();
            goldRect.anchorMin = new Vector2(0f, 0f);
            goldRect.anchorMax = new Vector2(0f, 1f);
            goldRect.pivot = new Vector2(0f, 0.5f);
            goldRect.anchoredPosition = new Vector2(10f, 0f);
            goldRect.sizeDelta = new Vector2(136f, 0f);

            Text countdownText = CreateUiText(
                "CountdownText",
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
            countdownRect.anchoredPosition = new Vector2(22f, 0f);
            countdownRect.sizeDelta = new Vector2(190f, 0f);

            Button pinButton = CreateUiButton(
                "AlwaysOnTopButton",
                topBarObj.transform,
                uiSquareSprite,
                defaultFont,
                "고정 OFF",
                11,
                new Color(0.28f, 0.26f, 0.37f, 1f),
                out Text pinButtonText,
                out Image pinButtonImage);
            RectTransform pinRect = pinButton.GetComponent<RectTransform>();
            pinRect.anchorMin = new Vector2(1f, 0.5f);
            pinRect.anchorMax = new Vector2(1f, 0.5f);
            pinRect.pivot = new Vector2(1f, 0.5f);
            pinRect.anchoredPosition = new Vector2(-8f, 0f);
            pinRect.sizeDelta = new Vector2(78f, 28f);

            // Bottom Dock (480x52)
            GameObject bottomDockObj = CreateUiPanel(
                "BottomDock",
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
                "StrawberrySlot",
                bottomDockObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Strawberry),
                new Vector2(6f, 0f),
                114f);

            Text lemonText = CreateMarketSlot(
                "LemonSlot",
                bottomDockObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Lemon),
                new Vector2(126f, 0f),
                114f);

            Text grapeText = CreateMarketSlot(
                "GrapeSlot",
                bottomDockObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Grape),
                new Vector2(246f, 0f),
                114f);

            Button sellAllButton = CreateUiButton(
                "SellAllButton",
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

            // Wire HUDController serialized fields
            SerializedObject hudSo = new SerializedObject(hudController);
            hudSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            hudSo.FindProperty("marketManager").objectReferenceValue = marketManager;
            hudSo.FindProperty("windowController").objectReferenceValue = windowController;
            hudSo.FindProperty("goldText").objectReferenceValue = goldText;
            hudSo.FindProperty("countdownText").objectReferenceValue = countdownText;
            hudSo.FindProperty("alwaysOnTopButton").objectReferenceValue = pinButton;
            hudSo.FindProperty("alwaysOnTopButtonText").objectReferenceValue = pinButtonText;
            hudSo.FindProperty("alwaysOnTopButtonImage").objectReferenceValue = pinButtonImage;
            hudSo.FindProperty("strawberryPriceText").objectReferenceValue = strawberryText;
            hudSo.FindProperty("lemonPriceText").objectReferenceValue = lemonText;
            hudSo.FindProperty("grapePriceText").objectReferenceValue = grapeText;
            hudSo.FindProperty("sellAllButton").objectReferenceValue = sellAllButton;
            hudSo.FindProperty("sellAllButtonText").objectReferenceValue = sellAllButtonText;
            hudSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Text CreateMarketSlot(
            string slotName,
            Transform parent,
            Sprite uiSquareSprite,
            Font font,
            Color accentColor,
            Vector2 anchoredPos,
            float width)
        {
            GameObject slotObj = CreateUiPanel(slotName, parent, uiSquareSprite, new Color(0.20f, 0.18f, 0.27f, 1f));
            RectTransform slotRect = slotObj.GetComponent<RectTransform>();
            slotRect.anchorMin = new Vector2(0f, 0.5f);
            slotRect.anchorMax = new Vector2(0f, 0.5f);
            slotRect.pivot = new Vector2(0f, 0.5f);
            slotRect.anchoredPosition = anchoredPos;
            slotRect.sizeDelta = new Vector2(width, 40f);

            GameObject barObj = CreateUiPanel("AccentBar", slotObj.transform, uiSquareSprite, accentColor);
            RectTransform barRect = barObj.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 0.5f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(5f, 0f);

            Text label = CreateUiText(
                "PriceText",
                slotObj.transform,
                font,
                "딸기 x0\n10G -",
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
                "Label",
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
            out Sprite uiSquareSprite)
        {
            if (!Directory.Exists(SpriteFolder))
            {
                Directory.CreateDirectory(SpriteFolder);
            }

            tileSprite = CreateOrLoadSprite(TileSpritePath, 48, 48f, GenerateTileTexture);
            oreSprite = CreateOrLoadSprite(OreSpritePath, 48, 48f, GenerateJellyOreTexture);
            catSprite = CreateOrLoadSprite(CatSpritePath, 48, 48f, GenerateCatTexture);
            uiSquareSprite = CreateOrLoadSprite(UiSquarePath, 16, 100f, GenerateSolidSquareTexture);
        }

        private static Sprite CreateOrLoadSprite(
            string assetPath,
            int size,
            float pixelsPerUnit,
            System.Func<int, Texture2D> generator)
        {
            if (!File.Exists(assetPath))
            {
                Texture2D texture = generator(size);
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

                    // Left and right triangular ears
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

                    // Eyes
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
    }
}
#endif
