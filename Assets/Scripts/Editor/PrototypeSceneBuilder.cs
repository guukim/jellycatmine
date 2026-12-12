#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using JellyMine.Cat;
using JellyMine.Core;
using JellyMine.Grid;
using JellyMine.Market;
using JellyMine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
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
        private const string ArtFolder = "Assets/Art";
        private const string IslandArtPath = ArtFolder + "/island_5x5.png";
        private const string IslandNightArtPath = ArtFolder + "/island_night.png";
        private const string IslandBakeryArtPath = ArtFolder + "/island_bakery.png";
        private const string CatCheeseArtPath = ArtFolder + "/cat_cheese.png";
        private const string CatCalicoArtPath = ArtFolder + "/cat_calico.png";
        private const string CatBlackArtPath = ArtFolder + "/cat_black.png";
        private const string JellyOresArtPath = ArtFolder + "/jelly_ores.png";
        private const string TruckArtPath = ArtFolder + "/golden_truck.png";
        private const string PuddingArtPath = ArtFolder + "/pudding_trampoline.png";
        private const string CatnipArtPath = ArtFolder + "/catnip_cushion.png";
        private const string MineCartArtPath = ArtFolder + "/mine_cart.png";
        private const string SnackBowlArtPath = ArtFolder + "/snack_bowl.png";
        private const string PanelSafetyLeftPath = ArtFolder + "/panel_safety.png";
        private const string PanelBannerLeftPath = ArtFolder + "/panel_banner.png";
        private const string PanelDangerLeftPath = ArtFolder + "/panel_danger.png";
        private const string PanelSafetyRightPath = ArtFolder + "/panel_safety_right.png";
        private const string PanelBannerRightPath = ArtFolder + "/panel_banner_right.png";
        private const string PanelDangerRightPath = ArtFolder + "/panel_danger_right.png";

        private const string SpriteFolder = "Assets/Sprites/Prototype";
        private const string UiSquarePath = SpriteFolder + "/ProtoUISquare.png";
        private const string PuddingFallbackPath = SpriteFolder + "/ProtoPuddingTrampoline.png";
        private const string CatnipFallbackPath = SpriteFolder + "/ProtoCatnipCushion.png";
        private const string MineCartFallbackPath = SpriteFolder + "/ProtoMineCart.png";
        private const string SnackBowlFallbackPath = SpriteFolder + "/ProtoSnackBowl.png";
        private const string IsoHighlightPath = SpriteFolder + "/ProtoIsoHighlight.png";

        private const string SliceNameStrawberry = "Jelly_Strawberry";
        private const string SliceNameLemon = "Jelly_Lemon";
        private const string SliceNameGrape = "Jelly_Grape";
        private const string SliceNameGolden = "Jelly_Golden";

        private const string IslandRootName = "디오라마섬_5x5";
        private const string PanelsRootName = "--- 좌우간판패널 ---";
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

        [MenuItem("Tools/JellyMine/Reset Save Data")]
        public static void ResetSaveDataMenu()
        {
            ResetSaveDataInternal();
        }

        [MenuItem("젤리광산/세이브 데이터 초기화")]
        public static void ResetSaveDataKoreanMenu()
        {
            ResetSaveDataInternal();
        }

        private static void ResetSaveDataInternal()
        {
            string savePath = SaveSystem.GetDefaultSaveFilePath();
            bool deleted = false;
            if (File.Exists(savePath))
            {
                File.Delete(savePath);
                deleted = true;
            }

            if (Application.isPlaying && SaveSystem.Instance != null)
            {
                SaveSystem.Instance.ResetSaveAndGame();
            }

            Debug.Log(deleted
                ? $"[세이브 초기화] 저장 파일을 삭제했습니다: {savePath}"
                : $"[세이브 초기화] 삭제할 저장 파일이 없습니다. ({savePath})");
        }

        private static void BuildSceneInternal()
        {
            Sprite uiSquareSprite = EnsureUiSquareSprite();
            Sprite highlightDiamondSprite = EnsureIsoHighlightSprite();

            ImportPixelArtAssets(
                out Sprite islandSprite,
                out Sprite islandNightSprite,
                out Sprite islandBakerySprite,
                out Sprite catCheeseSprite,
                out Sprite catCalicoSprite,
                out Sprite catBlackSprite,
                out Sprite truckSprite,
                out Sprite puddingSprite,
                out Sprite catnipSprite,
                out Sprite mineCartSprite,
                out Sprite snackBowlSprite,
                out Sprite leftSafetySprite,
                out Sprite leftBannerSprite,
                out Sprite leftDangerSprite,
                out Sprite rightSafetySprite,
                out Sprite rightBannerSprite,
                out Sprite rightDangerSprite,
                out Dictionary<JellyType, Sprite> oreSprites);

            CleanupExistingPrototypeObjects();
            SetupTransparentCamera();
            SetupEventSystem();

            GameObject managersRoot = new GameObject(ManagersRootName);

            WindowController windowController = CreateManager<WindowController>("창제어매니저", managersRoot.transform);
            GameManager gameManager = CreateManager<GameManager>("게임매니저", managersRoot.transform);
            CollectionBuffManager collectionBuffManager = CreateManager<CollectionBuffManager>("보유버프매니저", managersRoot.transform);
            MarketManager marketManager = CreateManager<MarketManager>("시세매니저", managersRoot.transform);
            SaveSystem saveSystem = CreateManager<SaveSystem>("저장시스템", managersRoot.transform);
            GridManager gridManager = CreateManager<GridManager>("그리드매니저", managersRoot.transform);
            IslandThemeManager themeManager = CreateManager<IslandThemeManager>("섬테마매니저", managersRoot.transform);
            PanelDecorController panelController = CreateManager<PanelDecorController>("패널데코매니저", managersRoot.transform);
            DesktopInputWatcher inputWatcher = CreateManager<DesktopInputWatcher>("입력감지매니저", managersRoot.transform);
            ProductivityManager productivityManager = CreateProductivityManager(managersRoot.transform);
            PlacementController placementController = CreateManager<PlacementController>("꾸미기배치매니저", managersRoot.transform);

            GameObject catsRoot = new GameObject(CatsRootName);
            GameObject veinsRoot = new GameObject("고정작업구역묶음");
            veinsRoot.transform.SetParent(gridManager.transform, false);

            ConfigureSaveSystem(saveSystem, gameManager, marketManager, gridManager);
            ConfigureGridManager(
                gridManager,
                oreSprites,
                mineCartSprite,
                catCheeseSprite,
                catCalicoSprite,
                catBlackSprite,
                puddingSprite,
                catnipSprite,
                snackBowlSprite,
                uiSquareSprite,
                catsRoot.transform,
                veinsRoot.transform);
            ConfigureInputWatcher(inputWatcher, gridManager, gameManager);

            SpriteRenderer islandRenderer = CreateDioramaIsland(islandSprite);
            ConfigureIslandThemeManager(themeManager, islandRenderer, islandSprite, islandNightSprite, islandBakerySprite);
            CreateAndConfigurePanelSlots(
                panelController,
                leftSafetySprite,
                leftBannerSprite,
                leftDangerSprite,
                rightSafetySprite,
                rightBannerSprite,
                rightDangerSprite);

            CreateFixedWorkZonePreview(veinsRoot.transform, gridManager, oreSprites, mineCartSprite);
            CreatePreviewStarterCat(catsRoot.transform, gridManager, gameManager, catCheeseSprite, uiSquareSprite);

            MarketPopupUI marketPopupUI = CreateMinimalHudCanvas(
                gameManager,
                collectionBuffManager,
                marketManager,
                windowController,
                productivityManager,
                inputWatcher,
                placementController,
                gridManager,
                highlightDiamondSprite,
                uiSquareSprite);

            CreateGoldenTruck(marketManager, marketPopupUI, truckSprite, uiSquareSprite);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log(
                "[씬 자동 배치] 젤리 광산 고양이 — 섬 테마·좌우 패널·데코 1개 제한 포함 전체 씬 배치가 완료되었습니다! " +
                "단축키: F1(시세), F2(황금트럭), F3(+1000G), F4(초기화), F5(자리비움), F6(피버).");
        }

        private static void ImportPixelArtAssets(
            out Sprite islandSprite,
            out Sprite islandNightSprite,
            out Sprite islandBakerySprite,
            out Sprite catCheeseSprite,
            out Sprite catCalicoSprite,
            out Sprite catBlackSprite,
            out Sprite truckSprite,
            out Sprite puddingSprite,
            out Sprite catnipSprite,
            out Sprite mineCartSprite,
            out Sprite snackBowlSprite,
            out Sprite leftSafetySprite,
            out Sprite leftBannerSprite,
            out Sprite leftDangerSprite,
            out Sprite rightSafetySprite,
            out Sprite rightBannerSprite,
            out Sprite rightDangerSprite,
            out Dictionary<JellyType, Sprite> oreSprites)
        {
            // 섬 테마 3종 (2048x2048, PPU=256, Point, Uncompressed)
            islandSprite = ConfigureSinglePixelSprite(IslandArtPath, 256f, new Vector2(0.5f, 0.5f));
            islandNightSprite = ConfigureSinglePixelSprite(IslandNightArtPath, 256f, new Vector2(0.5f, 0.5f));
            islandBakerySprite = ConfigureSinglePixelSprite(IslandBakeryArtPath, 256f, new Vector2(0.5f, 0.5f));

            // 기본 캐릭터·트럭·광석
            catCheeseSprite = ConfigureSinglePixelSprite(CatCheeseArtPath, 1024f, new Vector2(0.47f, 0.205f));
            truckSprite = ConfigureSinglePixelSprite(TruckArtPath, 920f, new Vector2(0.5f, 0.48f));
            oreSprites = ConfigureAndLoadJellyOreSprites(JellyOresArtPath);

            // 고양이·데코 픽셀 아트
            catCalicoSprite = ConfigureSinglePixelSprite(CatCalicoArtPath, 1024f, new Vector2(0.47f, 0.205f));
            catBlackSprite = ConfigureSinglePixelSprite(CatBlackArtPath, 1024f, new Vector2(0.47f, 0.205f));

            puddingSprite = File.Exists(PuddingArtPath)
                ? ConfigureSinglePixelSprite(PuddingArtPath, 1060f, new Vector2(0.50f, 0.26f))
                : EnsureFallbackDecoSprite(PuddingFallbackPath, GeneratePuddingTrampolineTexture, new Vector2(0.5f, 0.22f));

            catnipSprite = File.Exists(CatnipArtPath)
                ? ConfigureSinglePixelSprite(CatnipArtPath, 1250f, new Vector2(0.50f, 0.44f))
                : EnsureFallbackDecoSprite(CatnipFallbackPath, GenerateCatnipCushionTexture, new Vector2(0.5f, 0.25f));

            mineCartSprite = File.Exists(MineCartArtPath)
                ? ConfigureSinglePixelSprite(MineCartArtPath, 920f, new Vector2(0.50f, 0.30f))
                : EnsureFallbackDecoSprite(MineCartFallbackPath, GenerateMineCartTexture, new Vector2(0.5f, 0.30f));

            snackBowlSprite = File.Exists(SnackBowlArtPath)
                ? ConfigureSinglePixelSprite(SnackBowlArtPath, 1020f, new Vector2(0.50f, 0.38f))
                : EnsureFallbackDecoSprite(SnackBowlFallbackPath, GenerateSnackBowlTexture, new Vector2(0.5f, 0.38f));

            // 좌·우 간판 패널 6종 (PPU=640, Point, Uncompressed, 기둥 바닥 실측 피벗)
            leftSafetySprite = ConfigureSinglePixelSprite(PanelSafetyLeftPath, 640f, new Vector2(0.47f, 0.24f));
            leftBannerSprite = ConfigureSinglePixelSprite(PanelBannerLeftPath, 640f, new Vector2(0.49f, 0.13f));
            leftDangerSprite = ConfigureSinglePixelSprite(PanelDangerLeftPath, 640f, new Vector2(0.50f, 0.15f));

            rightSafetySprite = ConfigureSinglePixelSprite(PanelSafetyRightPath, 640f, new Vector2(0.47f, 0.15f));
            rightBannerSprite = ConfigureSinglePixelSprite(PanelBannerRightPath, 640f, new Vector2(0.50f, 0.24f));
            rightDangerSprite = ConfigureSinglePixelSprite(PanelDangerRightPath, 640f, new Vector2(0.50f, 0.15f));
        }

        private static Sprite ConfigureSinglePixelSprite(string assetPath, float pixelsPerUnit, Vector2 pivot)
        {
            if (!File.Exists(assetPath))
            {
                Debug.LogWarning($"[아트 임포트] 파일을 찾을 수 없습니다: {assetPath}");
                return null;
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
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

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }

                if (!Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit))
                {
                    importer.spritePixelsPerUnit = pixelsPerUnit;
                    dirty = true;
                }

                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    dirty = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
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

                if (importer.maxTextureSize < 2048)
                {
                    importer.maxTextureSize = 2048;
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

        private static Dictionary<JellyType, Sprite> ConfigureAndLoadJellyOreSprites(string assetPath)
        {
            Dictionary<JellyType, Sprite> map = new Dictionary<JellyType, Sprite>();

            if (!File.Exists(assetPath))
            {
                Debug.LogWarning($"[아트 임포트] 젤리 광석 시트를 찾을 수 없습니다: {assetPath}");
                return map;
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }

            if (importer != null)
            {
                bool baseDirty = false;

                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    baseDirty = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Multiple)
                {
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    baseDirty = true;
                }

                if (!Mathf.Approximately(importer.spritePixelsPerUnit, 900f))
                {
                    importer.spritePixelsPerUnit = 900f;
                    baseDirty = true;
                }

                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    baseDirty = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    baseDirty = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    baseDirty = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    baseDirty = true;
                }

                if (importer.maxTextureSize < 2048)
                {
                    importer.maxTextureSize = 2048;
                    baseDirty = true;
                }

                if (baseDirty)
                {
                    importer.SaveAndReimport();
                    importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                }

                if (importer != null)
                {
                    SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
                    factory.Init();
                    ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
                    if (dataProvider != null)
                    {
                        dataProvider.InitSpriteEditorDataProvider();
                        SpriteRect[] existingRects = dataProvider.GetSpriteRects();

                        SpriteRect[] desiredRects =
                        {
                            BuildSliceRect(SliceNameStrawberry, new Rect(62f, 1056f, 900f, 900f), new Vector2(0.50f, 0.22f), existingRects),
                            BuildSliceRect(SliceNameLemon, new Rect(1082f, 1032f, 900f, 900f), new Vector2(0.50f, 0.22f), existingRects),
                            BuildSliceRect(SliceNameGrape, new Rect(68f, 58f, 900f, 900f), new Vector2(0.50f, 0.22f), existingRects),
                            BuildSliceRect(SliceNameGolden, new Rect(1024f, 124f, 900f, 900f), new Vector2(0.50f, 0.22f), existingRects)
                        };

                        dataProvider.SetSpriteRects(desiredRects);
                        dataProvider.Apply();
                        importer.SaveAndReimport();
                    }
                }
            }

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                Sprite sprite = subAssets[i] as Sprite;
                if (sprite == null)
                {
                    continue;
                }

                if (sprite.name == SliceNameStrawberry)
                {
                    map[JellyType.Strawberry] = sprite;
                }
                else if (sprite.name == SliceNameLemon)
                {
                    map[JellyType.Lemon] = sprite;
                }
                else if (sprite.name == SliceNameGrape)
                {
                    map[JellyType.Grape] = sprite;
                }
                else if (sprite.name == SliceNameGolden)
                {
                    map[JellyType.Golden] = sprite;
                }
            }

            return map;
        }

        private static SpriteRect BuildSliceRect(string sliceName, Rect rect, Vector2 pivot, SpriteRect[] existingRects)
        {
            GUID spriteId = GUID.Generate();
            if (existingRects != null)
            {
                for (int i = 0; i < existingRects.Length; i++)
                {
                    if (existingRects[i].name == sliceName)
                    {
                        spriteId = existingRects[i].spriteID;
                        break;
                    }
                }
            }

            return new SpriteRect
            {
                name = sliceName,
                spriteID = spriteId,
                rect = rect,
                alignment = SpriteAlignment.Custom,
                pivot = pivot
            };
        }

        private static void CleanupExistingPrototypeObjects()
        {
            string[] targetNames =
            {
                IslandRootName,
                PanelsRootName,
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

        private static void ConfigureSaveSystem(
            SaveSystem saveSystem,
            GameManager gameManager,
            MarketManager marketManager,
            GridManager gridManager)
        {
            SerializedObject so = new SerializedObject(saveSystem);
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
            so.FindProperty("marketManager").objectReferenceValue = marketManager;
            so.FindProperty("gridManager").objectReferenceValue = gridManager;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureGridManager(
            GridManager gridManager,
            Dictionary<JellyType, Sprite> oreSprites,
            Sprite mineCartSprite,
            Sprite catCheeseSprite,
            Sprite catCalicoSprite,
            Sprite catBlackSprite,
            Sprite puddingSprite,
            Sprite catnipSprite,
            Sprite snackBowlSprite,
            Sprite uiSquareSprite,
            Transform catsRoot,
            Transform veinsRoot)
        {
            SerializedObject so = new SerializedObject(gridManager);
            so.FindProperty("columns").intValue = 5;
            so.FindProperty("rows").intValue = 5;
            so.FindProperty("tileWidth").floatValue = 1.562f;
            so.FindProperty("tileHeight").floatValue = 0.827f;
            so.FindProperty("gridOriginOffset").vector2Value = new Vector2(0f, -0.685f);
            so.FindProperty("veinHeightOffset").floatValue = 0.0f;
            so.FindProperty("veinSpriteScale").floatValue = 1.18f;
            so.FindProperty("cartHeightOffset").floatValue = 0.0f;
            so.FindProperty("cartSpriteScale").floatValue = 1.0f;
            so.FindProperty("decoHeightOffset").floatValue = 0.0f;
            so.FindProperty("decoSpriteScale").floatValue = 1.0f;

            so.FindProperty("strawberryVeinCoord").vector2IntValue = new Vector2Int(0, 4);
            so.FindProperty("lemonVeinCoord").vector2IntValue = new Vector2Int(2, 4);
            so.FindProperty("grapeVeinCoord").vector2IntValue = new Vector2Int(4, 4);
            so.FindProperty("dropoffCartCoord").vector2IntValue = new Vector2Int(2, 0);

            so.FindProperty("mineCartSprite").objectReferenceValue = mineCartSprite;
            so.FindProperty("catCheeseSprite").objectReferenceValue = catCheeseSprite;
            so.FindProperty("catCalicoSprite").objectReferenceValue = catCalicoSprite;
            so.FindProperty("catBlackSprite").objectReferenceValue = catBlackSprite;
            so.FindProperty("puddingTrampolineSprite").objectReferenceValue = puddingSprite;
            so.FindProperty("catnipCushionSprite").objectReferenceValue = catnipSprite;
            so.FindProperty("snackBowlSprite").objectReferenceValue = snackBowlSprite;
            so.FindProperty("uiSquareSprite").objectReferenceValue = uiSquareSprite;
            so.FindProperty("catsRoot").objectReferenceValue = catsRoot;
            so.FindProperty("veinsRoot").objectReferenceValue = veinsRoot;

            if (oreSprites != null)
            {
                if (oreSprites.TryGetValue(JellyType.Strawberry, out Sprite strawberry))
                {
                    so.FindProperty("strawberryOreSprite").objectReferenceValue = strawberry;
                }

                if (oreSprites.TryGetValue(JellyType.Lemon, out Sprite lemon))
                {
                    so.FindProperty("lemonOreSprite").objectReferenceValue = lemon;
                }

                if (oreSprites.TryGetValue(JellyType.Grape, out Sprite grape))
                {
                    so.FindProperty("grapeOreSprite").objectReferenceValue = grape;
                }

                if (oreSprites.TryGetValue(JellyType.Golden, out Sprite golden))
                {
                    so.FindProperty("goldenOreSprite").objectReferenceValue = golden;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateFixedWorkZonePreview(
            Transform veinsRoot,
            GridManager gridManager,
            Dictionary<JellyType, Sprite> oreSprites,
            Sprite mineCartSprite)
        {
            CreatePreviewVein(veinsRoot, gridManager, new Vector2Int(0, 4), JellyType.Strawberry, oreSprites);
            CreatePreviewVein(veinsRoot, gridManager, new Vector2Int(2, 4), JellyType.Lemon, oreSprites);
            CreatePreviewVein(veinsRoot, gridManager, new Vector2Int(4, 4), JellyType.Grape, oreSprites);

            Vector2Int cartCoord = new Vector2Int(2, 0);
            GameObject cartObj = new GameObject("프리뷰_젤리광차");
            cartObj.transform.SetParent(veinsRoot, false);
            cartObj.transform.position = gridManager.GridToIsoWorld(cartCoord.x, cartCoord.y);
            cartObj.transform.localScale = Vector3.one;
            SpriteRenderer cartSr = cartObj.AddComponent<SpriteRenderer>();
            cartSr.sprite = mineCartSprite;
            cartSr.color = Color.white;
            cartSr.sortingOrder = gridManager.GetIsoSortingOrder(cartCoord.x, cartCoord.y, 1);
        }

        private static void CreatePreviewVein(
            Transform veinsRoot,
            GridManager gridManager,
            Vector2Int coord,
            JellyType type,
            Dictionary<JellyType, Sprite> oreSprites)
        {
            GameObject obj = new GameObject($"프리뷰_고정광맥_{JellyMetadata.GetDisplayName(type)}");
            obj.transform.SetParent(veinsRoot, false);
            obj.transform.position = gridManager.GridToIsoWorld(coord.x, coord.y);
            obj.transform.localScale = new Vector3(1.18f, 1.18f, 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            if (oreSprites != null && oreSprites.TryGetValue(type, out Sprite sprite))
            {
                sr.sprite = sprite;
            }
            sr.color = Color.white;
            sr.sortingOrder = gridManager.GetIsoSortingOrder(coord.x, coord.y, 0);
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

        private static SpriteRenderer CreateDioramaIsland(Sprite islandSprite)
        {
            GameObject islandObj = new GameObject(IslandRootName);
            islandObj.transform.position = new Vector3(0f, 0.30f, 0f);
            islandObj.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

            SpriteRenderer sr = islandObj.AddComponent<SpriteRenderer>();
            sr.sprite = islandSprite;
            sr.color = Color.white;
            sr.sortingOrder = GridManager.IslandSortingOrder;
            return sr;
        }

        private static void ConfigureIslandThemeManager(
            IslandThemeManager themeManager,
            SpriteRenderer islandRenderer,
            Sprite springCherrySprite,
            Sprite starryNightSprite,
            Sprite sweetBakerySprite)
        {
            SerializedObject so = new SerializedObject(themeManager);
            so.FindProperty("islandRenderer").objectReferenceValue = islandRenderer;
            so.FindProperty("springCherrySprite").objectReferenceValue = springCherrySprite;
            so.FindProperty("starryNightSprite").objectReferenceValue = starryNightSprite;
            so.FindProperty("sweetBakerySprite").objectReferenceValue = sweetBakerySprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateAndConfigurePanelSlots(
            PanelDecorController panelController,
            Sprite leftSafetySprite,
            Sprite leftBannerSprite,
            Sprite leftDangerSprite,
            Sprite rightSafetySprite,
            Sprite rightBannerSprite,
            Sprite rightDangerSprite)
        {
            GameObject panelsRoot = new GameObject(PanelsRootName);

            // 북서쪽(좌측 상단 바깥 경계) 패널 슬롯
            GameObject leftPanelObj = new GameObject("LeftPanel_북서쪽");
            leftPanelObj.transform.SetParent(panelsRoot.transform, false);
            leftPanelObj.transform.position = new Vector3(-2.15f, 2.05f, 0f);
            leftPanelObj.transform.localScale = Vector3.one;
            SpriteRenderer leftSr = leftPanelObj.AddComponent<SpriteRenderer>();
            leftSr.flipX = false;
            leftSr.color = Color.white;
            leftSr.sortingOrder = PanelDecorController.PanelSortingOrder;
            leftSr.enabled = false;

            // 북동쪽(우측 상단 바깥 경계) 패널 슬롯
            GameObject rightPanelObj = new GameObject("RightPanel_북동쪽");
            rightPanelObj.transform.SetParent(panelsRoot.transform, false);
            rightPanelObj.transform.position = new Vector3(2.15f, 2.05f, 0f);
            rightPanelObj.transform.localScale = Vector3.one;
            SpriteRenderer rightSr = rightPanelObj.AddComponent<SpriteRenderer>();
            rightSr.flipX = false;
            rightSr.color = Color.white;
            rightSr.sortingOrder = PanelDecorController.PanelSortingOrder;
            rightSr.enabled = false;

            SerializedObject so = new SerializedObject(panelController);
            so.FindProperty("leftPanelRenderer").objectReferenceValue = leftSr;
            so.FindProperty("rightPanelRenderer").objectReferenceValue = rightSr;
            so.FindProperty("leftSafetySprite").objectReferenceValue = leftSafetySprite;
            so.FindProperty("leftBannerSprite").objectReferenceValue = leftBannerSprite;
            so.FindProperty("leftDangerSprite").objectReferenceValue = leftDangerSprite;
            so.FindProperty("rightSafetySprite").objectReferenceValue = rightSafetySprite;
            so.FindProperty("rightBannerSprite").objectReferenceValue = rightBannerSprite;
            so.FindProperty("rightDangerSprite").objectReferenceValue = rightDangerSprite;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePreviewStarterCat(
            Transform catsRoot,
            GridManager gridManager,
            GameManager gameManager,
            Sprite catSprite,
            Sprite uiSquareSprite)
        {
            Font defaultFont = GetDefaultBuiltinFont();
            Vector3 position = gridManager.GridToIsoWorld(2, 2) + new Vector3(0f, 0.02f, 0f);

            GameObject catObj = new GameObject("고양이_치즈냥_1");
            catObj.transform.SetParent(catsRoot, false);
            catObj.transform.position = position;
            catObj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            GameObject visualObj = new GameObject("Visual");
            visualObj.transform.SetParent(catObj.transform, false);
            visualObj.transform.localPosition = Vector3.zero;
            visualObj.transform.localRotation = Quaternion.identity;
            visualObj.transform.localScale = Vector3.one;

            SpriteRenderer sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sprite = catSprite;
            sr.color = Color.white;
            sr.sortingOrder = gridManager.GetIsoSortingOrderForWorld(position, 2);

            GameObject carryObj = new GameObject("운반젤리");
            carryObj.transform.SetParent(catObj.transform, false);
            carryObj.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            carryObj.transform.localScale = new Vector3(0.46f, 0.46f, 1f);
            SpriteRenderer carrySr = carryObj.AddComponent<SpriteRenderer>();
            carrySr.sortingOrder = sr.sortingOrder + 4;
            carryObj.SetActive(false);

            GameObject bubbleObj = new GameObject("상태말풍선", typeof(RectTransform), typeof(Canvas));
            bubbleObj.transform.SetParent(catObj.transform, false);
            bubbleObj.transform.localPosition = new Vector3(0f, 1.46f, 0f);
            bubbleObj.transform.localScale = new Vector3(0.015f, 0.015f, 1f);

            Canvas bubbleCanvas = bubbleObj.GetComponent<Canvas>();
            bubbleCanvas.renderMode = RenderMode.WorldSpace;
            bubbleCanvas.sortingOrder = sr.sortingOrder + 10;

            RectTransform bubbleRect = bubbleObj.GetComponent<RectTransform>();
            bubbleRect.sizeDelta = new Vector2(96f, 28f);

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
            so.FindProperty("catType").enumValueIndex = (int)CatType.Cheese;
            so.FindProperty("gridManager").objectReferenceValue = gridManager;
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
            so.FindProperty("visualTransform").objectReferenceValue = visualObj.transform;
            so.FindProperty("visualSpriteRenderer").objectReferenceValue = sr;
            so.FindProperty("statusBubbleRoot").objectReferenceValue = bubbleObj;
            so.FindProperty("statusBubbleText").objectReferenceValue = bubbleText;
            so.FindProperty("statusBubbleCanvas").objectReferenceValue = bubbleCanvas;
            so.FindProperty("carriedJellyRenderer").objectReferenceValue = carrySr;
            so.FindProperty("footStandOffsetY").floatValue = 0.02f;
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
            truckObj.transform.position = new Vector3(6.5f, -2.35f, 0f);
            truckObj.transform.localScale = new Vector3(1.0f, 1.0f, 1f);

            SpriteRenderer sr = truckObj.AddComponent<SpriteRenderer>();
            sr.sprite = truckSprite;
            sr.color = Color.white;
            sr.sortingOrder = 80;

            BoxCollider2D col = truckObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.85f, 1.55f);

            GameObject bannerObj = new GameObject("트럭보너스배너", typeof(RectTransform), typeof(Canvas));
            bannerObj.transform.SetParent(truckObj.transform, false);
            bannerObj.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            bannerObj.transform.localScale = new Vector3(0.015f, 0.015f, 1f);

            Canvas bannerCanvas = bannerObj.GetComponent<Canvas>();
            bannerCanvas.renderMode = RenderMode.WorldSpace;
            bannerCanvas.sortingOrder = 85;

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
            truckSo.FindProperty("laneY").floatValue = -2.35f;
            truckSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MarketPopupUI CreateMinimalHudCanvas(
            GameManager gameManager,
            CollectionBuffManager collectionBuffManager,
            MarketManager marketManager,
            WindowController windowController,
            ProductivityManager productivityManager,
            DesktopInputWatcher inputWatcher,
            PlacementController placementController,
            GridManager gridManager,
            Sprite highlightDiamondSprite,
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
            ShopPopupUI shopPopupUI = canvasObj.AddComponent<ShopPopupUI>();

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

            // 2행: 미니 시세표 3종 (68px x 3) + [상점] (42px) + [꾸미기] (50px) + [25분 집중] (78px)
            Text strawberryText = CreateMarketSlot(
                "딸기시세칸",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Strawberry),
                new Vector2(6f, 6f),
                68f,
                out Button strawberrySlotBtn);

            Text lemonText = CreateMarketSlot(
                "레몬시세칸",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Lemon),
                new Vector2(77f, 6f),
                68f,
                out Button lemonSlotBtn);

            Text grapeText = CreateMarketSlot(
                "포도시세칸",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                JellyMetadata.GetColor(JellyType.Grape),
                new Vector2(148f, 6f),
                68f,
                out Button grapeSlotBtn);

            Button shopButton = CreateUiButton(
                "상점버튼",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                "상점",
                11,
                new Color(0.76f, 0.42f, 0.24f, 1f),
                out _,
                out _);
            RectTransform shopBtnRect = shopButton.GetComponent<RectTransform>();
            shopBtnRect.anchorMin = new Vector2(0f, 0f);
            shopBtnRect.anchorMax = new Vector2(0f, 0f);
            shopBtnRect.pivot = new Vector2(0f, 0f);
            shopBtnRect.anchoredPosition = new Vector2(220f, 6f);
            shopBtnRect.sizeDelta = new Vector2(42f, 38f);

            Button decorateButton = CreateUiButton(
                "꾸미기버튼",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                "꾸미기",
                11,
                new Color(0.36f, 0.30f, 0.54f, 1f),
                out Text decorateButtonText,
                out Image decorateButtonImage);
            RectTransform decoBtnRect = decorateButton.GetComponent<RectTransform>();
            decoBtnRect.anchorMin = new Vector2(0f, 0f);
            decoBtnRect.anchorMax = new Vector2(0f, 0f);
            decoBtnRect.pivot = new Vector2(0f, 0f);
            decoBtnRect.anchoredPosition = new Vector2(266f, 6f);
            decoBtnRect.sizeDelta = new Vector2(50f, 38f);

            Button focusTimerButton = CreateUiButton(
                "뽀모도로집중버튼",
                floatingBarObj.transform,
                uiSquareSprite,
                defaultFont,
                "25분 집중\n25:00",
                10,
                new Color(0.24f, 0.56f, 0.45f, 1f),
                out Text focusTimerButtonText,
                out Image focusTimerButtonImage);
            RectTransform focusRect = focusTimerButton.GetComponent<RectTransform>();
            focusRect.anchorMin = new Vector2(1f, 0f);
            focusRect.anchorMax = new Vector2(1f, 0f);
            focusRect.pivot = new Vector2(1f, 0f);
            focusRect.anchoredPosition = new Vector2(-6f, 6f);
            focusRect.sizeDelta = new Vector2(78f, 38f);

            // 팝업 및 팔레트 패널 생성
            BuildMarketPopupPanel(
                canvasObj.transform,
                marketPopupUI,
                gameManager,
                marketManager,
                uiSquareSprite,
                defaultFont);

            BuildShopPopupPanel(
                canvasObj.transform,
                shopPopupUI,
                gameManager,
                collectionBuffManager,
                uiSquareSprite,
                defaultFont);

            BuildPlacementPalettePanel(
                canvasObj.transform,
                placementController,
                gridManager,
                gameManager,
                highlightDiamondSprite,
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
            hudSo.FindProperty("shopPopupUI").objectReferenceValue = shopPopupUI;
            hudSo.FindProperty("placementController").objectReferenceValue = placementController;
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

            hudSo.FindProperty("shopButton").objectReferenceValue = shopButton;
            hudSo.FindProperty("decorateButton").objectReferenceValue = decorateButton;
            hudSo.FindProperty("decorateButtonText").objectReferenceValue = decorateButtonText;
            hudSo.FindProperty("decorateButtonImage").objectReferenceValue = decorateButtonImage;
            hudSo.FindProperty("focusTimerButton").objectReferenceValue = focusTimerButton;
            hudSo.FindProperty("focusTimerButtonText").objectReferenceValue = focusTimerButtonText;
            hudSo.FindProperty("focusTimerButtonImage").objectReferenceValue = focusTimerButtonImage;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            return marketPopupUI;
        }

        private static void BuildPlacementPalettePanel(
            Transform canvasTransform,
            PlacementController placementController,
            GridManager gridManager,
            GameManager gameManager,
            Sprite highlightDiamondSprite,
            Sprite uiSquareSprite,
            Font defaultFont)
        {
            GameObject palettePanel = CreateUiPanel(
                "꾸미기팔레트바",
                canvasTransform,
                uiSquareSprite,
                new Color(0.12f, 0.11f, 0.20f, 0.94f));
            RectTransform rect = palettePanel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 96f);
            rect.sizeDelta = new Vector2(404f, 54f);

            Text helperText = CreateUiText(
                "꾸미기안내글자",
                palettePanel.transform,
                defaultFont,
                "빈 칸 클릭: 배치  |  데코 칸 클릭·우클릭: 회수",
                10,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.88f, 0.98f, 1f));
            RectTransform helpRect = helperText.GetComponent<RectTransform>();
            helpRect.anchorMin = new Vector2(0f, 1f);
            helpRect.anchorMax = new Vector2(1f, 1f);
            helpRect.pivot = new Vector2(0.5f, 1f);
            helpRect.anchoredPosition = new Vector2(0f, -2f);
            helpRect.sizeDelta = new Vector2(0f, 16f);

            Button puddingBtn = CreateUiButton(
                "푸딩선택버튼",
                palettePanel.transform,
                uiSquareSprite,
                defaultFont,
                "푸딩 (0)",
                10,
                new Color(0.90f, 0.62f, 0.22f, 1f),
                out Text puddingBtnText,
                out Image puddingBtnImage);
            RectTransform pRect = puddingBtn.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0f, 0f);
            pRect.anchorMax = new Vector2(0f, 0f);
            pRect.pivot = new Vector2(0f, 0f);
            pRect.anchoredPosition = new Vector2(8f, 6f);
            pRect.sizeDelta = new Vector2(104f, 26f);

            Button catnipBtn = CreateUiButton(
                "캣닙선택버튼",
                palettePanel.transform,
                uiSquareSprite,
                defaultFont,
                "캣닙방석 (0)",
                10,
                new Color(0.24f, 0.23f, 0.34f, 1f),
                out Text catnipBtnText,
                out Image catnipBtnImage);
            RectTransform cRect = catnipBtn.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0f, 0f);
            cRect.anchorMax = new Vector2(0f, 0f);
            cRect.pivot = new Vector2(0f, 0f);
            cRect.anchoredPosition = new Vector2(116f, 6f);
            cRect.sizeDelta = new Vector2(108f, 26f);

            Button snackBtn = CreateUiButton(
                "밥그릇선택버튼",
                palettePanel.transform,
                uiSquareSprite,
                defaultFont,
                "밥그릇 (0)",
                10,
                new Color(0.24f, 0.23f, 0.34f, 1f),
                out Text snackBtnText,
                out Image snackBtnImage);
            RectTransform sRect = snackBtn.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0f, 0f);
            sRect.anchorMax = new Vector2(0f, 0f);
            sRect.pivot = new Vector2(0f, 0f);
            sRect.anchoredPosition = new Vector2(228f, 6f);
            sRect.sizeDelta = new Vector2(104f, 26f);

            Button exitBtn = CreateUiButton(
                "꾸미기완료버튼",
                palettePanel.transform,
                uiSquareSprite,
                defaultFont,
                "완료",
                10,
                new Color(0.24f, 0.58f, 0.44f, 1f),
                out _,
                out _);
            RectTransform eRect = exitBtn.GetComponent<RectTransform>();
            eRect.anchorMin = new Vector2(1f, 0f);
            eRect.anchorMax = new Vector2(1f, 0f);
            eRect.pivot = new Vector2(1f, 0f);
            eRect.anchoredPosition = new Vector2(-8f, 6f);
            eRect.sizeDelta = new Vector2(58f, 26f);

            SerializedObject pcSo = new SerializedObject(placementController);
            pcSo.FindProperty("gridManager").objectReferenceValue = gridManager;
            pcSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            pcSo.FindProperty("highlightDiamondSprite").objectReferenceValue = highlightDiamondSprite;
            pcSo.FindProperty("placementBarPanel").objectReferenceValue = palettePanel;
            pcSo.FindProperty("puddingSelectButton").objectReferenceValue = puddingBtn;
            pcSo.FindProperty("puddingSelectButtonText").objectReferenceValue = puddingBtnText;
            pcSo.FindProperty("puddingSelectButtonImage").objectReferenceValue = puddingBtnImage;
            pcSo.FindProperty("catnipSelectButton").objectReferenceValue = catnipBtn;
            pcSo.FindProperty("catnipSelectButtonText").objectReferenceValue = catnipBtnText;
            pcSo.FindProperty("catnipSelectButtonImage").objectReferenceValue = catnipBtnImage;
            pcSo.FindProperty("snackBowlSelectButton").objectReferenceValue = snackBtn;
            pcSo.FindProperty("snackBowlSelectButtonText").objectReferenceValue = snackBtnText;
            pcSo.FindProperty("snackBowlSelectButtonImage").objectReferenceValue = snackBtnImage;
            pcSo.FindProperty("exitPlacementButton").objectReferenceValue = exitBtn;
            pcSo.FindProperty("helperStatusText").objectReferenceValue = helperText;
            pcSo.ApplyModifiedPropertiesWithoutUndo();

            palettePanel.SetActive(false);
        }

        private static void BuildShopPopupPanel(
            Transform canvasTransform,
            ShopPopupUI shopPopupUI,
            GameManager gameManager,
            CollectionBuffManager collectionBuffManager,
            Sprite uiSquareSprite,
            Font defaultFont)
        {
            GameObject popupPanel = CreateUiPanel(
                "상점팝업",
                canvasTransform,
                uiSquareSprite,
                new Color(0.11f, 0.10f, 0.17f, 0.96f));
            RectTransform popupRect = popupPanel.GetComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(0.5f, 0f);
            popupRect.anchorMax = new Vector2(0.5f, 0f);
            popupRect.pivot = new Vector2(0.5f, 0f);
            popupRect.anchoredPosition = new Vector2(0f, 96f);
            popupRect.sizeDelta = new Vector2(404f, 282f);

            // 헤더 (높이 32px)
            GameObject headerObj = CreateUiPanel(
                "상점헤더",
                popupPanel.transform,
                uiSquareSprite,
                new Color(0.18f, 0.16f, 0.27f, 1f));
            RectTransform headerRect = headerObj.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.sizeDelta = new Vector2(0f, 32f);

            Text titleText = CreateUiText(
                "상점제목",
                headerObj.transform,
                defaultFont,
                "젤리 광산 상점",
                12,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white);
            RectTransform titleRect = titleText.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 0.5f);
            titleRect.anchoredPosition = new Vector2(10f, 0f);
            titleRect.sizeDelta = new Vector2(120f, 0f);

            Text goldHeaderText = CreateUiText(
                "상점골드",
                headerObj.transform,
                defaultFont,
                "보유 0G",
                11,
                FontStyle.Bold,
                TextAnchor.MiddleRight,
                new Color(1.00f, 0.85f, 0.38f, 1f));
            RectTransform ghRect = goldHeaderText.GetComponent<RectTransform>();
            ghRect.anchorMin = new Vector2(1f, 0f);
            ghRect.anchorMax = new Vector2(1f, 1f);
            ghRect.pivot = new Vector2(1f, 0.5f);
            ghRect.anchoredPosition = new Vector2(-58f, 0f);
            ghRect.sizeDelta = new Vector2(140f, 0f);

            Button closeBtn = CreateUiButton(
                "상점닫기버튼",
                headerObj.transform,
                uiSquareSprite,
                defaultFont,
                "닫기",
                10,
                new Color(0.45f, 0.24f, 0.30f, 1f),
                out _,
                out _);
            RectTransform closeRect = closeBtn.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 0.5f);
            closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.pivot = new Vector2(1f, 0.5f);
            closeRect.anchoredPosition = new Vector2(-6f, 0f);
            closeRect.sizeDelta = new Vector2(46f, 22f);

            // 보유 효과(영구 도감 버프) 표시 줄 (y: -33, 높이 18px)
            GameObject buffBarObj = CreateUiPanel(
                "보유버프표시줄",
                popupPanel.transform,
                uiSquareSprite,
                new Color(0.14f, 0.21f, 0.22f, 0.95f));
            RectTransform buffBarRect = buffBarObj.GetComponent<RectTransform>();
            buffBarRect.anchorMin = new Vector2(0f, 1f);
            buffBarRect.anchorMax = new Vector2(1f, 1f);
            buffBarRect.pivot = new Vector2(0.5f, 1f);
            buffBarRect.anchoredPosition = new Vector2(0f, -33f);
            buffBarRect.sizeDelta = new Vector2(-12f, 18f);

            Text collectionBuffText = CreateUiText(
                "보유버프글자",
                buffBarObj.transform,
                defaultFont,
                "보유 버프: 채굴 속도 +0% (0종)",
                10,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.56f, 0.96f, 0.74f, 1f));
            RectTransform cbRect = collectionBuffText.GetComponent<RectTransform>();
            cbRect.anchorMin = Vector2.zero;
            cbRect.anchorMax = Vector2.one;
            cbRect.offsetMin = Vector2.zero;
            cbRect.offsetMax = Vector2.zero;

            // 5개 탭 버튼 줄 (y: -54, 높이 26px, 각 76px x 5 + 간격 3px)
            Button catsTabBtn = CreateUiButton(
                "탭_고양이채용",
                popupPanel.transform,
                uiSquareSprite,
                defaultFont,
                "고양이",
                10,
                new Color(0.90f, 0.62f, 0.22f, 1f),
                out _,
                out Image catsTabImg);
            SetTopLeftRect(catsTabBtn.GetComponent<RectTransform>(), 6f, -54f, 76f, 26f);

            Button decosTabBtn = CreateUiButton(
                "탭_기능성데코",
                popupPanel.transform,
                uiSquareSprite,
                defaultFont,
                "데코",
                10,
                new Color(0.24f, 0.23f, 0.34f, 1f),
                out _,
                out Image decosTabImg);
            SetTopLeftRect(decosTabBtn.GetComponent<RectTransform>(), 85f, -54f, 76f, 26f);

            Button pickaxeTabBtn = CreateUiButton(
                "탭_곡괭이강화",
                popupPanel.transform,
                uiSquareSprite,
                defaultFont,
                "곡괭이",
                10,
                new Color(0.24f, 0.23f, 0.34f, 1f),
                out _,
                out Image pickaxeTabImg);
            SetTopLeftRect(pickaxeTabBtn.GetComponent<RectTransform>(), 164f, -54f, 76f, 26f);

            Button themesTabBtn = CreateUiButton(
                "탭_섬테마",
                popupPanel.transform,
                uiSquareSprite,
                defaultFont,
                "섬 테마",
                10,
                new Color(0.24f, 0.23f, 0.34f, 1f),
                out _,
                out Image themesTabImg);
            SetTopLeftRect(themesTabBtn.GetComponent<RectTransform>(), 243f, -54f, 76f, 26f);

            Button panelsTabBtn = CreateUiButton(
                "탭_패널",
                popupPanel.transform,
                uiSquareSprite,
                defaultFont,
                "패널",
                10,
                new Color(0.24f, 0.23f, 0.34f, 1f),
                out _,
                out Image panelsTabImg);
            SetTopLeftRect(panelsTabBtn.GetComponent<RectTransform>(), 322f, -54f, 76f, 26f);

            // 탭 콘텐츠 영역 (5종)
            GameObject catsTabPanel = CreateTabContainer("패널_고양이채용", popupPanel.transform);
            GameObject decosTabPanel = CreateTabContainer("패널_기능성데코", popupPanel.transform);
            GameObject pickaxeTabPanel = CreateTabContainer("패널_곡괭이강화", popupPanel.transform);
            GameObject themesTabPanel = CreateTabContainer("패널_섬테마", popupPanel.transform);
            GameObject panelsTabPanel = CreateTabContainer("패널_간판패널", popupPanel.transform);

            SerializedObject shopSo = new SerializedObject(shopPopupUI);
            shopSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            shopSo.FindProperty("collectionBuffManager").objectReferenceValue = collectionBuffManager;
            shopSo.FindProperty("popupPanel").objectReferenceValue = popupPanel;
            shopSo.FindProperty("goldHeaderText").objectReferenceValue = goldHeaderText;
            shopSo.FindProperty("collectionBuffText").objectReferenceValue = collectionBuffText;
            shopSo.FindProperty("closeButton").objectReferenceValue = closeBtn;
            shopSo.FindProperty("catsTabButton").objectReferenceValue = catsTabBtn;
            shopSo.FindProperty("catsTabButtonImage").objectReferenceValue = catsTabImg;
            shopSo.FindProperty("decosTabButton").objectReferenceValue = decosTabBtn;
            shopSo.FindProperty("decosTabButtonImage").objectReferenceValue = decosTabImg;
            shopSo.FindProperty("pickaxeTabButton").objectReferenceValue = pickaxeTabBtn;
            shopSo.FindProperty("pickaxeTabButtonImage").objectReferenceValue = pickaxeTabImg;
            shopSo.FindProperty("themesTabButton").objectReferenceValue = themesTabBtn;
            shopSo.FindProperty("themesTabButtonImage").objectReferenceValue = themesTabImg;
            shopSo.FindProperty("panelsTabButton").objectReferenceValue = panelsTabBtn;
            shopSo.FindProperty("panelsTabButtonImage").objectReferenceValue = panelsTabImg;
            shopSo.FindProperty("catsTabPanel").objectReferenceValue = catsTabPanel;
            shopSo.FindProperty("decosTabPanel").objectReferenceValue = decosTabPanel;
            shopSo.FindProperty("pickaxeTabPanel").objectReferenceValue = pickaxeTabPanel;
            shopSo.FindProperty("themesTabPanel").objectReferenceValue = themesTabPanel;
            shopSo.FindProperty("panelsTabPanel").objectReferenceValue = panelsTabPanel;

            // --- 탭 1: 고양이 채용 ---
            Text slotCountText = CreateUiText(
                "고양이인원표시",
                catsTabPanel.transform,
                defaultFont,
                "출근 고양이: 1 / 4마리",
                11,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(0.84f, 0.90f, 1.00f, 1f));
            SetTopLeftRect(slotCountText.GetComponent<RectTransform>(), 8f, -2f, 360f, 18f);
            shopSo.FindProperty("catSlotCountText").objectReferenceValue = slotCountText;

            CatType[] catTypes = ShopCatalog.AllCatTypes;
            SerializedProperty catRowsProp = shopSo.FindProperty("catRows");
            catRowsProp.arraySize = catTypes.Length;

            for (int i = 0; i < catTypes.Length; i++)
            {
                CatType type = catTypes[i];
                GameObject rowObj = CreateUiPanel(
                    $"고양이행_{ShopCatalog.GetCatName(type)}",
                    catsTabPanel.transform,
                    uiSquareSprite,
                    new Color(0.18f, 0.17f, 0.25f, 1f));
                RectTransform rRect = rowObj.GetComponent<RectTransform>();
                rRect.anchorMin = new Vector2(0f, 1f);
                rRect.anchorMax = new Vector2(1f, 1f);
                rRect.pivot = new Vector2(0.5f, 1f);
                rRect.anchoredPosition = new Vector2(0f, -24f - i * 54f);
                rRect.sizeDelta = new Vector2(-12f, 49f);

                Text rowTitle = CreateUiText(
                    "이름가격",
                    rowObj.transform,
                    defaultFont,
                    ShopCatalog.GetCatName(type),
                    11,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    Color.white);
                SetTopLeftRect(rowTitle.GetComponent<RectTransform>(), 10f, -4f, 270f, 18f);

                Text rowDesc = CreateUiText(
                    "설명",
                    rowObj.transform,
                    defaultFont,
                    ShopCatalog.GetCatDescription(type),
                    10,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    new Color(0.75f, 0.74f, 0.85f, 1f));
                SetTopLeftRect(rowDesc.GetComponent<RectTransform>(), 10f, -24f, 290f, 18f);

                Button buyBtn = CreateUiButton(
                    "채용버튼",
                    rowObj.transform,
                    uiSquareSprite,
                    defaultFont,
                    "채용",
                    10,
                    new Color(0.24f, 0.60f, 0.46f, 1f),
                    out Text buyBtnText,
                    out _);
                RectTransform bRect = buyBtn.GetComponent<RectTransform>();
                bRect.anchorMin = new Vector2(1f, 0.5f);
                bRect.anchorMax = new Vector2(1f, 0.5f);
                bRect.pivot = new Vector2(1f, 0.5f);
                bRect.anchoredPosition = new Vector2(-6f, 0f);
                bRect.sizeDelta = new Vector2(72f, 34f);

                SerializedProperty rowProp = catRowsProp.GetArrayElementAtIndex(i);
                rowProp.FindPropertyRelative("catType").enumValueIndex = (int)type;
                rowProp.FindPropertyRelative("titleText").objectReferenceValue = rowTitle;
                rowProp.FindPropertyRelative("descText").objectReferenceValue = rowDesc;
                rowProp.FindPropertyRelative("buyButton").objectReferenceValue = buyBtn;
                rowProp.FindPropertyRelative("buyButtonText").objectReferenceValue = buyBtnText;
            }

            // --- 탭 2: 기능성 데코 ---
            DecoType[] decoTypes = ShopCatalog.AllDecoTypes;
            SerializedProperty decoRowsProp = shopSo.FindProperty("decoRows");
            decoRowsProp.arraySize = decoTypes.Length;

            for (int i = 0; i < decoTypes.Length; i++)
            {
                DecoType type = decoTypes[i];
                GameObject rowObj = CreateUiPanel(
                    $"데코행_{ShopCatalog.GetDecoShortName(type)}",
                    decosTabPanel.transform,
                    uiSquareSprite,
                    new Color(0.18f, 0.17f, 0.25f, 1f));
                RectTransform rRect = rowObj.GetComponent<RectTransform>();
                rRect.anchorMin = new Vector2(0f, 1f);
                rRect.anchorMax = new Vector2(1f, 1f);
                rRect.pivot = new Vector2(0.5f, 1f);
                rRect.anchoredPosition = new Vector2(0f, -6f - i * 60f);
                rRect.sizeDelta = new Vector2(-12f, 54f);

                Text rowTitle = CreateUiText(
                    "데코이름가격",
                    rowObj.transform,
                    defaultFont,
                    ShopCatalog.GetDecoName(type),
                    11,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    Color.white);
                SetTopLeftRect(rowTitle.GetComponent<RectTransform>(), 10f, -5f, 290f, 18f);

                Text rowDesc = CreateUiText(
                    "데코설명",
                    rowObj.transform,
                    defaultFont,
                    ShopCatalog.GetDecoDescription(type),
                    10,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.76f, 0.88f, 1f));
                SetTopLeftRect(rowDesc.GetComponent<RectTransform>(), 10f, -27f, 295f, 20f);

                Button buyBtn = CreateUiButton(
                    "데코구매버튼",
                    rowObj.transform,
                    uiSquareSprite,
                    defaultFont,
                    "구매",
                    11,
                    new Color(0.28f, 0.56f, 0.78f, 1f),
                    out Text buyBtnText,
                    out _);
                RectTransform bRect = buyBtn.GetComponent<RectTransform>();
                bRect.anchorMin = new Vector2(1f, 0.5f);
                bRect.anchorMax = new Vector2(1f, 0.5f);
                bRect.pivot = new Vector2(1f, 0.5f);
                bRect.anchoredPosition = new Vector2(-8f, 0f);
                bRect.sizeDelta = new Vector2(68f, 34f);

                SerializedProperty rowProp = decoRowsProp.GetArrayElementAtIndex(i);
                rowProp.FindPropertyRelative("decoType").enumValueIndex = (int)type;
                rowProp.FindPropertyRelative("titleText").objectReferenceValue = rowTitle;
                rowProp.FindPropertyRelative("descText").objectReferenceValue = rowDesc;
                rowProp.FindPropertyRelative("buyButton").objectReferenceValue = buyBtn;
                rowProp.FindPropertyRelative("buyButtonText").objectReferenceValue = buyBtnText;
            }

            // --- 탭 3: 곡괭이 강화 ---
            GameObject pickCard = CreateUiPanel(
                "곡괭이강화카드",
                pickaxeTabPanel.transform,
                uiSquareSprite,
                new Color(0.18f, 0.17f, 0.25f, 1f));
            RectTransform cardRect = pickCard.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(1f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.anchoredPosition = new Vector2(0f, -10f);
            cardRect.sizeDelta = new Vector2(-12f, 166f);

            Text pickLevelText = CreateUiText(
                "곡괭이레벨표시",
                pickCard.transform,
                defaultFont,
                "현재 곡괭이 Lv.1 (전체 채굴 속도 +0%)",
                13,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(1.00f, 0.88f, 0.42f, 1f));
            RectTransform plRect = pickLevelText.GetComponent<RectTransform>();
            plRect.anchorMin = new Vector2(0f, 1f);
            plRect.anchorMax = new Vector2(1f, 1f);
            plRect.pivot = new Vector2(0.5f, 1f);
            plRect.anchoredPosition = new Vector2(0f, -18f);
            plRect.sizeDelta = new Vector2(-16f, 28f);

            Text pickBonusText = CreateUiText(
                "곡괭이효과설명",
                pickCard.transform,
                defaultFont,
                "다음 강화 Lv.2 달성 시 모든 고양이 채굴 속도 +15%!",
                11,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.86f, 0.94f, 1f));
            RectTransform pbRect = pickBonusText.GetComponent<RectTransform>();
            pbRect.anchorMin = new Vector2(0f, 1f);
            pbRect.anchorMax = new Vector2(1f, 1f);
            pbRect.pivot = new Vector2(0.5f, 1f);
            pbRect.anchoredPosition = new Vector2(0f, -54f);
            pbRect.sizeDelta = new Vector2(-20f, 44f);

            Button pickUpgradeBtn = CreateUiButton(
                "곡괭이강화버튼",
                pickCard.transform,
                uiSquareSprite,
                defaultFont,
                "곡괭이 강화하기 (80G)",
                12,
                new Color(0.90f, 0.56f, 0.18f, 1f),
                out Text pickUpgradeBtnText,
                out _);
            RectTransform puRect = pickUpgradeBtn.GetComponent<RectTransform>();
            puRect.anchorMin = new Vector2(0.5f, 0f);
            puRect.anchorMax = new Vector2(0.5f, 0f);
            puRect.pivot = new Vector2(0.5f, 0f);
            puRect.anchoredPosition = new Vector2(0f, 16f);
            puRect.sizeDelta = new Vector2(240f, 40f);

            shopSo.FindProperty("pickaxeLevelText").objectReferenceValue = pickLevelText;
            shopSo.FindProperty("pickaxeBonusText").objectReferenceValue = pickBonusText;
            shopSo.FindProperty("pickaxeUpgradeButton").objectReferenceValue = pickUpgradeBtn;
            shopSo.FindProperty("pickaxeUpgradeButtonText").objectReferenceValue = pickUpgradeBtnText;

            // --- 탭 4: 섬 테마 ---
            IslandThemeType[] themeTypes = ShopCatalog.AllThemeTypes;
            SerializedProperty themeRowsProp = shopSo.FindProperty("themeRows");
            themeRowsProp.arraySize = themeTypes.Length;

            for (int i = 0; i < themeTypes.Length; i++)
            {
                IslandThemeType type = themeTypes[i];
                GameObject rowObj = CreateUiPanel(
                    $"테마행_{ShopCatalog.GetThemeName(type)}",
                    themesTabPanel.transform,
                    uiSquareSprite,
                    new Color(0.18f, 0.17f, 0.25f, 1f));
                RectTransform rRect = rowObj.GetComponent<RectTransform>();
                rRect.anchorMin = new Vector2(0f, 1f);
                rRect.anchorMax = new Vector2(1f, 1f);
                rRect.pivot = new Vector2(0.5f, 1f);
                rRect.anchoredPosition = new Vector2(0f, -6f - i * 60f);
                rRect.sizeDelta = new Vector2(-12f, 54f);

                Text rowTitle = CreateUiText(
                    "테마이름가격",
                    rowObj.transform,
                    defaultFont,
                    ShopCatalog.GetThemeName(type),
                    11,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    Color.white);
                SetTopLeftRect(rowTitle.GetComponent<RectTransform>(), 10f, -5f, 290f, 18f);

                Text rowDesc = CreateUiText(
                    "테마설명",
                    rowObj.transform,
                    defaultFont,
                    ShopCatalog.GetThemeDescription(type),
                    10,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.76f, 0.88f, 1f));
                SetTopLeftRect(rowDesc.GetComponent<RectTransform>(), 10f, -27f, 295f, 20f);

                Button actionBtn = CreateUiButton(
                    "테마액션버튼",
                    rowObj.transform,
                    uiSquareSprite,
                    defaultFont,
                    "교체",
                    11,
                    new Color(0.32f, 0.50f, 0.78f, 1f),
                    out Text actionBtnText,
                    out Image actionBtnImg);
                RectTransform bRect = actionBtn.GetComponent<RectTransform>();
                bRect.anchorMin = new Vector2(1f, 0.5f);
                bRect.anchorMax = new Vector2(1f, 0.5f);
                bRect.pivot = new Vector2(1f, 0.5f);
                bRect.anchoredPosition = new Vector2(-8f, 0f);
                bRect.sizeDelta = new Vector2(68f, 34f);

                SerializedProperty rowProp = themeRowsProp.GetArrayElementAtIndex(i);
                rowProp.FindPropertyRelative("themeType").enumValueIndex = (int)type;
                rowProp.FindPropertyRelative("titleText").objectReferenceValue = rowTitle;
                rowProp.FindPropertyRelative("descText").objectReferenceValue = rowDesc;
                rowProp.FindPropertyRelative("actionButton").objectReferenceValue = actionBtn;
                rowProp.FindPropertyRelative("actionButtonText").objectReferenceValue = actionBtnText;
                rowProp.FindPropertyRelative("actionButtonImage").objectReferenceValue = actionBtnImg;
            }

            // --- 탭 5: 좌·우 패널 ---
            PanelType[] panelTypes = ShopCatalog.BuyablePanelTypes;
            SerializedProperty panelRowsProp = shopSo.FindProperty("panelRows");
            panelRowsProp.arraySize = panelTypes.Length;

            for (int i = 0; i < panelTypes.Length; i++)
            {
                PanelType type = panelTypes[i];
                GameObject rowObj = CreateUiPanel(
                    $"패널행_{ShopCatalog.GetPanelName(type)}",
                    panelsTabPanel.transform,
                    uiSquareSprite,
                    new Color(0.18f, 0.17f, 0.25f, 1f));
                RectTransform rRect = rowObj.GetComponent<RectTransform>();
                rRect.anchorMin = new Vector2(0f, 1f);
                rRect.anchorMax = new Vector2(1f, 1f);
                rRect.pivot = new Vector2(0.5f, 1f);
                rRect.anchoredPosition = new Vector2(0f, -6f - i * 60f);
                rRect.sizeDelta = new Vector2(-12f, 54f);

                Text rowTitle = CreateUiText(
                    "패널이름가격",
                    rowObj.transform,
                    defaultFont,
                    ShopCatalog.GetPanelName(type),
                    11,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    Color.white);
                SetTopLeftRect(rowTitle.GetComponent<RectTransform>(), 10f, -5f, 255f, 18f);

                Text rowDesc = CreateUiText(
                    "패널설명",
                    rowObj.transform,
                    defaultFont,
                    ShopCatalog.GetPanelDescription(type),
                    9,
                    FontStyle.Normal,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.76f, 0.88f, 1f));
                SetTopLeftRect(rowDesc.GetComponent<RectTransform>(), 10f, -27f, 255f, 20f);

                Button buyBtn = CreateUiButton(
                    "패널구매버튼",
                    rowObj.transform,
                    uiSquareSprite,
                    defaultFont,
                    "구매",
                    10,
                    new Color(0.76f, 0.46f, 0.20f, 1f),
                    out Text buyBtnText,
                    out _);
                RectTransform buyRect = buyBtn.GetComponent<RectTransform>();
                buyRect.anchorMin = new Vector2(1f, 0.5f);
                buyRect.anchorMax = new Vector2(1f, 0.5f);
                buyRect.pivot = new Vector2(1f, 0.5f);
                buyRect.anchoredPosition = new Vector2(-8f, 0f);
                buyRect.sizeDelta = new Vector2(68f, 36f);

                Button leftBtn = CreateUiButton(
                    "좌장착버튼",
                    rowObj.transform,
                    uiSquareSprite,
                    defaultFont,
                    "좌 장착",
                    10,
                    new Color(0.32f, 0.50f, 0.78f, 1f),
                    out Text leftBtnText,
                    out Image leftBtnImg);
                RectTransform leftRect = leftBtn.GetComponent<RectTransform>();
                leftRect.anchorMin = new Vector2(1f, 0.5f);
                leftRect.anchorMax = new Vector2(1f, 0.5f);
                leftRect.pivot = new Vector2(1f, 0.5f);
                leftRect.anchoredPosition = new Vector2(-64f, 0f);
                leftRect.sizeDelta = new Vector2(52f, 34f);
                leftBtn.gameObject.SetActive(false);

                Button rightBtn = CreateUiButton(
                    "우장착버튼",
                    rowObj.transform,
                    uiSquareSprite,
                    defaultFont,
                    "우 장착",
                    10,
                    new Color(0.32f, 0.50f, 0.78f, 1f),
                    out Text rightBtnText,
                    out Image rightBtnImg);
                RectTransform rightRect = rightBtn.GetComponent<RectTransform>();
                rightRect.anchorMin = new Vector2(1f, 0.5f);
                rightRect.anchorMax = new Vector2(1f, 0.5f);
                rightRect.pivot = new Vector2(1f, 0.5f);
                rightRect.anchoredPosition = new Vector2(-8f, 0f);
                rightRect.sizeDelta = new Vector2(52f, 34f);
                rightBtn.gameObject.SetActive(false);

                SerializedProperty rowProp = panelRowsProp.GetArrayElementAtIndex(i);
                rowProp.FindPropertyRelative("panelType").enumValueIndex = (int)type;
                rowProp.FindPropertyRelative("titleText").objectReferenceValue = rowTitle;
                rowProp.FindPropertyRelative("descText").objectReferenceValue = rowDesc;
                rowProp.FindPropertyRelative("buyButton").objectReferenceValue = buyBtn;
                rowProp.FindPropertyRelative("buyButtonText").objectReferenceValue = buyBtnText;
                rowProp.FindPropertyRelative("equipLeftButton").objectReferenceValue = leftBtn;
                rowProp.FindPropertyRelative("equipLeftButtonText").objectReferenceValue = leftBtnText;
                rowProp.FindPropertyRelative("equipLeftButtonImage").objectReferenceValue = leftBtnImg;
                rowProp.FindPropertyRelative("equipRightButton").objectReferenceValue = rightBtn;
                rowProp.FindPropertyRelative("equipRightButtonText").objectReferenceValue = rightBtnText;
                rowProp.FindPropertyRelative("equipRightButtonImage").objectReferenceValue = rightBtnImg;
            }

            shopSo.ApplyModifiedPropertiesWithoutUndo();

            decosTabPanel.SetActive(false);
            pickaxeTabPanel.SetActive(false);
            themesTabPanel.SetActive(false);
            panelsTabPanel.SetActive(false);
            popupPanel.SetActive(false);
        }

        private static GameObject CreateTabContainer(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(0f, 6f);
            rect.offsetMax = new Vector2(0f, -84f);
            return obj;
        }

        private static void SetTopLeftRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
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
                SetTopLeftRect(nameCountText.GetComponent<RectTransform>(), 10f, -3f, 124f, 17f);

                Text priceText = CreateUiText(
                    "판매단가",
                    rowObj.transform,
                    defaultFont,
                    "단가 10골드",
                    10,
                    FontStyle.Bold,
                    TextAnchor.MiddleLeft,
                    new Color(0.92f, 0.93f, 0.98f, 1f));
                SetTopLeftRect(priceText.GetComponent<RectTransform>(), 136f, -3f, 176f, 17f);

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
                9,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white);
            RectTransform textRect = label.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.offsetMin = new Vector2(7f, 2f);
            textRect.offsetMax = new Vector2(-2f, -2f);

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

        private static Sprite EnsureUiSquareSprite()
        {
            if (!Directory.Exists(SpriteFolder))
            {
                Directory.CreateDirectory(SpriteFolder);
            }

            if (!File.Exists(UiSquarePath))
            {
                Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[16 * 16];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Color.white;
                }

                texture.SetPixels(pixels);
                texture.Apply();
                byte[] pngBytes = texture.EncodeToPNG();
                Object.DestroyImmediate(texture);
                File.WriteAllBytes(UiSquarePath, pngBytes);
                AssetDatabase.ImportAsset(UiSquarePath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(UiSquarePath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(UiSquarePath);
        }

        private static Sprite EnsureIsoHighlightSprite()
        {
            if (!Directory.Exists(SpriteFolder))
            {
                Directory.CreateDirectory(SpriteFolder);
            }

            if (!File.Exists(IsoHighlightPath))
            {
                Texture2D tex = new Texture2D(96, 48, TextureFormat.RGBA32, false);
                float cx = 47.5f;
                float cy = 23.5f;
                for (int y = 0; y < 48; y++)
                {
                    for (int x = 0; x < 96; x++)
                    {
                        float d = Mathf.Abs(x - cx) / 46f + Mathf.Abs(y - cy) / 22.5f;
                        if (d <= 1.0f)
                        {
                            Color col = d > 0.86f
                                ? new Color(1f, 1f, 1f, 0.95f)
                                : new Color(1f, 1f, 1f, 0.65f);
                            tex.SetPixel(x, y, col);
                        }
                        else
                        {
                            tex.SetPixel(x, y, Color.clear);
                        }
                    }
                }

                tex.Apply();
                byte[] bytes = tex.EncodeToPNG();
                Object.DestroyImmediate(tex);
                File.WriteAllBytes(IsoHighlightPath, bytes);
                AssetDatabase.ImportAsset(IsoHighlightPath, ImportAssetOptions.ForceUpdate);
            }

            return ConfigureSinglePixelSprite(IsoHighlightPath, 61.5f, new Vector2(0.5f, 0.5f));
        }

        private static Sprite EnsureFallbackDecoSprite(
            string assetPath,
            System.Func<int, Texture2D> generator,
            Vector2 pivot)
        {
            if (!Directory.Exists(SpriteFolder))
            {
                Directory.CreateDirectory(SpriteFolder);
            }

            if (!File.Exists(assetPath))
            {
                Texture2D tex = generator(64);
                byte[] bytes = tex.EncodeToPNG();
                Object.DestroyImmediate(tex);
                File.WriteAllBytes(assetPath, bytes);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            return ConfigureSinglePixelSprite(assetPath, 64f, pivot);
        }

        private static Texture2D GeneratePuddingTrampolineTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color plate = new Color(0.95f, 0.94f, 0.98f, 1f);
            Color plateEdge = new Color(0.68f, 0.66f, 0.78f, 1f);
            Color custard = new Color(1.00f, 0.87f, 0.42f, 1f);
            Color custardShade = new Color(0.92f, 0.74f, 0.28f, 1f);
            Color caramel = new Color(0.54f, 0.26f, 0.12f, 1f);
            Color outline = new Color(0.28f, 0.16f, 0.10f, 1f);

            float cx = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dxPlate = (x - cx) / 26f;
                    float dyPlate = (y - 14f) / 8f;
                    bool inPlate = dxPlate * dxPlate + dyPlate * dyPlate <= 1f;

                    float t = Mathf.Clamp01((y - 15f) / 28f);
                    float halfWidth = Mathf.Lerp(21f, 14f, t);
                    bool inBody = y >= 15 && y <= 43 && Mathf.Abs(x - cx) <= halfWidth;
                    bool inCaramel = inBody && y >= 35 - Mathf.RoundToInt(Mathf.Sin((x - cx) * 0.35f) * 2.5f);

                    if (inCaramel)
                    {
                        bool edge = y >= 42 || Mathf.Abs(x - cx) >= halfWidth - 1.5f;
                        tex.SetPixel(x, y, edge ? outline : caramel);
                    }
                    else if (inBody)
                    {
                        bool edge = Mathf.Abs(x - cx) >= halfWidth - 1.5f;
                        tex.SetPixel(x, y, edge ? outline : (x > cx + 4 ? custardShade : custard));
                    }
                    else if (inPlate)
                    {
                        bool edge = dxPlate * dxPlate + dyPlate * dyPlate > 0.82f;
                        tex.SetPixel(x, y, edge ? plateEdge : plate);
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

        private static Texture2D GenerateCatnipCushionTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color mintLight = new Color(0.56f, 0.90f, 0.72f, 1f);
            Color mintDark = new Color(0.36f, 0.72f, 0.54f, 1f);
            Color leaf = new Color(0.24f, 0.62f, 0.34f, 1f);
            Color outline = new Color(0.16f, 0.34f, 0.24f, 1f);

            float cx = (size - 1) * 0.5f;
            float cy = 22f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / 25f;
                    float dy = (y - cy) / 13f;
                    float dist = dx * dx + dy * dy;

                    if (dist <= 1.0f)
                    {
                        bool edge = dist > 0.84f;
                        bool leafMark = Mathf.Abs(x - cx) < 6 && Mathf.Abs(y - (cy + 2)) < 4;
                        Color c = edge ? outline : (leafMark ? leaf : (y > cy ? mintLight : mintDark));
                        tex.SetPixel(x, y, c);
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

        private static Texture2D GenerateMineCartTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color wood = new Color(0.64f, 0.42f, 0.24f, 1f);
            Color metal = new Color(0.32f, 0.32f, 0.38f, 1f);
            Color outline = new Color(0.18f, 0.12f, 0.10f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inBody = x >= 12 && x <= 51 && y >= 16 && y <= 44;
                    bool inWheelL = (x - 22) * (x - 22) + (y - 14) * (y - 14) <= 36;
                    bool inWheelR = (x - 42) * (x - 42) + (y - 14) * (y - 14) <= 36;

                    if (inWheelL || inWheelR)
                    {
                        tex.SetPixel(x, y, metal);
                    }
                    else if (inBody)
                    {
                        bool edge = x <= 14 || x >= 49 || y <= 18 || y >= 42;
                        tex.SetPixel(x, y, edge ? outline : wood);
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

        private static Texture2D GenerateSnackBowlTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bowl = new Color(0.96f, 0.72f, 0.76f, 1f);
            Color food = new Color(0.76f, 0.50f, 0.24f, 1f);
            Color outline = new Color(0.34f, 0.18f, 0.16f, 1f);
            float cx = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / 22f;
                    float dy = (y - 24f) / 12f;
                    float dist = dx * dx + dy * dy;
                    float dxFood = (x - cx) / 14f;
                    float dyFood = (y - 29f) / 6f;

                    if (dxFood * dxFood + dyFood * dyFood <= 1f)
                    {
                        tex.SetPixel(x, y, food);
                    }
                    else if (dist <= 1f)
                    {
                        tex.SetPixel(x, y, dist > 0.82f ? outline : bowl);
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
