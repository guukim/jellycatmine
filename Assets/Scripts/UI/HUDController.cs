using System;
using JellyMine.Core;
using JellyMine.Market;
using UnityEngine;
using UnityEngine.UI;

namespace JellyMine.UI
{
    public class HUDController : MonoBehaviour
    {
        [Header("매니저 연결")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private MarketManager marketManager;
        [SerializeField] private WindowController windowController;
        [SerializeField] private MarketPopupUI marketPopupUI;

        [Header("상단 바 (480x44)")]
        [SerializeField] private Text goldText;
        [SerializeField] private Text countdownText;
        [SerializeField] private Button alwaysOnTopButton;
        [SerializeField] private Text alwaysOnTopButtonText;
        [SerializeField] private Image alwaysOnTopButtonImage;

        [Header("하단 독 (480x52)")]
        [SerializeField] private Text strawberryPriceText;
        [SerializeField] private Text lemonPriceText;
        [SerializeField] private Text grapePriceText;
        [SerializeField] private Button[] marketOpenButtons;
        [SerializeField] private Button sellAllButton;
        [SerializeField] private Text sellAllButtonText;

        [Header("색상 스타일")]
        [SerializeField] private Color pinActiveColor = new Color(0.92f, 0.62f, 0.22f, 1f);
        [SerializeField] private Color pinInactiveColor = new Color(0.28f, 0.26f, 0.37f, 1f);
        [SerializeField] private Color normalCountdownColor = new Color(0.84f, 0.85f, 0.94f, 1f);
        [SerializeField] private Color truckCountdownColor = new Color(1.00f, 0.85f, 0.30f, 1f);

        private float _countdownUpdateTimer;
        private Font _runtimeOsFont;

        private void Awake()
        {
            ApplyRuntimeOsFont();
        }

        private void Start()
        {
            ResolveManagers();
            BindButtons();
            SubscribeEvents();
            RefreshAllUI();
        }

        private void Update()
        {
            _countdownUpdateTimer += Time.unscaledDeltaTime;
            if (_countdownUpdateTimer >= 0.5f)
            {
                _countdownUpdateTimer = 0f;
                RefreshCountdownUI();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();

            if (alwaysOnTopButton != null)
            {
                alwaysOnTopButton.onClick.RemoveListener(HandleAlwaysOnTopClicked);
            }

            if (sellAllButton != null)
            {
                sellAllButton.onClick.RemoveListener(HandleSellAllClicked);
            }

            if (marketOpenButtons != null)
            {
                for (int i = 0; i < marketOpenButtons.Length; i++)
                {
                    if (marketOpenButtons[i] != null)
                    {
                        marketOpenButtons[i].onClick.RemoveListener(HandleMarketAreaClicked);
                    }
                }
            }
        }

        private void ApplyRuntimeOsFont()
        {
            _runtimeOsFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "NanumGothic", "Segoe UI", "Arial" },
                14);

            if (_runtimeOsFont == null)
            {
                return;
            }

            Text[] allTexts = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i] != null)
                {
                    allTexts[i].font = _runtimeOsFont;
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

            if (windowController == null)
            {
                windowController = WindowController.Instance;
            }

            if (marketPopupUI == null)
            {
                marketPopupUI = FindFirstObjectByType<MarketPopupUI>(FindObjectsInactive.Include);
            }
        }

        private void BindButtons()
        {
            if (alwaysOnTopButton != null)
            {
                alwaysOnTopButton.onClick.RemoveListener(HandleAlwaysOnTopClicked);
                alwaysOnTopButton.onClick.AddListener(HandleAlwaysOnTopClicked);
            }

            if (sellAllButton != null)
            {
                sellAllButton.onClick.RemoveListener(HandleSellAllClicked);
                sellAllButton.onClick.AddListener(HandleSellAllClicked);
            }

            if (marketOpenButtons != null)
            {
                for (int i = 0; i < marketOpenButtons.Length; i++)
                {
                    if (marketOpenButtons[i] != null)
                    {
                        marketOpenButtons[i].onClick.RemoveListener(HandleMarketAreaClicked);
                        marketOpenButtons[i].onClick.AddListener(HandleMarketAreaClicked);
                    }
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
                marketManager.OnMarketUpdated += RefreshMarketAndSellUI;
                marketManager.OnTruckStateChanged += HandleTruckStateChanged;
            }

            if (windowController != null)
            {
                windowController.OnAlwaysOnTopChanged += RefreshAlwaysOnTopUI;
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
                marketManager.OnMarketUpdated -= RefreshMarketAndSellUI;
                marketManager.OnTruckStateChanged -= HandleTruckStateChanged;
            }

            if (windowController != null)
            {
                windowController.OnAlwaysOnTopChanged -= RefreshAlwaysOnTopUI;
            }
        }

        private void HandleAlwaysOnTopClicked()
        {
            if (windowController == null)
            {
                windowController = WindowController.Instance;
            }

            if (windowController != null)
            {
                windowController.ToggleAlwaysOnTop();
            }
        }

        private void HandleSellAllClicked()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            if (gameManager != null)
            {
                gameManager.SellAllJellies();
                RefreshAllUI();
            }
        }

