using System;
using JellyMine.Core;
using JellyMine.Grid;
using JellyMine.Market;
using UnityEngine;
using UnityEngine.UI;

namespace JellyMine.UI
{
    public class MarketPopupUI : MonoBehaviour
    {
        [Serializable]
        public class JellyRowWidgets
        {
            public JellyType jellyType;
            public Text nameAndCountText;
            public Text priceText;
            public Text historyText;
            public Button sellButton;
            public Text sellButtonText;
        }

        [Header("연결 참조")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private MarketManager marketManager;
        [SerializeField] private GameObject popupPanel;

        [Header("상단 헤더 및 하단 버튼")]
        [SerializeField] private Text truckBonusStatusText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button sellAllButton;
        [SerializeField] private Text sellAllButtonText;

        [Header("젤리 4종 행 목록")]
        [SerializeField] private JellyRowWidgets[] jellyRows;

        [Header("색상 스타일")]
        [SerializeField] private Color normalPriceColor = new Color(0.92f, 0.93f, 0.98f, 1f);
        [SerializeField] private Color truckBonusPriceColor = new Color(1.00f, 0.85f, 0.28f, 1f);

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
            ResolveManagers();
            BindButtons();
            SubscribeEvents();
            RefreshUI();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
            }

            if (sellAllButton != null)
            {
                sellAllButton.onClick.RemoveListener(HandleSellAllClicked);
            }

            if (jellyRows != null)
            {
                for (int i = 0; i < jellyRows.Length; i++)
                {
                    if (jellyRows[i]?.sellButton != null)
                    {
                        jellyRows[i].sellButton.onClick.RemoveAllListeners();
                    }
                }
            }
        }

