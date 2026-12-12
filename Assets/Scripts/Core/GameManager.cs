using System;
using System.Collections.Generic;
using JellyMine.Grid;
using JellyMine.Market;
using UnityEngine;

namespace JellyMine.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("경제 및 성장")]
        [SerializeField] private long gold;
        [SerializeField] private int pickaxeLevel = 1;

        private readonly Dictionary<JellyType, int> _inventory = new Dictionary<JellyType, int>();
        private readonly Dictionary<DecoType, int> _decoInventory = new Dictionary<DecoType, int>();
        private readonly HashSet<string> _ownedDecoIds = new HashSet<string>();
        private readonly Dictionary<DecoFunctionType, string> _activeFunctionSkins = new Dictionary<DecoFunctionType, string>();
        private readonly List<CatType> _ownedCats = new List<CatType>();
        private readonly HashSet<IslandThemeType> _ownedThemes = new HashSet<IslandThemeType>();
        private readonly HashSet<PanelType> _ownedPanels = new HashSet<PanelType>();

        public long Gold => gold;
        public int PickaxeLevel => Mathf.Max(1, pickaxeLevel);
        public float PickaxeMiningMultiplier => ShopCatalog.GetPickaxeSpeedMultiplier(PickaxeLevel);
        public IReadOnlyList<CatType> OwnedCats => _ownedCats;
        public int OwnedCatCount => _ownedCats.Count;

        public IslandThemeType ActiveTheme { get; private set; } = IslandThemeType.SpringCherry;
        public PanelType LeftPanel { get; private set; } = PanelType.None;
        public PanelType RightPanel { get; private set; } = PanelType.None;

        public event Action<long> OnGoldChanged;
        public event Action<JellyType, int> OnInventoryChanged;
        public event Action<int, long> OnJelliesSold;
        public event Action OnProgressionChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeDefaults();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeDefaults()
        {
            foreach (JellyType type in Enum.GetValues(typeof(JellyType)))
            {
                if (!_inventory.ContainsKey(type))
                {
                    _inventory[type] = 0;
                }
            }

            foreach (DecoType type in Enum.GetValues(typeof(DecoType)))
            {
                if (!_decoInventory.ContainsKey(type))
                {
                    _decoInventory[type] = 0;
                }
            }

            foreach (DecoFunctionType funcType in Enum.GetValues(typeof(DecoFunctionType)))
            {
                if (!_activeFunctionSkins.ContainsKey(funcType))
                {
                    _activeFunctionSkins[funcType] = DecoCatalog.GetDefaultForFunction(funcType).SkinId;
                }
            }

            if (_ownedCats.Count == 0)
            {
                _ownedCats.Add(CatType.Cheese);
            }

            _ownedThemes.Add(IslandThemeType.SpringCherry);
            pickaxeLevel = Mathf.Max(1, pickaxeLevel);
        }

        public int GetJellyCount(JellyType type)
        {
            return _inventory.TryGetValue(type, out int count) ? count : 0;
        }

        public int GetTotalJellyCount()
        {
            int total = 0;
            foreach (KeyValuePair<JellyType, int> pair in _inventory)
            {
                total += pair.Value;
            }

            return total;
        }

        public int GetDecoCount(DecoType type)
        {
            return _decoInventory.TryGetValue(type, out int count) ? count : 0;
        }

        public int GetTotalOwnedDecoCount(DecoType type)
        {
            int inBag = GetDecoCount(type);
            int placed = GridManager.Instance != null ? GridManager.Instance.GetPlacedDecoCount(type) : 0;
            return inBag + placed;
        }

        public bool HasOwnedDeco(DecoType type)
        {
            string defaultSkinId = DecoCatalog.GetDefaultSkinId(type);
            return _ownedDecoIds.Contains(defaultSkinId) || GetTotalOwnedDecoCount(type) >= 1;
        }

        public bool HasOwnedDecoSkin(string skinId)
        {
            return !string.IsNullOrEmpty(skinId) && _ownedDecoIds.Contains(skinId);
        }

        public List<string> GetOwnedDecoIdsCopy()
        {
            return new List<string>(_ownedDecoIds);
        }

        public string GetActiveSkinForFunction(DecoFunctionType funcType)
        {
            InitializeDefaults();
            return _activeFunctionSkins.TryGetValue(funcType, out string skinId) && !string.IsNullOrEmpty(skinId)
                ? skinId
                : DecoCatalog.GetDefaultForFunction(funcType).SkinId;
        }

        public void SetActiveSkinForFunction(DecoFunctionType funcType, string skinId)
        {
            DecoSkinDefinition def = DecoCatalog.GetBySkinId(skinId);
            if (def == null || def.FunctionType != funcType)
            {
                return;
            }

            _activeFunctionSkins[funcType] = def.SkinId;
            OnProgressionChanged?.Invoke();
        }

        public List<ActiveFunctionSkinRecord> GetActiveFunctionSkinRecords()
        {
            InitializeDefaults();
            List<ActiveFunctionSkinRecord> list = new List<ActiveFunctionSkinRecord>();
            foreach (KeyValuePair<DecoFunctionType, string> pair in _activeFunctionSkins)
            {
                list.Add(new ActiveFunctionSkinRecord(pair.Key, pair.Value));
            }

            return list;
        }

        public bool IsThemeOwned(IslandThemeType theme)
        {
            InitializeDefaults();
            return _ownedThemes.Contains(theme);
        }

        public List<IslandThemeType> GetOwnedThemesCopy()
        {
            InitializeDefaults();
            return new List<IslandThemeType>(_ownedThemes);
        }

        public bool IsPanelOwned(PanelType panel)
        {
            if (panel == PanelType.None)
            {
                return true;
            }

            return _ownedPanels.Contains(panel);
        }

        public List<PanelType> GetOwnedPanelsCopy()
        {
            return new List<PanelType>(_ownedPanels);
        }

        public void AddJelly(JellyType type, int amount = 1)
        {
            if (amount <= 0)
            {
                return;
            }

            InitializeDefaults();
            _inventory[type] += amount;
            OnInventoryChanged?.Invoke(type, _inventory[type]);
        }

        public void AddGold(long amount)
        {
            if (amount == 0)
            {
                return;
            }

            gold = Math.Max(0L, gold + amount);
            OnGoldChanged?.Invoke(gold);
        }

        public bool TrySpendGold(long cost)
        {
            if (cost < 0 || gold < cost)
            {
                return false;
            }

            gold -= cost;
            OnGoldChanged?.Invoke(gold);
            return true;
        }

        public bool CanHireMoreCats()
        {
            int maxSlots = GridManager.Instance != null
                ? GridManager.Instance.MaxActiveCats
                : GridManager.MaxActiveCatSlots;
            return _ownedCats.Count < maxSlots;
        }

        public bool TryHireCat(CatType type)
        {
            InitializeDefaults();

            if (!CanHireMoreCats())
            {
                Debug.Log("[상점] 최대 출근 고양이 인원(4마리)에 도달했습니다.");
                return false;
            }

            long cost = ShopCatalog.GetCatCost(type);
            if (!TrySpendGold(cost))
            {
                Debug.Log($"[상점] 골드가 부족합니다. (필요: {cost:N0}골드)");
                return false;
            }

            _ownedCats.Add(type);
            if (GridManager.Instance != null)
            {
                GridManager.Instance.SpawnCat(type);
            }

            Debug.Log($"[상점] '{ShopCatalog.GetCatName(type)}' 채용 완료! (현재 {_ownedCats.Count}/{GridManager.MaxActiveCatSlots}마리)");
            OnProgressionChanged?.Invoke();
            return true;
        }

        // 기능성 데코는 종류별 최대 1개만 보유 및 배치 가능
        public bool TryBuyDeco(DecoType type)
        {
            InitializeDefaults();

            if (HasOwnedDeco(type))
            {
                Debug.Log($"[상점] '{ShopCatalog.GetDecoName(type)}'은(는) 종류별 최대 1개만 보유할 수 있습니다.");
                return false;
            }

            long cost = ShopCatalog.GetDecoCost(type);
            if (!TrySpendGold(cost))
            {
                Debug.Log($"[상점] 골드가 부족합니다. (필요: {cost:N0}골드)");
                return false;
            }

            _decoInventory[type] = 1;
            string skinId = DecoCatalog.GetDefaultSkinId(type);
            _ownedDecoIds.Add(skinId);
            _activeFunctionSkins[DecoCatalog.GetFunctionType(type)] = skinId;
            RegisterCollectionItem(skinId);
            Debug.Log($"[상점] '{ShopCatalog.GetDecoName(type)}' 구매 완료! (영구 보유 버프 적용)");
            OnProgressionChanged?.Invoke();
            return true;
        }

        public bool TryBuyOrEquipTheme(IslandThemeType theme)
        {
            InitializeDefaults();

            if (!_ownedThemes.Contains(theme))
            {
                long cost = ShopCatalog.GetThemeCost(theme);
                if (!TrySpendGold(cost))
                {
                    Debug.Log($"[상점] 섬 테마 구매 골드가 부족합니다. (필요: {cost:N0}골드)");
                    return false;
                }

                _ownedThemes.Add(theme);
                if (theme != IslandThemeType.SpringCherry)
                {
                    RegisterCollectionItem(DecoCatalog.GetThemeCollectionId(theme));
                }
                Debug.Log($"[상점] '{ShopCatalog.GetThemeName(theme)}' 섬 테마를 구매했습니다!");
            }

            ActiveTheme = theme;
            if (IslandThemeManager.Instance != null)
            {
                IslandThemeManager.Instance.ApplyTheme(ActiveTheme);
            }

            Debug.Log($"[섬테마] '{ShopCatalog.GetThemeName(ActiveTheme)}' 테마로 교체했습니다.");
            OnProgressionChanged?.Invoke();
            return true;
        }

        public bool TryBuyPanel(PanelType panel)
        {
            if (panel == PanelType.None)
            {
                return false;
            }

            if (_ownedPanels.Contains(panel))
            {
                Debug.Log($"[상점] '{ShopCatalog.GetPanelName(panel)}' 패널을 이미 보유 중입니다.");
                return false;
            }

            long cost = ShopCatalog.GetPanelCost(panel);
            if (!TrySpendGold(cost))
            {
                Debug.Log($"[상점] 패널 구매 골드가 부족합니다. (필요: {cost:N0}골드)");
                return false;
            }

            _ownedPanels.Add(panel);
            RegisterCollectionItem(DecoCatalog.GetPanelCollectionId(panel));
            Debug.Log($"[상점] '{ShopCatalog.GetPanelName(panel)}' 패널 구매 완료! (영구 보유 버프 적용)");
            OnProgressionChanged?.Invoke();
            return true;
        }

        private static void RegisterCollectionItem(string itemId)
        {
            if (CollectionBuffManager.Instance != null)
            {
                CollectionBuffManager.Instance.RegisterOwnedItem(itemId);
            }
        }

        public bool ToggleLeftPanel(PanelType panel)
        {
            if (panel != PanelType.None && !_ownedPanels.Contains(panel))
            {
                return false;
            }

            LeftPanel = LeftPanel == panel ? PanelType.None : panel;
            ApplyPanelsVisual();
            Debug.Log(LeftPanel == PanelType.None
                ? "[패널] 좌측(북서) 패널을 해제했습니다."
                : $"[패널] 좌측(북서) 슬롯에 '{ShopCatalog.GetPanelName(LeftPanel)}' 장착!");
            OnProgressionChanged?.Invoke();
            return true;
        }

        public bool ToggleRightPanel(PanelType panel)
        {
            if (panel != PanelType.None && !_ownedPanels.Contains(panel))
            {
                return false;
            }

            RightPanel = RightPanel == panel ? PanelType.None : panel;
            ApplyPanelsVisual();
            Debug.Log(RightPanel == PanelType.None
                ? "[패널] 우측(북동) 패널을 해제했습니다."
                : $"[패널] 우측(북동) 슬롯에 '{ShopCatalog.GetPanelName(RightPanel)}' 장착!");
            OnProgressionChanged?.Invoke();
            return true;
        }

        private void ApplyPanelsVisual()
        {
            if (PanelDecorController.Instance != null)
            {
                PanelDecorController.Instance.ApplyPanels(LeftPanel, RightPanel);
            }
        }

        public bool TryUpgradePickaxe()
        {
            InitializeDefaults();

            long cost = ShopCatalog.GetPickaxeUpgradeCost(PickaxeLevel);
            if (!TrySpendGold(cost))
            {
                Debug.Log($"[상점] 곡괭이 강화 골드가 부족합니다. (필요: {cost:N0}골드)");
                return false;
            }

            pickaxeLevel = PickaxeLevel + 1;
            Debug.Log($"[상점] 곡괭이 Lv.{pickaxeLevel} 강화 완료! (채굴 속도 x{PickaxeMiningMultiplier:F2})");
            OnProgressionChanged?.Invoke();
            return true;
        }

        public bool TryConsumeDecoFromInventory(DecoType type)
        {
            InitializeDefaults();
            if (_decoInventory[type] <= 0)
            {
                return false;
            }

            _decoInventory[type] -= 1;
            OnProgressionChanged?.Invoke();
            return true;
        }

        public void ReturnDecoToInventory(DecoType type)
        {
            InitializeDefaults();
            // 종류별 최대 1개 제한 유지
            int placed = GridManager.Instance != null ? GridManager.Instance.GetPlacedDecoCount(type) : 0;
            _decoInventory[type] = Mathf.Clamp(_decoInventory[type] + 1, 0, Mathf.Max(0, 1 - placed));
            OnProgressionChanged?.Invoke();
        }

        public long CalculateTotalInventoryValue()
        {
            InitializeDefaults();
            long totalValue = 0;
            MarketManager market = MarketManager.Instance;

            foreach (KeyValuePair<JellyType, int> pair in _inventory)
            {
                if (pair.Value <= 0)
                {
                    continue;
                }

                int unitPrice = market != null
                    ? market.GetCurrentUnitPrice(pair.Key)
                    : JellyMetadata.GetBasePrice(pair.Key);

                totalValue += (long)pair.Value * unitPrice;
            }

            return totalValue;
        }

        public long SellJelly(JellyType type)
        {
            InitializeDefaults();

            int count = _inventory[type];
            if (count <= 0)
            {
                Debug.Log($"[게임매니저] 판매할 {JellyMetadata.GetDisplayName(type)} 젤리가 없습니다.");
                return 0;
            }

            MarketManager market = MarketManager.Instance;
            int unitPrice = market != null
                ? market.GetCurrentUnitPrice(type)
                : JellyMetadata.GetBasePrice(type);

            long earned = (long)count * unitPrice;
            _inventory[type] = 0;
            OnInventoryChanged?.Invoke(type, 0);

            AddGold(earned);
            OnJelliesSold?.Invoke(count, earned);
            Debug.Log($"[게임매니저] {JellyMetadata.GetDisplayName(type)} 젤리 {count}개를 판매해 {earned:N0}골드를 얻었습니다.");
            return earned;
        }

        public long SellAllJellies()
        {
            InitializeDefaults();

            int totalSoldCount = 0;
            long totalEarned = 0;
            MarketManager market = MarketManager.Instance;

            JellyType[] allTypes = (JellyType[])Enum.GetValues(typeof(JellyType));
            for (int i = 0; i < allTypes.Length; i++)
            {
                JellyType type = allTypes[i];
                int count = _inventory[type];
                if (count <= 0)
                {
                    continue;
                }

                int unitPrice = market != null
                    ? market.GetCurrentUnitPrice(type)
                    : JellyMetadata.GetBasePrice(type);

                totalSoldCount += count;
                totalEarned += (long)count * unitPrice;
                _inventory[type] = 0;
                OnInventoryChanged?.Invoke(type, 0);
            }

            if (totalSoldCount > 0)
            {
                AddGold(totalEarned);
                OnJelliesSold?.Invoke(totalSoldCount, totalEarned);
                Debug.Log($"[게임매니저] 젤리 {totalSoldCount}개를 판매해 {totalEarned:N0}골드를 얻었습니다.");
            }
            else
            {
                Debug.Log("[게임매니저] 판매할 젤리가 없습니다.");
            }

            return totalEarned;
        }

        public void LoadState(
            long savedGold,
            int strawberry,
            int lemon,
            int grape,
            int golden,
            int savedPickaxeLevel = 1,
            List<CatType> savedOwnedCats = null,
            int savedPuddingCount = 0,
            int savedCatnipCount = 0,
            int savedSnackBowlCount = 0,
            List<IslandThemeType> savedOwnedThemes = null,
            IslandThemeType savedActiveTheme = IslandThemeType.SpringCherry,
            List<PanelType> savedOwnedPanels = null,
            PanelType savedLeftPanel = PanelType.None,
            PanelType savedRightPanel = PanelType.None,
            List<string> savedOwnedDecoIds = null,
            List<ActiveFunctionSkinRecord> savedActiveSkins = null,
            List<string> savedCollectionIds = null)
        {
            InitializeDefaults();

            gold = Math.Max(0L, savedGold);
            _inventory[JellyType.Strawberry] = Math.Max(0, strawberry);
            _inventory[JellyType.Lemon] = Math.Max(0, lemon);
            _inventory[JellyType.Grape] = Math.Max(0, grape);
            _inventory[JellyType.Golden] = Math.Max(0, golden);

            pickaxeLevel = Mathf.Max(1, savedPickaxeLevel);
            _decoInventory[DecoType.PuddingTrampoline] = Mathf.Clamp(savedPuddingCount, 0, 1);
            _decoInventory[DecoType.CatnipCushion] = Mathf.Clamp(savedCatnipCount, 0, 1);
            _decoInventory[DecoType.SnackBowl] = Mathf.Clamp(savedSnackBowlCount, 0, 1);

            _ownedDecoIds.Clear();
            if (savedOwnedDecoIds != null)
            {
                for (int i = 0; i < savedOwnedDecoIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(savedOwnedDecoIds[i]))
                    {
                        _ownedDecoIds.Add(savedOwnedDecoIds[i]);
                    }
                }
            }

            if (_decoInventory[DecoType.PuddingTrampoline] > 0) _ownedDecoIds.Add(DecoCatalog.SkinIdPuddingTrampoline);
            if (_decoInventory[DecoType.CatnipCushion] > 0) _ownedDecoIds.Add(DecoCatalog.SkinIdCatnipCushion);
            if (_decoInventory[DecoType.SnackBowl] > 0) _ownedDecoIds.Add(DecoCatalog.SkinIdSnackBowl);

            foreach (DecoFunctionType funcType in Enum.GetValues(typeof(DecoFunctionType)))
            {
                _activeFunctionSkins[funcType] = DecoCatalog.GetDefaultForFunction(funcType).SkinId;
            }

            if (savedActiveSkins != null)
            {
                for (int i = 0; i < savedActiveSkins.Count; i++)
                {
                    ActiveFunctionSkinRecord rec = savedActiveSkins[i];
                    if (DecoCatalog.GetBySkinId(rec.skinId) != null)
                    {
                        _activeFunctionSkins[rec.functionType] = rec.skinId;
                    }
                }
            }

            _ownedCats.Clear();
            if (savedOwnedCats != null && savedOwnedCats.Count > 0)
            {
                int limit = GridManager.MaxActiveCatSlots;
                for (int i = 0; i < savedOwnedCats.Count && i < limit; i++)
                {
                    _ownedCats.Add(savedOwnedCats[i]);
                }
            }
            else
            {
                _ownedCats.Add(CatType.Cheese);
            }

            _ownedThemes.Clear();
            _ownedThemes.Add(IslandThemeType.SpringCherry);
            if (savedOwnedThemes != null)
            {
                for (int i = 0; i < savedOwnedThemes.Count; i++)
                {
                    _ownedThemes.Add(savedOwnedThemes[i]);
                }
            }

            ActiveTheme = _ownedThemes.Contains(savedActiveTheme) ? savedActiveTheme : IslandThemeType.SpringCherry;

            _ownedPanels.Clear();
            if (savedOwnedPanels != null)
            {
                for (int i = 0; i < savedOwnedPanels.Count; i++)
                {
                    if (savedOwnedPanels[i] != PanelType.None)
                    {
                        _ownedPanels.Add(savedOwnedPanels[i]);
                    }
                }
            }

            LeftPanel = savedLeftPanel != PanelType.None && _ownedPanels.Contains(savedLeftPanel)
                ? savedLeftPanel
                : PanelType.None;
            RightPanel = savedRightPanel != PanelType.None && _ownedPanels.Contains(savedRightPanel)
                ? savedRightPanel
                : PanelType.None;

            if (IslandThemeManager.Instance != null)
            {
                IslandThemeManager.Instance.ApplyTheme(ActiveTheme);
            }

            ApplyPanelsVisual();
            RebuildCollectionBuffs(savedCollectionIds);

            OnGoldChanged?.Invoke(gold);
            OnInventoryChanged?.Invoke(JellyType.Strawberry, _inventory[JellyType.Strawberry]);
            OnInventoryChanged?.Invoke(JellyType.Lemon, _inventory[JellyType.Lemon]);
            OnInventoryChanged?.Invoke(JellyType.Grape, _inventory[JellyType.Grape]);
            OnInventoryChanged?.Invoke(JellyType.Golden, _inventory[JellyType.Golden]);
            OnProgressionChanged?.Invoke();
        }

        public void ClampDecoInventoryAfterRestore()
        {
            if (GridManager.Instance == null)
            {
                return;
            }

            List<PlacedDecoRecord> placedRecords = GridManager.Instance.GetPlacedDecoRecords();
            for (int i = 0; i < placedRecords.Count; i++)
            {
                string skinId = DecoCatalog.ResolveSkinId(placedRecords[i].skinId, placedRecords[i].decoType);
                _ownedDecoIds.Add(skinId);
            }

            DecoType[] types = ShopCatalog.AllDecoTypes;
            for (int i = 0; i < types.Length; i++)
            {
                DecoType type = types[i];
                int placed = GridManager.Instance.GetPlacedDecoCount(type);
                _decoInventory[type] = Mathf.Clamp(_decoInventory[type], 0, Mathf.Max(0, 1 - placed));
            }

            RebuildCollectionBuffs(null);
            OnProgressionChanged?.Invoke();
        }

        private void RebuildCollectionBuffs(List<string> extraSavedIds)
        {
            if (CollectionBuffManager.Instance == null)
            {
                return;
            }

            HashSet<string> merged = new HashSet<string>();
            if (extraSavedIds != null)
            {
                for (int i = 0; i < extraSavedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(extraSavedIds[i]))
                    {
                        merged.Add(extraSavedIds[i]);
                    }
                }
            }

            foreach (string decoId in _ownedDecoIds)
            {
                merged.Add(decoId);
            }

            foreach (IslandThemeType theme in _ownedThemes)
            {
                if (theme != IslandThemeType.SpringCherry)
                {
                    merged.Add(DecoCatalog.GetThemeCollectionId(theme));
                }
            }

            foreach (PanelType panel in _ownedPanels)
            {
                if (panel != PanelType.None)
                {
                    merged.Add(DecoCatalog.GetPanelCollectionId(panel));
                }
            }

            CollectionBuffManager.Instance.LoadOwnedItems(merged);
        }

        public void ResetState()
        {
            if (CollectionBuffManager.Instance != null)
            {
                CollectionBuffManager.Instance.ResetCollection();
            }

            LoadState(
                0L,
                0,
                0,
                0,
                0,
                1,
                new List<CatType> { CatType.Cheese },
                0,
                0,
                0,
                new List<IslandThemeType> { IslandThemeType.SpringCherry },
                IslandThemeType.SpringCherry,
                new List<PanelType>(),
                PanelType.None,
                PanelType.None,
                new List<string>(),
                new List<ActiveFunctionSkinRecord>(),
                new List<string>());
        }
    }
}