        private void HandleMarketAreaClicked()
        {
            if (marketPopupUI == null)
            {
                marketPopupUI = FindFirstObjectByType<MarketPopupUI>(FindObjectsInactive.Include);
            }

            if (marketPopupUI != null)
            {
                marketPopupUI.Toggle();
            }
        }

        private void HandleGoldChanged(long _)
        {
            RefreshGoldUI();
        }

        private void HandleInventoryChanged(JellyType _, int __)
        {
            RefreshGoldUI();
            RefreshMarketAndSellUI();
        }

        private void HandleTruckStateChanged(bool _)
        {
            RefreshCountdownUI();
            RefreshMarketAndSellUI();
        }

        public void RefreshAllUI()
        {
            RefreshGoldUI();
            RefreshCountdownUI();
            RefreshAlwaysOnTopUI(windowController != null && windowController.IsAlwaysOnTop);
            RefreshMarketAndSellUI();
        }

        private void RefreshGoldUI()
        {
            if (goldText == null)
            {
                return;
            }

            long gold = gameManager != null ? gameManager.Gold : 0L;
            int goldenCount = gameManager != null ? gameManager.GetJellyCount(JellyType.Golden) : 0;

            goldText.text = goldenCount > 0
                ? $"{gold:N0} 골드 <color=#FFD84D>★{goldenCount}</color>"
                : $"{gold:N0} 골드";
        }

        private void RefreshCountdownUI()
        {
            if (countdownText == null)
            {
                return;
            }

            if (marketManager == null)
            {
                countdownText.text = "시세 --:--";
                return;
            }

            TimeSpan remaining = marketManager.GetTimeUntilNextRefresh();
            string timeLabel = $"{remaining.Minutes:00}:{remaining.Seconds:00}";

            if (marketManager.isTruckActive)
            {
                countdownText.color = truckCountdownColor;
                countdownText.text = $"황금트럭 +20% | {timeLabel}";
            }
            else
            {
                countdownText.color = normalCountdownColor;
                countdownText.text = $"다음 시세 {timeLabel}";
            }
        }

        private void RefreshAlwaysOnTopUI(bool isAlwaysOnTop)
        {
            if (alwaysOnTopButtonText != null)
            {
                alwaysOnTopButtonText.text = isAlwaysOnTop ? "항상 위 켜짐" : "항상 위 꺼짐";
            }

            if (alwaysOnTopButtonImage != null)
            {
                alwaysOnTopButtonImage.color = isAlwaysOnTop ? pinActiveColor : pinInactiveColor;
            }
        }

        private void RefreshMarketAndSellUI()
        {
            UpdateJellySlot(strawberryPriceText, JellyType.Strawberry);
            UpdateJellySlot(lemonPriceText, JellyType.Lemon);
            UpdateJellySlot(grapePriceText, JellyType.Grape);
            RefreshSellButtonUI();
        }

        private void UpdateJellySlot(Text targetText, JellyType type)
        {
            if (targetText == null)
            {
                return;
            }

            int count = gameManager != null ? gameManager.GetJellyCount(type) : 0;
            string nameLabel = JellyMetadata.GetDisplayName(type);

            if (marketManager == null)
            {
                targetText.text = $"{nameLabel} x{count}\n-";
                return;
            }

            JellyMarketQuote quote = marketManager.GetQuote(type);
            string trendRichText = FormatTrendRichText(quote.Trend);
            targetText.text = $"{nameLabel} <color=#B8B5C8>{count}개</color>\n{quote.UnitPrice}골드 {trendRichText}";
        }

        private void RefreshSellButtonUI()
        {
            if (sellAllButtonText == null)
            {
                return;
            }

            int totalCount = gameManager != null ? gameManager.GetTotalJellyCount() : 0;
            long totalValue = gameManager != null ? gameManager.CalculateTotalInventoryValue() : 0L;

            sellAllButtonText.text = totalCount > 0
                ? $"전량 판매\n+{totalValue:N0}골드"
                : "전량 판매\n(0개)";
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