        private void ApplyRuntimeOsFont()
        {
            _runtimeOsFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "NanumGothic", "Segoe UI", "Arial" },
                14);

            if (_runtimeOsFont == null || popupPanel == null)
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
        }

        private void BindButtons()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            if (sellAllButton != null)
            {
                sellAllButton.onClick.RemoveListener(HandleSellAllClicked);
                sellAllButton.onClick.AddListener(HandleSellAllClicked);
            }

            if (jellyRows != null)
            {
                for (int i = 0; i < jellyRows.Length; i++)
                {
                    JellyRowWidgets row = jellyRows[i];
                    if (row == null || row.sellButton == null)
                    {
                        continue;
                    }

                    JellyType capturedType = row.jellyType;
                    row.sellButton.onClick.RemoveAllListeners();
                    row.sellButton.onClick.AddListener(() => HandleSellSingleClicked(capturedType));
                }
            }
        }

        private void SubscribeEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnGoldChanged += HandleGoldChanged;
                gameManager.OnInventoryChanged += HandleInventoryChanged;
            }

            if (marketManager != null)
            {
                marketManager.OnMarketUpdated += RefreshUI;
                marketManager.OnTruckStateChanged += HandleTruckStateChanged;
            }
        }

        private void UnsubscribeEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnGoldChanged -= HandleGoldChanged;
                gameManager.OnInventoryChanged -= HandleInventoryChanged;
            }

            if (marketManager != null)
            {
                marketManager.OnMarketUpdated -= RefreshUI;
                marketManager.OnTruckStateChanged -= HandleTruckStateChanged;
            }
        }

        public void Open()
        {
            if (popupPanel != null)
            {
                ShopPopupUI shop = FindFirstObjectByType<ShopPopupUI>(FindObjectsInactive.Include);
                if (shop != null)
                {
                    shop.Close();
                }

                if (PlacementController.Instance != null && PlacementController.Instance.IsPlacementMode)
                {
                    PlacementController.Instance.SetPlacementMode(false);
                }

                popupPanel.SetActive(true);
                RefreshUI();
            }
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

        private void HandleGoldChanged(long _)
        {
            RefreshUI();
        }

        private void HandleInventoryChanged(JellyType _, int __)
        {
            RefreshUI();
        }

        private void HandleTruckStateChanged(bool _)
        {
            RefreshUI();
        }

        private void HandleSellSingleClicked(JellyType type)
        {
            ResolveManagers();
            if (gameManager != null)
            {
                gameManager.SellJelly(type);
                RefreshUI();
            }
        }

        private void HandleSellAllClicked()
        {
            ResolveManagers();
            if (gameManager != null)
            {
                gameManager.SellAllJellies();
                RefreshUI();
            }
        }

        public void RefreshUI()
        {
            ResolveManagers();

            bool truckActive = marketManager != null && marketManager.isTruckActive;

            if (truckBonusStatusText != null)
            {
                if (truckActive)
                {
                    truckBonusStatusText.color = truckBonusPriceColor;
                    truckBonusStatusText.text = "★ 황금 트럭 +20% 보너스 적용 중!";
                }
                else
                {
                    truckBonusStatusText.color = new Color(0.72f, 0.71f, 0.82f, 1f);
                    truckBonusStatusText.text = "현재 일반 시세 적용 중";
                }
            }

            if (jellyRows != null)
            {
                for (int i = 0; i < jellyRows.Length; i++)
                {
                    RefreshRow(jellyRows[i], truckActive);
                }
            }

            RefreshSellAllButton();
        }

        private void RefreshRow(JellyRowWidgets row, bool truckActive)
        {
            if (row == null)
            {
                return;
            }

            JellyType type = row.jellyType;
            int count = gameManager != null ? gameManager.GetJellyCount(type) : 0;
            int unitPrice = marketManager != null
                ? marketManager.GetCurrentUnitPrice(type)
                : JellyMetadata.GetBasePrice(type);

            if (row.nameAndCountText != null)
            {
                string displayName = JellyMetadata.GetDisplayName(type);
                row.nameAndCountText.text = $"{displayName}  <color=#C6C3D8>보유 {count}개</color>";
            }

            if (row.priceText != null)
            {
                row.priceText.color = truckActive ? truckBonusPriceColor : normalPriceColor;

                string trendSuffix = string.Empty;
                if (marketManager != null && type != JellyType.Golden)
                {
                    trendSuffix = " " + FormatTrendRichText(marketManager.GetTrend(type));
                }

                row.priceText.text = truckActive
                    ? $"단가 {unitPrice:N0}골드 (+20%){trendSuffix}"
                    : $"단가 {unitPrice:N0}골드{trendSuffix}";
            }

            if (row.historyText != null)
            {
                row.historyText.text = marketManager != null
                    ? marketManager.GetHistorySummaryText(type)
                    : "기록 없음";
            }

            if (row.sellButton != null)
            {
                row.sellButton.interactable = count > 0;
            }

            if (row.sellButtonText != null)
            {
                long rowTotal = (long)count * unitPrice;
                row.sellButtonText.text = count > 0 ? $"판매\n+{rowTotal:N0}" : "판매";
            }
        }

        private void RefreshSellAllButton()
        {
            int totalCount = gameManager != null ? gameManager.GetTotalJellyCount() : 0;
            long totalValue = gameManager != null ? gameManager.CalculateTotalInventoryValue() : 0L;

            if (sellAllButton != null)
            {
                sellAllButton.interactable = totalCount > 0;
            }

            if (sellAllButtonText != null)
            {
                sellAllButtonText.text = totalCount > 0
                    ? $"전체 판매 ({totalCount}개 / +{totalValue:N0}골드)"
                    : "전체 판매 (보유 젤리 없음)";
            }
        }

        private static string FormatTrendRichText(PriceTrend trend)
        {
            switch (trend)
            {
                case PriceTrend.Up:
                    return "<color=#5CE08C>▲</color>";
                case PriceTrend.Down:
                    return "<color=#6EB5FF>▼</color>";
                default:
                    return "<color=#A4A1B5>-</color>";
            }
        }
    }
}
