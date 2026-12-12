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
            Pickaxe = 2,
            Themes = 3,
            Panels = 4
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

        [Serializable]
        public class ThemeShopRow
        {
            public IslandThemeType themeType;
            public Text titleText;
            public Text descText;
            public Button actionButton;
            public Text actionButtonText;
            public Image actionButtonImage;
        }

        [Serializable]
        public class PanelShopRow
        {
            public PanelType panelType;
            public Text titleText;
            public Text descText;
            public Button buyButton;
            public Text buyButtonText;
            public Button equipLeftButton;
            public Text equipLeftButtonText;
            public Image equipLeftButtonImage;
            public Button equipRightButton;
            public Text equipRightButtonText;
            public Image equipRightButtonImage;
        }

        [Header("연결 참조")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private CollectionBuffManager collectionBuffManager;
        [SerializeField] private GameObject popupPanel;
        [SerializeField] private Text goldHeaderText;
        [SerializeField] private Text collectionBuffText;
        [SerializeField] private Button closeButton;

        [Header("탭 버튼 및 패널 (5종)")]
        [SerializeField] private Button catsTabButton;
        [SerializeField] private Image catsTabButtonImage;
        [SerializeField] private Button decosTabButton;
        [SerializeField] private Image decosTabButtonImage;
        [SerializeField] private Button pickaxeTabButton;
        [SerializeField] private Image pickaxeTabButtonImage;
        [SerializeField] private Button themesTabButton;
        [SerializeField] private Image themesTabButtonImage;
        [SerializeField] private Button panelsTabButton;
        [SerializeField] private Image panelsTabButtonImage;

        [SerializeField] private GameObject catsTabPanel;
        [SerializeField] private GameObject decosTabPanel;
        [SerializeField] private GameObject pickaxeTabPanel;
        [SerializeField] private GameObject themesTabPanel;
        [SerializeField] private GameObject panelsTabPanel;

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

        [Header("탭 4: 섬 테마")]
        [SerializeField] private ThemeShopRow[] themeRows;

        [Header("탭 5: 좌·우 패널")]
        [SerializeField] private PanelShopRow[] panelRows;

        [Header("색상 스타일")]
        [SerializeField] private Color activeTabColor = new Color(0.90f, 0.62f, 0.22f, 1f);
        [SerializeField] private Color inactiveTabColor = new Color(0.24f, 0.23f, 0.34f, 1f);
        [SerializeField] private Color equippedBtnColor = new Color(0.24f, 0.62f, 0.46f, 1f);
        [SerializeField] private Color equipActionColor = new Color(0.32f, 0.50f, 0.78f, 1f);
        [SerializeField] private Color buyActionColor = new Color(0.76f, 0.46f, 0.20f, 1f);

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

            closeButton?.onClick.RemoveListener(Close);
            catsTabButton?.onClick.RemoveAllListeners();
            decosTabButton?.onClick.RemoveAllListeners();
            pickaxeTabButton?.onClick.RemoveAllListeners();
            themesTabButton?.onClick.RemoveAllListeners();
            panelsTabButton?.onClick.RemoveAllListeners();
            pickaxeUpgradeButton?.onClick.RemoveAllListeners();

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

            if (themeRows != null)
            {
                for (int i = 0; i < themeRows.Length; i++)
                {
                    themeRows[i]?.actionButton?.onClick.RemoveAllListeners();
                }
            }

            if (panelRows != null)
            {
                for (int i = 0; i < panelRows.Length; i++)
                {
                    panelRows[i]?.buyButton?.onClick.RemoveAllListeners();
                    panelRows[i]?.equipLeftButton?.onClick.RemoveAllListeners();
                    panelRows[i]?.equipRightButton?.onClick.RemoveAllListeners();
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

            if (collectionBuffManager == null)
            {
                collectionBuffManager = CollectionBuffManager.Instance;
            }
        }

        private void BindButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            BindTabButton(catsTabButton, ShopTab.Cats);
            BindTabButton(decosTabButton, ShopTab.Decos);
            BindTabButton(pickaxeTabButton, ShopTab.Pickaxe);
            BindTabButton(themesTabButton, ShopTab.Themes);
            BindTabButton(panelsTabButton, ShopTab.Panels);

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

            if (themeRows != null)
            {
                for (int i = 0; i < themeRows.Length; i++)
                {
                    ThemeShopRow row = themeRows[i];
                    if (row?.actionButton == null)
                    {
                        continue;
                    }

                    IslandThemeType captured = row.themeType;
                    row.actionButton.onClick.RemoveAllListeners();
                    row.actionButton.onClick.AddListener(() => HandleThemeActionClicked(captured));
                }
            }

            if (panelRows != null)
            {
                for (int i = 0; i < panelRows.Length; i++)
                {
                    PanelShopRow row = panelRows[i];
                    if (row == null)
                    {
                        continue;
                    }

                    PanelType captured = row.panelType;
                    if (row.buyButton != null)
                    {
                        row.buyButton.onClick.RemoveAllListeners();
                        row.buyButton.onClick.AddListener(() => HandleBuyPanelClicked(captured));
                    }

                    if (row.equipLeftButton != null)
                    {
                        row.equipLeftButton.onClick.RemoveAllListeners();
                        row.equipLeftButton.onClick.AddListener(() => HandleToggleLeftPanelClicked(captured));
                    }

                    if (row.equipRightButton != null)
                    {
                        row.equipRightButton.onClick.RemoveAllListeners();
                        row.equipRightButton.onClick.AddListener(() => HandleToggleRightPanelClicked(captured));
                    }
                }
            }
        }

        private void BindTabButton(Button btn, ShopTab tab)
        {
            if (btn == null)
            {
                return;
            }

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => SelectTab(tab));
        }

        private void SubscribeEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnGoldChanged += HandleGoldChanged;
                gameManager.OnProgressionChanged += RefreshUI;
            }

            if (collectionBuffManager != null)
            {
                collectionBuffManager.OnCollectionBuffChanged += RefreshUI;
            }
        }

        private void UnsubscribeEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnGoldChanged -= HandleGoldChanged;
                gameManager.OnProgressionChanged -= RefreshUI;
            }

            if (collectionBuffManager != null)
            {
                collectionBuffManager.OnCollectionBuffChanged -= RefreshUI;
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

            if (catsTabPanel != null) catsTabPanel.SetActive(tab == ShopTab.Cats);
            if (decosTabPanel != null) decosTabPanel.SetActive(tab == ShopTab.Decos);
            if (pickaxeTabPanel != null) pickaxeTabPanel.SetActive(tab == ShopTab.Pickaxe);
            if (themesTabPanel != null) themesTabPanel.SetActive(tab == ShopTab.Themes);
            if (panelsTabPanel != null) panelsTabPanel.SetActive(tab == ShopTab.Panels);

            if (catsTabButtonImage != null) catsTabButtonImage.color = tab == ShopTab.Cats ? activeTabColor : inactiveTabColor;
            if (decosTabButtonImage != null) decosTabButtonImage.color = tab == ShopTab.Decos ? activeTabColor : inactiveTabColor;
            if (pickaxeTabButtonImage != null) pickaxeTabButtonImage.color = tab == ShopTab.Pickaxe ? activeTabColor : inactiveTabColor;
            if (themesTabButtonImage != null) themesTabButtonImage.color = tab == ShopTab.Themes ? activeTabColor : inactiveTabColor;
            if (panelsTabButtonImage != null) panelsTabButtonImage.color = tab == ShopTab.Panels ? activeTabColor : inactiveTabColor;

            RefreshUI();
        }

        private void HandleGoldChanged(long _) => RefreshUI();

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

        private void HandleThemeActionClicked(IslandThemeType theme)
        {
            ResolveReferences();
            if (gameManager != null && gameManager.TryBuyOrEquipTheme(theme))
            {
                RefreshUI();
            }
        }

        private void HandleBuyPanelClicked(PanelType panel)
        {
            ResolveReferences();
            if (gameManager != null && gameManager.TryBuyPanel(panel))
            {
                RefreshUI();
            }
        }

        private void HandleToggleLeftPanelClicked(PanelType panel)
        {
            ResolveReferences();
            if (gameManager != null && gameManager.ToggleLeftPanel(panel))
            {
                RefreshUI();
            }
        }

        private void HandleToggleRightPanelClicked(PanelType panel)
        {
            ResolveReferences();
            if (gameManager != null && gameManager.ToggleRightPanel(panel))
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

            if (collectionBuffText != null)
            {
                collectionBuffText.text = collectionBuffManager != null
                    ? collectionBuffManager.GetBuffSummaryText()
                    : "보유 버프: 채굴 속도 +0% (0종)";
            }

            RefreshCatsTab(gold);
            RefreshDecosTab(gold);
            RefreshPickaxeTab(gold);
            RefreshThemesTab(gold);
            RefreshPanelsTab(gold);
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
                bool alreadyOwned = gameManager != null && gameManager.HasOwnedDeco(row.decoType);

                if (row.titleText != null)
                {
                    string statusTag = alreadyOwned
                        ? "<color=#8CF0B0>(보유 중 · 최대 1개)</color>"
                        : $"<color=#FFD866>{cost:N0}G</color>";
                    row.titleText.text = $"{ShopCatalog.GetDecoName(row.decoType)}  {statusTag}";
                }

                if (row.descText != null)
                {
                    row.descText.text = ShopCatalog.GetDecoDescription(row.decoType);
                }

                if (row.buyButton != null)
                {
                    row.buyButton.interactable = !alreadyOwned && gold >= cost;
                }

                if (row.buyButtonText != null)
                {
                    row.buyButtonText.text = alreadyOwned ? "보유 중" : "구매";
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

        private void RefreshThemesTab(long gold)
        {
            if (themeRows == null)
            {
                return;
            }

            IslandThemeType activeTheme = gameManager != null ? gameManager.ActiveTheme : IslandThemeType.SpringCherry;

            for (int i = 0; i < themeRows.Length; i++)
            {
                ThemeShopRow row = themeRows[i];
                if (row == null)
                {
                    continue;
                }

                bool owned = gameManager != null && gameManager.IsThemeOwned(row.themeType);
                bool equipped = owned && activeTheme == row.themeType;
                long cost = ShopCatalog.GetThemeCost(row.themeType);

                if (row.titleText != null)
                {
                    string priceTag = owned
                        ? "<color=#8CF0B0>(보유 중)</color>"
                        : $"<color=#FFD866>{cost:N0}G</color>";
                    row.titleText.text = $"{ShopCatalog.GetThemeName(row.themeType)}  {priceTag}";
                }

                if (row.descText != null)
                {
                    row.descText.text = ShopCatalog.GetThemeDescription(row.themeType);
                }

                if (row.actionButton != null)
                {
                    row.actionButton.interactable = !equipped && (owned || gold >= cost);
                }

                if (row.actionButtonText != null)
                {
                    row.actionButtonText.text = equipped ? "장착 중" : (owned ? "교체" : "구매");
                }

                if (row.actionButtonImage != null)
                {
                    row.actionButtonImage.color = equipped
                        ? equippedBtnColor
                        : (owned ? equipActionColor : buyActionColor);
                }
            }
        }

        private void RefreshPanelsTab(long gold)
        {
            if (panelRows == null)
            {
                return;
            }

            PanelType leftPanel = gameManager != null ? gameManager.LeftPanel : PanelType.None;
            PanelType rightPanel = gameManager != null ? gameManager.RightPanel : PanelType.None;

            for (int i = 0; i < panelRows.Length; i++)
            {
                PanelShopRow row = panelRows[i];
                if (row == null)
                {
                    continue;
                }

                bool owned = gameManager != null && gameManager.IsPanelOwned(row.panelType);
                bool isLeft = owned && leftPanel == row.panelType;
                bool isRight = owned && rightPanel == row.panelType;
                long cost = ShopCatalog.GetPanelCost(row.panelType);

                if (row.titleText != null)
                {
                    string tag = owned
                        ? "<color=#8CF0B0>(보유 중)</color>"
                        : $"<color=#FFD866>{cost:N0}G</color>";
                    row.titleText.text = $"\"{ShopCatalog.GetPanelName(row.panelType)}\"  {tag}";
                }

                if (row.descText != null)
                {
                    row.descText.text = ShopCatalog.GetPanelDescription(row.panelType);
                }

                if (row.buyButton != null)
                {
                    row.buyButton.gameObject.SetActive(!owned);
                    row.buyButton.interactable = !owned && gold >= cost;
                }

                if (row.buyButtonText != null)
                {
                    row.buyButtonText.text = $"구매\n{cost:N0}G";
                }

                if (row.equipLeftButton != null)
                {
                    row.equipLeftButton.gameObject.SetActive(owned);
                }

                if (row.equipLeftButtonText != null)
                {
                    row.equipLeftButtonText.text = isLeft ? "좌 해제" : "좌 장착";
                }

                if (row.equipLeftButtonImage != null)
                {
                    row.equipLeftButtonImage.color = isLeft ? equippedBtnColor : equipActionColor;
                }

                if (row.equipRightButton != null)
                {
                    row.equipRightButton.gameObject.SetActive(owned);
                }

                if (row.equipRightButtonText != null)
                {
                    row.equipRightButtonText.text = isRight ? "우 해제" : "우 장착";
                }

                if (row.equipRightButtonImage != null)
                {
                    row.equipRightButtonImage.color = isRight ? equippedBtnColor : equipActionColor;
                }
            }
        }
    }
}
