using System;
using JellyMine.Core;
using JellyMine.Grid;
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
        [SerializeField] private ProductivityManager productivityManager;
        [SerializeField] private DesktopInputWatcher inputWatcher;
        [SerializeField] private MarketPopupUI marketPopupUI;
        [SerializeField] private ShopPopupUI shopPopupUI;
        [SerializeField] private PlacementController placementController;

        [Header("미니멀 플로팅 바 - 상단 정보 줄")]
        [SerializeField] private Text goldText;
        [SerializeField] private Text countdownText;
        [SerializeField] private Button alwaysOnTopButton;
        [SerializeField] private Text alwaysOnTopButtonText;
        [SerializeField] private Image alwaysOnTopButtonImage;
        [SerializeField] private Button bgmButton;
        [SerializeField] private Text bgmButtonText;
        [SerializeField] private Image bgmButtonImage;
        [SerializeField] private Button rainButton;
        [SerializeField] private Text rainButtonText;
        [SerializeField] private Image rainButtonImage;

        [Header("미니멀 플로팅 바 - 하단 시세/집중 줄")]
        [SerializeField] private Text strawberryPriceText;
        [SerializeField] private Text lemonPriceText;
        [SerializeField] private Text grapePriceText;
        [SerializeField] private Button[] marketOpenButtons;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button decorateButton;
        [SerializeField] private Text decorateButtonText;
        [SerializeField] private Image decorateButtonImage;
        [SerializeField] private Button focusTimerButton;
        [SerializeField] private Text focusTimerButtonText;
        [SerializeField] private Image focusTimerButtonImage;

        [Header("색상 스타일")]
        [SerializeField] private Color toggleOnColor = new Color(0.90f, 0.62f, 0.22f, 1f);
        [SerializeField] private Color toggleOffColor = new Color(0.26f, 0.25f, 0.36f, 1f);
        [SerializeField] private Color normalStatusColor = new Color(0.84f, 0.85f, 0.94f, 1f);
        [SerializeField] private Color truckStatusColor = new Color(1.00f, 0.85f, 0.30f, 1f);
        [SerializeField] private Color afkStatusColor = new Color(0.70f, 0.82f, 1.00f, 1f);
        [SerializeField] private Color focusIdleColor = new Color(0.24f, 0.56f, 0.45f, 1f);
        [SerializeField] private Color focusRunningColor = new Color(0.24f, 0.48f, 0.78f, 1f);
        [SerializeField] private Color feverActiveColor = new Color(0.94f, 0.64f, 0.16f, 1f);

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
                RefreshStatusLineUI();
                RefreshFocusButtonUI();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();

            if (alwaysOnTopButton != null)
            {
                alwaysOnTopButton.onClick.RemoveListener(HandleAlwaysOnTopClicked);
            }

            if (bgmButton != null)
            {
                bgmButton.onClick.RemoveListener(HandleBgmClicked);
            }

            if (rainButton != null)
            {
                rainButton.onClick.RemoveListener(HandleRainClicked);
            }

            if (focusTimerButton != null)
            {
                focusTimerButton.onClick.RemoveListener(HandleFocusTimerClicked);
            }

            if (shopButton != null)
            {
                shopButton.onClick.RemoveListener(HandleShopClicked);
            }

            if (decorateButton != null)
            {
                decorateButton.onClick.RemoveListener(HandleDecorateClicked);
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
                13);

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

            if (productivityManager == null)
            {
                productivityManager = ProductivityManager.Instance;
            }

            if (inputWatcher == null)
            {
                inputWatcher = DesktopInputWatcher.Instance;
            }

            if (marketPopupUI == null)
            {
                marketPopupUI = FindFirstObjectByType<MarketPopupUI>(FindObjectsInactive.Include);
            }

            if (shopPopupUI == null)
            {
                shopPopupUI = FindFirstObjectByType<ShopPopupUI>(FindObjectsInactive.Include);
            }

            if (placementController == null)
            {
                placementController = PlacementController.Instance;
            }
        }

        private void BindButtons()
        {
            if (alwaysOnTopButton != null)
            {
                alwaysOnTopButton.onClick.RemoveListener(HandleAlwaysOnTopClicked);
                alwaysOnTopButton.onClick.AddListener(HandleAlwaysOnTopClicked);
            }

            if (bgmButton != null)
            {
                bgmButton.onClick.RemoveListener(HandleBgmClicked);
                bgmButton.onClick.AddListener(HandleBgmClicked);
            }

            if (rainButton != null)
            {
                rainButton.onClick.RemoveListener(HandleRainClicked);
                rainButton.onClick.AddListener(HandleRainClicked);
            }

            if (focusTimerButton != null)
            {
                focusTimerButton.onClick.RemoveListener(HandleFocusTimerClicked);
                focusTimerButton.onClick.AddListener(HandleFocusTimerClicked);
            }

            if (shopButton != null)
            {
                shopButton.onClick.RemoveListener(HandleShopClicked);
                shopButton.onClick.AddListener(HandleShopClicked);
            }

            if (decorateButton != null)
            {
                decorateButton.onClick.RemoveListener(HandleDecorateClicked);
                decorateButton.onClick.AddListener(HandleDecorateClicked);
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
                marketManager.OnMarketUpdated += RefreshMarketUI;
                marketManager.OnTruckStateChanged += HandleTruckStateChanged;
            }

            if (windowController != null)
            {
                windowController.OnAlwaysOnTopChanged += RefreshAlwaysOnTopUI;
            }

            if (productivityManager != null)
            {
                productivityManager.OnProductivityStateChanged += RefreshFocusButtonUI;
                productivityManager.OnAudioStateChanged += RefreshAudioButtonsUI;
            }

            if (inputWatcher != null)
            {
                inputWatcher.OnInputCountChanged += HandleInputCountChanged;
                inputWatcher.OnAfkStateChanged += HandleAfkStateChanged;
            }

            if (placementController != null)
            {
                placementController.OnPlacementModeChanged += RefreshDecorateButtonUI;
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
                marketManager.OnMarketUpdated -= RefreshMarketUI;
                marketManager.OnTruckStateChanged -= HandleTruckStateChanged;
            }

            if (windowController != null)
            {
                windowController.OnAlwaysOnTopChanged -= RefreshAlwaysOnTopUI;
            }

            if (productivityManager != null)
            {
                productivityManager.OnProductivityStateChanged -= RefreshFocusButtonUI;
                productivityManager.OnAudioStateChanged -= RefreshAudioButtonsUI;
            }

            if (inputWatcher != null)
            {
                inputWatcher.OnInputCountChanged -= HandleInputCountChanged;
                inputWatcher.OnAfkStateChanged -= HandleAfkStateChanged;
            }

            if (placementController != null)
            {
                placementController.OnPlacementModeChanged -= RefreshDecorateButtonUI;
            }
        }

        private void HandleAlwaysOnTopClicked()
        {
            ResolveManagers();
            if (windowController != null)
            {
                windowController.ToggleAlwaysOnTop();
            }
        }

        private void HandleBgmClicked()
        {
            ResolveManagers();
            if (productivityManager != null)
            {
                productivityManager.ToggleBgm();
            }
        }

        private void HandleRainClicked()
        {
            ResolveManagers();
            if (productivityManager != null)
            {
                productivityManager.ToggleRain();
            }
        }

        private void HandleFocusTimerClicked()
        {
            ResolveManagers();
            if (productivityManager != null)
            {
                productivityManager.ToggleFocusTimer();
            }
        }

        private void HandleMarketAreaClicked()
        {
            ResolveManagers();
            if (shopPopupUI != null)
            {
                shopPopupUI.Close();
            }

            if (placementController != null && placementController.IsPlacementMode)
            {
                placementController.SetPlacementMode(false);
            }

            if (marketPopupUI != null)
            {
                marketPopupUI.Toggle();
            }
        }

        private void HandleShopClicked()
        {
            ResolveManagers();
            if (shopPopupUI != null)
            {
                shopPopupUI.Toggle();
            }
        }

        private void HandleDecorateClicked()
        {
            ResolveManagers();
            if (placementController != null)
            {
                placementController.TogglePlacementMode();
            }
        }

        private void HandleGoldChanged(long _)
        {
            RefreshGoldUI();
        }

        private void HandleInventoryChanged(JellyType _, int __)
        {
            RefreshGoldUI();
            RefreshMarketUI();
        }

        private void HandleTruckStateChanged(bool _)
        {
            RefreshStatusLineUI();
            RefreshMarketUI();
        }

        private void HandleInputCountChanged(int _, int __)
        {
            RefreshStatusLineUI();
        }

        private void HandleAfkStateChanged(bool _)
        {
            RefreshStatusLineUI();
        }

        public void RefreshAllUI()
        {
            RefreshGoldUI();
            RefreshStatusLineUI();
            RefreshAlwaysOnTopUI(windowController != null && windowController.IsAlwaysOnTop);
            RefreshAudioButtonsUI();
            RefreshMarketUI();
            RefreshFocusButtonUI();
            RefreshDecorateButtonUI(placementController != null && placementController.IsPlacementMode);
        }

        private void RefreshDecorateButtonUI(bool isPlacementMode)
        {
            if (decorateButtonText != null)
            {
                decorateButtonText.text = isPlacementMode ? "배치중" : "꾸미기";
            }

            if (decorateButtonImage != null)
            {
                decorateButtonImage.color = isPlacementMode ? toggleOnColor : new Color(0.36f, 0.30f, 0.54f, 1f);
            }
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
                ? $"{gold:N0}G <color=#FFD84D>★{goldenCount}</color>"
                : $"{gold:N0}G";
        }

        private void RefreshStatusLineUI()
        {
            if (countdownText == null)
            {
                return;
            }

            string inputSuffix = inputWatcher != null
                ? $" · 입력 {inputWatcher.CurrentInputCount}/{inputWatcher.RewardInputThreshold}"
                : string.Empty;

            if (inputWatcher != null && inputWatcher.IsAfk)
            {
                countdownText.color = afkStatusColor;
                countdownText.text = "자리비움 zzZ";
                return;
            }

            if (marketManager == null)
            {
                countdownText.color = normalStatusColor;
                countdownText.text = $"시세 --:--{inputSuffix}";
                return;
            }

            TimeSpan remaining = marketManager.GetTimeUntilNextRefresh();
            string timeLabel = $"{remaining.Minutes:00}:{remaining.Seconds:00}";

            if (marketManager.isTruckActive)
            {
                countdownText.color = truckStatusColor;
                countdownText.text = $"트럭+20% {timeLabel}{inputSuffix}";
            }
            else
            {
                countdownText.color = normalStatusColor;
                countdownText.text = $"시세 {timeLabel}{inputSuffix}";
            }
        }

        private void RefreshAlwaysOnTopUI(bool isAlwaysOnTop)
        {
            if (alwaysOnTopButtonText != null)
            {
                alwaysOnTopButtonText.text = isAlwaysOnTop ? "고정" : "해제";
            }

            if (alwaysOnTopButtonImage != null)
            {
                alwaysOnTopButtonImage.color = isAlwaysOnTop ? toggleOnColor : toggleOffColor;
            }
        }

        private void RefreshAudioButtonsUI()
        {
            bool bgmOn = productivityManager != null && productivityManager.IsBgmEnabled;
            bool rainOn = productivityManager != null && productivityManager.IsRainEnabled;

            if (bgmButtonText != null)
            {
                bgmButtonText.text = "BGM";
            }

            if (bgmButtonImage != null)
            {
                bgmButtonImage.color = bgmOn ? toggleOnColor : toggleOffColor;
            }

            if (rainButtonText != null)
            {
                rainButtonText.text = "빗소리";
            }

            if (rainButtonImage != null)
            {
                rainButtonImage.color = rainOn ? toggleOnColor : toggleOffColor;
            }
        }

        private void RefreshFocusButtonUI()
        {
            if (focusTimerButtonText == null)
            {
                return;
            }

            if (productivityManager == null)
            {
                focusTimerButtonText.text = "집중 25:00";
                return;
            }

            string timerLabel = productivityManager.GetFormattedTimerText();

            if (productivityManager.IsFeverActive)
            {
                focusTimerButtonText.text = $"피버 x2!\n{timerLabel}";
                if (focusTimerButtonImage != null)
                {
                    focusTimerButtonImage.color = feverActiveColor;
                }
            }
            else if (productivityManager.IsFocusRunning)
            {
                focusTimerButtonText.text = $"집중 중\n{timerLabel}";
                if (focusTimerButtonImage != null)
                {
                    focusTimerButtonImage.color = focusRunningColor;
                }
            }
            else
            {
                focusTimerButtonText.text = $"25분 집중\n{timerLabel}";
                if (focusTimerButtonImage != null)
                {
                    focusTimerButtonImage.color = focusIdleColor;
                }
            }
        }

        private void RefreshMarketUI()
        {
            UpdateJellySlot(strawberryPriceText, JellyType.Strawberry);
            UpdateJellySlot(lemonPriceText, JellyType.Lemon);
            UpdateJellySlot(grapePriceText, JellyType.Grape);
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
                targetText.text = $"{nameLabel} {count}\n-";
                return;
            }

            JellyMarketQuote quote = marketManager.GetQuote(type);
            string trendRichText = FormatTrendRichText(quote.Trend);
            targetText.text = $"{nameLabel} <color=#B8B5C8>{count}</color>\n{quote.UnitPrice}G {trendRichText}";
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
