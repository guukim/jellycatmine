using System;
using JellyMine.Core;
using JellyMine.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace JellyMine.UI
{
    public class ShopPopupUI : MonoBehaviour
    {
        public enum ShopTab
        {
            Cats = 0,
            Decos = 1,
            Pickaxe = 2
        }

        [Serializable]
        public class CatShopRow
        {
            public CatType catType;
            public Text titleText;
            public Text descText;
            public Button buyButton;
            public Text buyButtonText;
        }

        [Serializable]
        public class DecoShopRow
        {
            public DecoType decoType;
            public Text titleText;
            public Text descText;
            public Button buyButton;
            public Text buyButtonText;
        }

        [Header("연결 참조")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject popupPanel;
        [SerializeField] private Text goldHeaderText;
        [SerializeField] private Button closeButton;

        [Header("탭 버튼 및 패널")]
        [SerializeField] private Button catsTabButton;
        [SerializeField] private Image catsTabButtonImage;
        [SerializeField] private Button decosTabButton;
        [SerializeField] private Image decosTabButtonImage;
        [SerializeField] private Button pickaxeTabButton;
        [SerializeField] private Image pickaxeTabButtonImage;
        [SerializeField] private GameObject catsTabPanel;
        [SerializeField] private GameObject decosTabPanel;
        [SerializeField] private GameObject pickaxeTabPanel;

        [Header("탭 1: 고양이 채용")]
        [SerializeField] private Text catSlotCountText;
        [SerializeField] private CatShopRow[] catRows;

        [Header("탭 2: 기능성 데코")]
        [SerializeField] private DecoShopRow[] decoRows;

        [Header("탭 3: 곡괭이 강화")]
        [SerializeField] private Text pickaxeLevelText;
        [SerializeField] private Text pickaxeBonusText;
        [SerializeField] private Button pickaxeUpgradeButton;
        [SerializeField] private Text pickaxeUpgradeButtonText;

        [Header("색상 스타일")]
        [SerializeField] private Color activeTabColor = new Color(0.90f, 0.62f, 0.22f, 1f);
        [SerializeField] private Color inactiveTabColor = new Color(0.24f, 0.23f, 0.34f, 1f);

        private ShopTab _currentTab = ShopTab.Cats;
        private Font _runtimeOsFont;

        public bool IsOpen => popupPanel != null && popupPanel.activeSelf;

        private void Awake()
        {
            ApplyRuntimeOsFont();

            if (popupPanel != null)
            {
                popupPanel.SetActive(false);
            }
        }

        private void Start()
        {
            ResolveReferences();
            BindButtons();
            SubscribeEvents();
            SelectTab(ShopTab.Cats);
            RefreshUI();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
            }

            if (catsTabButton != null)
            {
                catsTabButton.onClick.RemoveAllListeners();
            }

            if (decosTabButton != null)
            {
                decosTabButton.onClick.RemoveAllListeners();
            }

            if (pickaxeTabButton != null)
            {
                pickaxeTabButton.onClick.RemoveAllListeners();
            }

            if (pickaxeUpgradeButton != null)
            {
                pickaxeUpgradeButton.onClick.RemoveAllListeners();
            }

            if (catRows != null)
            {
                for (int i = 0; i < catRows.Length; i++)
                {
                    catRows[i]?.buyButton?.onClick.RemoveAllListeners();
                }
            }

            if (decoRows != null)
            {
                for (int i = 0; i < decoRows.Length; i++)
                {
                    decoRows[i]?.buyButton?.onClick.RemoveAllListeners();
                }
            }
        }

        private void ApplyRuntimeOsFont()
        {
            if (popupPanel == null)
            {
                return;
            }

            _runtimeOsFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "NanumGothic", "Segoe UI", "Arial" },
                13);

            if (_runtimeOsFont == null)
            {
                return;
            }

            Text[] texts = popupPanel.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                {
                    texts[i].font = _runtimeOsFont;
                }
            }
        }

        private void ResolveReferences()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }
        }

        private void BindButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            if (catsTabButton != null)
            {
                catsTabButton.onClick.RemoveAllListeners();
                catsTabButton.onClick.AddListener(() => SelectTab(ShopTab.Cats));
            }

            if (decosTabButton != null)
            {
                decosTabButton.onClick.RemoveAllListeners();
                decosTabButton.onClick.AddListener(() => SelectTab(ShopTab.Decos));
            }

            if (pickaxeTabButton != null)
            {
                pickaxeTabButton.onClick.RemoveAllListeners();
                pickaxeTabButton.onClick.AddListener(() => SelectTab(ShopTab.Pickaxe));
            }

            if (catRows != null)
            {
                for (int i = 0; i < catRows.Length; i++)
                {
                    CatShopRow row = catRows[i];
                    if (row?.buyButton == null)
                    {
                        continue;
                    }

                    CatType captured = row.catType;
                    row.buyButton.onClick.RemoveAllListeners();
                    row.buyButton.onClick.AddListener(() => HandleHireCatClicked(captured));
                }
            }

            if (decoRows != null)
            {
                for (int i = 0; i < decoRows.Length; i++)
                {
                    DecoShopRow row = decoRows[i];
                    if (row?.buyButton == null)
                    {
                        continue;
                    }

                    DecoType captured = row.decoType;
                    row.buyButton.onClick.RemoveAllListeners();
                    row.buyButton.onClick.AddListener(() => HandleBuyDecoClicked(captured));
                }
            }

            if (pickaxeUpgradeButton != null)
            {
                pickaxeUpgradeButton.onClick.RemoveAllListeners();
                pickaxeUpgradeButton.onClick.AddListener(HandleUpgradePickaxeClicked);
            }
        }

        private void SubscribeEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnGoldChanged += HandleGoldChanged;
                gameManager.OnProgressionChanged += RefreshUI;
            }
        }

        private void UnsubscribeEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnGoldChanged -= HandleGoldChanged;
                gameManager.OnProgressionChanged -= RefreshUI;
            }
        }

        public void Open()
        {
            if (popupPanel == null)
            {
                return;
            }

            MarketPopupUI marketPopup = FindFirstObjectByType<MarketPopupUI>(FindObjectsInactive.Include);
            if (marketPopup != null)
            {
                marketPopup.Close();
            }

            if (PlacementController.Instance != null && PlacementController.Instance.IsPlacementMode)
            {
                PlacementController.Instance.SetPlacementMode(false);
            }

            popupPanel.SetActive(true);
            RefreshUI();
        }

        public void Close()
        {
            if (popupPanel != null)
            {
                popupPanel.SetActive(false);
            }
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void SelectTab(ShopTab tab)
        {
            _currentTab = tab;

            if (catsTabPanel != null)
            {
                catsTabPanel.SetActive(tab == ShopTab.Cats);
            }

            if (decosTabPanel != null)
            {
                decosTabPanel.SetActive(tab == ShopTab.Decos);
            }

            if (pickaxeTabPanel != null)
            {
                pickaxeTabPanel.SetActive(tab == ShopTab.Pickaxe);
            }

            if (catsTabButtonImage != null)
            {
                catsTabButtonImage.color = tab == ShopTab.Cats ? activeTabColor : inactiveTabColor;
            }

            if (decosTabButtonImage != null)
            {
                decosTabButtonImage.color = tab == ShopTab.Decos ? activeTabColor : inactiveTabColor;
            }

            if (pickaxeTabButtonImage != null)
            {
                pickaxeTabButtonImage.color = tab == ShopTab.Pickaxe ? activeTabColor : inactiveTabColor;
            }

            RefreshUI();
        }

        private void HandleGoldChanged(long _)
        {
            RefreshUI();
        }

        private void HandleHireCatClicked(CatType type)
        {
            ResolveReferences();
            if (gameManager != null && gameManager.TryHireCat(type))
            {
                RefreshUI();
            }
        }

        private void HandleBuyDecoClicked(DecoType type)
        {
            ResolveReferences();
            if (gameManager != null && gameManager.TryBuyDeco(type))
            {
                RefreshUI();
            }
        }

        private void HandleUpgradePickaxeClicked()
        {
            ResolveReferences();
            if (gameManager != null && gameManager.TryUpgradePickaxe())
            {
                RefreshUI();
            }
        }

        public void RefreshUI()
        {
            ResolveReferences();

            long gold = gameManager != null ? gameManager.Gold : 0L;
            if (goldHeaderText != null)
            {
                goldHeaderText.text = $"보유 {gold:N0}G";
            }

            RefreshCatsTab(gold);
            RefreshDecosTab(gold);
            RefreshPickaxeTab(gold);
        }

        private void RefreshCatsTab(long gold)
        {
            int currentCount = gameManager != null ? gameManager.OwnedCatCount : 1;
            int maxSlots = GridManager.Instance != null
                ? GridManager.Instance.MaxActiveCats
                : GridManager.MaxActiveCatSlots;
            bool isFull = currentCount >= maxSlots;

            if (catSlotCountText != null)
            {
                catSlotCountText.text = isFull
                    ? $"출근 고양이: {currentCount} / {maxSlots}마리 (최대 인원 도달)"
                    : $"출근 고양이: {currentCount} / {maxSlots}마리";
            }

            if (catRows == null)
            {
                return;
            }

            for (int i = 0; i < catRows.Length; i++)
            {
                CatShopRow row = catRows[i];
                if (row == null)
                {
                    continue;
                }

                long cost = ShopCatalog.GetCatCost(row.catType);
                if (row.titleText != null)
                {
                    row.titleText.text = $"{ShopCatalog.GetCatName(row.catType)}  <color=#FFD866>{cost:N0}G</color>";
                }

                if (row.descText != null)
                {
                    row.descText.text = ShopCatalog.GetCatDescription(row.catType);
                }

                if (row.buyButton != null)
                {
                    row.buyButton.interactable = !isFull && gold >= cost;
                }

                if (row.buyButtonText != null)
                {
                    row.buyButtonText.text = isFull ? "최대 인원" : "채용";
                }
            }
        }

        private void RefreshDecosTab(long gold)
        {
            if (decoRows == null)
            {
                return;
            }

            for (int i = 0; i < decoRows.Length; i++)
            {
                DecoShopRow row = decoRows[i];
                if (row == null)
                {
                    continue;
                }

                long cost = ShopCatalog.GetDecoCost(row.decoType);
                int owned = gameManager != null ? gameManager.GetDecoCount(row.decoType) : 0;

                if (row.titleText != null)
                {
                    row.titleText.text = $"{ShopCatalog.GetDecoName(row.decoType)}  <color=#FFD866>{cost:N0}G</color>  <color=#A8D8B8>(보유 {owned}개)</color>";
                }

                if (row.descText != null)
                {
                    row.descText.text = ShopCatalog.GetDecoDescription(row.decoType);
                }

                if (row.buyButton != null)
                {
                    row.buyButton.interactable = gold >= cost;
                }

                if (row.buyButtonText != null)
                {
                    row.buyButtonText.text = "구매";
                }
            }
        }

        private void RefreshPickaxeTab(long gold)
        {
            int level = gameManager != null ? gameManager.PickaxeLevel : 1;
            long cost = ShopCatalog.GetPickaxeUpgradeCost(level);
            int curBonusPct = (level - 1) * 15;
            int nextBonusPct = level * 15;

            if (pickaxeLevelText != null)
            {
                pickaxeLevelText.text = $"현재 곡괭이 Lv.{level}  (전체 채굴 속도 +{curBonusPct}%)";
            }

            if (pickaxeBonusText != null)
            {
                pickaxeBonusText.text = $"다음 강화 Lv.{level + 1} 달성 시 모든 고양이 채굴 속도 +{nextBonusPct}%!\n(레벨업당 채굴 속도 +15% 영구 상승)";
            }

            if (pickaxeUpgradeButton != null)
            {
                pickaxeUpgradeButton.interactable = gold >= cost;
            }

            if (pickaxeUpgradeButtonText != null)
            {
                pickaxeUpgradeButtonText.text = $"곡괭이 강화하기 ({cost:N0}G)";
            }
        }
    }
}
