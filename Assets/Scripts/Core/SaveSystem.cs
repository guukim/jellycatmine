using System;
using System.Collections.Generic;
using System.IO;
using JellyMine.Grid;
using JellyMine.Market;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JellyMine.Core
{
    [Serializable]
    public class JellyMineSaveData
    {
        public long gold;
        public int strawberryCount;
        public int lemonCount;
        public int grapeCount;
        public int goldenCount;

        public string lastMarketRefreshHour;
        public float strawberryMultiplier = 1.0f;
        public float lemonMultiplier = 1.0f;
        public float grapeMultiplier = 1.0f;

        public List<float> strawberryHistory = new List<float>();
        public List<float> lemonHistory = new List<float>();
        public List<float> grapeHistory = new List<float>();

        // 성장 및 데코
        public List<int> ownedCats = new List<int>();
        public int pickaxeLevel = 1;
        public int puddingTrampolineInventory;
        public int catnipCushionInventory;
        public int snackBowlInventory;
        public List<PlacedDecoRecord> placedDecos = new List<PlacedDecoRecord>();

        // 섬 테마 및 좌·우 패널
        public List<int> ownedThemes = new List<int>();
        public int activeTheme;
        public List<int> ownedPanels = new List<int>();
        public int leftPanel;
        public int rightPanel;

        // 보유 효과 도감 & 기능별 활성 스킨
        public List<string> ownedDecoIds = new List<string>();
        public List<string> ownedCollectionIds = new List<string>();
        public List<ActiveFunctionSkinRecord> activeFunctionSkins = new List<ActiveFunctionSkinRecord>();
    }

    [DefaultExecutionOrder(-50)]
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        public const string SaveFileName = "jellymine_save.json";

        [Header("연결 참조")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private MarketManager marketManager;
        [SerializeField] private GridManager gridManager;

        private bool _isResetting;
        private bool _isLoading;

        public static string GetDefaultSaveFilePath()
        {
            return Path.Combine(Application.persistentDataPath, SaveFileName);
        }

        public string SaveFilePath => GetDefaultSaveFilePath();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            ResolveManagers();
            LoadGame();
            SubscribeAutoSaveEvents();
        }

        private void Update()
        {
            if (WasF4Pressed())
            {
                ResetSaveAndGame();
            }
        }

        private void OnApplicationQuit()
        {
            if (!_isResetting)
            {
                SaveGame();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeAutoSaveEvents();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ResolveManagers()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            if (marketManager == null)
            {
                marketManager = MarketManager.Instance;
            }

            if (gridManager == null)
            {
                gridManager = GridManager.Instance;
            }
        }

        private void SubscribeAutoSaveEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnJelliesSold += HandleJelliesSold;
                gameManager.OnProgressionChanged += HandleProgressionChanged;
            }

            if (marketManager != null)
            {
                marketManager.OnMarketRefreshed += HandleMarketRefreshed;
            }
        }

        private void UnsubscribeAutoSaveEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnJelliesSold -= HandleJelliesSold;
                gameManager.OnProgressionChanged -= HandleProgressionChanged;
            }

            if (marketManager != null)
            {
                marketManager.OnMarketRefreshed -= HandleMarketRefreshed;
            }
        }

        private void HandleJelliesSold(int _, long __)
        {
            SaveGame();
        }

        private void HandleMarketRefreshed()
        {
            SaveGame();
        }

        private void HandleProgressionChanged()
        {
            if (!_isLoading && !_isResetting)
            {
                SaveGame();
            }
        }

        public void SaveGame()
        {
            ResolveManagers();
            if (gameManager == null || marketManager == null)
            {
                return;
            }

            try
            {
                List<int> ownedCatInts = new List<int>();
                IReadOnlyList<CatType> ownedCats = gameManager.OwnedCats;
                for (int i = 0; i < ownedCats.Count; i++)
                {
                    ownedCatInts.Add((int)ownedCats[i]);
                }

                List<int> ownedThemeInts = new List<int>();
                List<IslandThemeType> themes = gameManager.GetOwnedThemesCopy();
                for (int i = 0; i < themes.Count; i++)
                {
                    ownedThemeInts.Add((int)themes[i]);
                }

                List<int> ownedPanelInts = new List<int>();
                List<PanelType> panels = gameManager.GetOwnedPanelsCopy();
                for (int i = 0; i < panels.Count; i++)
                {
                    ownedPanelInts.Add((int)panels[i]);
                }

                List<PlacedDecoRecord> placedDecos = gridManager != null
                    ? gridManager.GetPlacedDecoRecords()
                    : new List<PlacedDecoRecord>();

                List<string> ownedCollectionIds = CollectionBuffManager.Instance != null
                    ? CollectionBuffManager.Instance.GetOwnedItemIdsCopy()
                    : new List<string>();

                JellyMineSaveData data = new JellyMineSaveData
                {
                    gold = gameManager.Gold,
                    strawberryCount = gameManager.GetJellyCount(JellyType.Strawberry),
                    lemonCount = gameManager.GetJellyCount(JellyType.Lemon),
                    grapeCount = gameManager.GetJellyCount(JellyType.Grape),
                    goldenCount = gameManager.GetJellyCount(JellyType.Golden),
                    lastMarketRefreshHour = marketManager.LastRefreshHourKey,
                    strawberryMultiplier = marketManager.GetMultiplier(JellyType.Strawberry),
                    lemonMultiplier = marketManager.GetMultiplier(JellyType.Lemon),
                    grapeMultiplier = marketManager.GetMultiplier(JellyType.Grape),
                    strawberryHistory = marketManager.GetHistoryCopy(JellyType.Strawberry),
                    lemonHistory = marketManager.GetHistoryCopy(JellyType.Lemon),
                    grapeHistory = marketManager.GetHistoryCopy(JellyType.Grape),
                    ownedCats = ownedCatInts,
                    pickaxeLevel = gameManager.PickaxeLevel,
                    puddingTrampolineInventory = gameManager.GetDecoCount(DecoType.PuddingTrampoline),
                    catnipCushionInventory = gameManager.GetDecoCount(DecoType.CatnipCushion),
                    snackBowlInventory = gameManager.GetDecoCount(DecoType.SnackBowl),
                    placedDecos = placedDecos,
                    ownedThemes = ownedThemeInts,
                    activeTheme = (int)gameManager.ActiveTheme,
                    ownedPanels = ownedPanelInts,
                    leftPanel = (int)gameManager.LeftPanel,
                    rightPanel = (int)gameManager.RightPanel,
                    ownedDecoIds = gameManager.GetOwnedDecoIdsCopy(),
                    ownedCollectionIds = ownedCollectionIds,
                    activeFunctionSkins = gameManager.GetActiveFunctionSkinRecords()
                };

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SaveFilePath, json);
                Debug.Log(
                    $"[저장시스템] 저장 완료 (고양이 {ownedCatInts.Count}마리, 곡괭이 Lv.{data.pickaxeLevel}, " +
                    $"보유버프 {ownedCollectionIds.Count}종, 테마 {gameManager.ActiveTheme}, 패널 좌:{gameManager.LeftPanel}/우:{gameManager.RightPanel})");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[저장시스템] 저장 중 오류가 발생했습니다: {ex.Message}");
            }
        }

        public bool LoadGame()
        {
            ResolveManagers();
            if (!File.Exists(SaveFilePath))
            {
                Debug.Log($"[저장시스템] 저장 파일이 없어 새 게임으로 시작합니다. ({SaveFilePath})");
                if (gridManager != null && gameManager != null)
                {
                    gridManager.SyncCatsWithOwnedList(gameManager.OwnedCats);
                }
                return false;
            }

            _isLoading = true;
            try
            {
                string json = File.ReadAllText(SaveFilePath);
                JellyMineSaveData data = JsonUtility.FromJson<JellyMineSaveData>(json);
                if (data == null)
                {
                    Debug.LogWarning("[저장시스템] 저장 파일이 비어 있어 새 게임으로 시작합니다.");
                    return false;
                }

                List<CatType> loadedCats = new List<CatType>();
                if (data.ownedCats != null && data.ownedCats.Count > 0)
                {
                    for (int i = 0; i < data.ownedCats.Count; i++)
                    {
                        int raw = data.ownedCats[i];
                        if (Enum.IsDefined(typeof(CatType), raw))
                        {
                            loadedCats.Add((CatType)raw);
                        }
                    }
                }

                if (loadedCats.Count == 0)
                {
                    loadedCats.Add(CatType.Cheese);
                }

                List<IslandThemeType> loadedThemes = new List<IslandThemeType>();
                if (data.ownedThemes != null)
                {
                    for (int i = 0; i < data.ownedThemes.Count; i++)
                    {
                        if (Enum.IsDefined(typeof(IslandThemeType), data.ownedThemes[i]))
                        {
                            loadedThemes.Add((IslandThemeType)data.ownedThemes[i]);
                        }
                    }
                }

                IslandThemeType activeTheme = Enum.IsDefined(typeof(IslandThemeType), data.activeTheme)
                    ? (IslandThemeType)data.activeTheme
                    : IslandThemeType.SpringCherry;

                List<PanelType> loadedPanels = new List<PanelType>();
                if (data.ownedPanels != null)
                {
                    for (int i = 0; i < data.ownedPanels.Count; i++)
                    {
                        if (Enum.IsDefined(typeof(PanelType), data.ownedPanels[i]))
                        {
                            loadedPanels.Add((PanelType)data.ownedPanels[i]);
                        }
                    }
                }

                PanelType leftPanel = Enum.IsDefined(typeof(PanelType), data.leftPanel)
                    ? (PanelType)data.leftPanel
                    : PanelType.None;
                PanelType rightPanel = Enum.IsDefined(typeof(PanelType), data.rightPanel)
                    ? (PanelType)data.rightPanel
                    : PanelType.None;

                int safePickaxe = Mathf.Max(1, data.pickaxeLevel);

                if (gameManager != null)
                {
                    gameManager.LoadState(
                        data.gold,
                        data.strawberryCount,
                        data.lemonCount,
                        data.grapeCount,
                        data.goldenCount,
                        safePickaxe,
                        loadedCats,
                        data.puddingTrampolineInventory,
                        data.catnipCushionInventory,
                        data.snackBowlInventory,
                        loadedThemes,
                        activeTheme,
                        loadedPanels,
                        leftPanel,
                        rightPanel,
                        data.ownedDecoIds,
                        data.activeFunctionSkins,
                        data.ownedCollectionIds);
                }

                if (marketManager != null)
                {
                    marketManager.LoadMarketState(
                        data.lastMarketRefreshHour,
                        data.strawberryMultiplier,
                        data.lemonMultiplier,
                        data.grapeMultiplier,
                        data.strawberryHistory,
                        data.lemonHistory,
                        data.grapeHistory);
                }

                if (gridManager != null)
                {
                    gridManager.RestorePlacedDecos(data.placedDecos);
                    gridManager.SyncCatsWithOwnedList(loadedCats);
                }

                if (gameManager != null)
                {
                    gameManager.ClampDecoInventoryAfterRestore();
                }

                Debug.Log(
                    $"[저장시스템] 저장 데이터 불러오기 완료! " +
                    $"(골드: {data.gold:N0}, 고양이: {loadedCats.Count}마리, 테마: {activeTheme}, " +
                    $"패널 좌:{leftPanel}/우:{rightPanel}, 보유버프: {(CollectionBuffManager.Instance != null ? CollectionBuffManager.Instance.OwnedItemCount : 0)}종)");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[저장시스템] 불러오기 중 오류가 발생했습니다: {ex.Message}");
                return false;
            }
            finally
            {
                _isLoading = false;
            }
        }

        public void ResetSaveAndGame()
        {
            _isResetting = true;
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }

                ResolveManagers();
                if (PlacementController.Instance != null)
                {
                    PlacementController.Instance.SetPlacementMode(false);
                }

                if (gridManager != null)
                {
                    gridManager.ClearAllDecos();
                }

                if (CollectionBuffManager.Instance != null)
                {
                    CollectionBuffManager.Instance.ResetCollection();
                }

                if (gameManager != null)
                {
                    gameManager.ResetState();
                }

                if (IslandThemeManager.Instance != null)
                {
                    IslandThemeManager.Instance.ApplyTheme(IslandThemeType.SpringCherry);
                }

                if (PanelDecorController.Instance != null)
                {
                    PanelDecorController.Instance.ApplyPanels(PanelType.None, PanelType.None);
                }

                if (marketManager != null)
                {
                    marketManager.ResetMarketState();
                }

                if (gridManager != null && gameManager != null)
                {
                    gridManager.SyncCatsWithOwnedList(gameManager.OwnedCats);
                }

                Debug.Log("[저장시스템] [F4] 저장 파일 삭제 및 모든 상태(골드·젤리·고양이·데코·보유버프·테마·패널) 완전 초기화 완료!");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[저장시스템] 초기화 중 오류가 발생했습니다: {ex.Message}");
            }
            finally
            {
                _isResetting = false;
            }
        }

        private static bool WasF4Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F4);
#else
            return false;
#endif
        }
    }
}
