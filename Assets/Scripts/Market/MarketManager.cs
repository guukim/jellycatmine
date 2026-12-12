using System;
using System.Collections.Generic;
using JellyMine.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JellyMine.Market
{
    public enum PriceTrend
    {
        Flat = 0,
        Up = 1,
        Down = 2
    }

    public struct JellyMarketQuote
    {
        public JellyType Type;
        public float Multiplier;
        public float PreviousMultiplier;
        public PriceTrend Trend;
        public int BasePrice;
        public int UnitPrice;
    }

    public class MarketManager : MonoBehaviour
    {
        public static MarketManager Instance { get; private set; }

        public const int MaxHistoryCount = 5;
        private const string HourKeyFormat = "yyyy-MM-dd-HH";

        [Header("시세 설정")]
        [SerializeField] private float minMultiplier = 0.5f;
        [SerializeField] private float maxMultiplier = 2.0f;
        [SerializeField] private float guaranteedHighMin = 1.2f;
        [SerializeField] private float truckBonusRate = 0.2f;
        [SerializeField] private int truckDurationMinutes = 5;
        [SerializeField] private float clockCheckInterval = 1.0f;
        [SerializeField] private long debugGoldBonus = 1000;

        public bool isTruckActive;

        private readonly Dictionary<JellyType, float> _currentMultipliers = new Dictionary<JellyType, float>();
        private readonly Dictionary<JellyType, float> _previousMultipliers = new Dictionary<JellyType, float>();
        private readonly Dictionary<JellyType, PriceTrend> _trends = new Dictionary<JellyType, PriceTrend>();
        private readonly Dictionary<JellyType, List<float>> _history = new Dictionary<JellyType, List<float>>();

        private float _checkTimer;
        private DateTime _lastCheckedHourBucket;
        private bool _hasManualTruckOverride;
        private bool _isLoadedFromSave;

        public string LastRefreshHourKey { get; private set; } = string.Empty;

        public event Action OnMarketUpdated;
        public event Action OnMarketRefreshed;
        public event Action<bool> OnTruckStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeQuotes();
        }

        private void Start()
        {
            DateTime now = DateTime.Now;
            string currentHourKey = FormatHourKey(now);
            _lastCheckedHourBucket = GetHourBucket(now);

            if (!_isLoadedFromSave)
            {
                RefreshMarketPrices(initial: true, notifyRefreshEvent: false);
            }
            else if (LastRefreshHourKey != currentHourKey)
            {
                RefreshMarketPrices(initial: false, notifyRefreshEvent: true);
            }
            else
            {
                OnMarketUpdated?.Invoke();
            }

            UpdateTruckStateFromClock(now, forceNotify: true);
        }

        private void Update()
        {
            HandleDebugHotkeys();

            _checkTimer += Time.unscaledDeltaTime;
            if (_checkTimer >= clockCheckInterval)
            {
                _checkTimer -= clockCheckInterval;
                CheckClock();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeQuotes()
        {
            JellyType[] types = JellyMetadata.MarketTypes;
            for (int i = 0; i < types.Length; i++)
            {
                JellyType type = types[i];
                _currentMultipliers[type] = 1.0f;
                _previousMultipliers[type] = 1.0f;
                _trends[type] = PriceTrend.Flat;
                if (!_history.ContainsKey(type))
                {
                    _history[type] = new List<float>(MaxHistoryCount);
                }
            }
        }

        private void CheckClock()
        {
            DateTime now = DateTime.Now;
            DateTime currentBucket = GetHourBucket(now);

            if (currentBucket != _lastCheckedHourBucket)
            {
                _lastCheckedHourBucket = currentBucket;
                _hasManualTruckOverride = false;
                RefreshMarketPrices(initial: false, notifyRefreshEvent: true);
            }

            if (!_hasManualTruckOverride)
            {
                UpdateTruckStateFromClock(now, forceNotify: false);
            }
        }

        private void UpdateTruckStateFromClock(DateTime now, bool forceNotify)
        {
            bool shouldBeActive = now.Minute >= 0 && now.Minute < truckDurationMinutes;
            if (forceNotify || isTruckActive != shouldBeActive)
            {
                isTruckActive = shouldBeActive;
                OnTruckStateChanged?.Invoke(isTruckActive);
                OnMarketUpdated?.Invoke();
            }
        }

        public void RefreshMarketPrices()
        {
            RefreshMarketPrices(initial: false, notifyRefreshEvent: true);
        }

        private void RefreshMarketPrices(bool initial, bool notifyRefreshEvent)
        {
            JellyType[] types = JellyMetadata.MarketTypes;
            float[] rolled = new float[types.Length];
            bool hasHighRoll = false;

            for (int i = 0; i < types.Length; i++)
            {
                float value = RoundMultiplier(UnityEngine.Random.Range(minMultiplier, maxMultiplier));
                rolled[i] = value;
                if (value >= guaranteedHighMin)
                {
                    hasHighRoll = true;
                }
            }

            if (!hasHighRoll && types.Length > 0)
            {
                int boostedIndex = UnityEngine.Random.Range(0, types.Length);
                rolled[boostedIndex] = RoundMultiplier(UnityEngine.Random.Range(guaranteedHighMin, maxMultiplier));
            }

            for (int i = 0; i < types.Length; i++)
            {
                JellyType type = types[i];
                float prev = initial ? 1.0f : _currentMultipliers[type];
                float next = rolled[i];

                _previousMultipliers[type] = prev;
                _currentMultipliers[type] = next;
                _trends[type] = CalculateTrend(prev, next, initial);
                AppendHistory(type, next);
            }

            LastRefreshHourKey = FormatHourKey(DateTime.Now);
            OnMarketUpdated?.Invoke();

            if (notifyRefreshEvent)
            {
                OnMarketRefreshed?.Invoke();
            }

            Debug.Log(
                $"[시세매니저] 시세 갱신 완료 ({LastRefreshHourKey}) | " +
                $"딸기: x{_currentMultipliers[JellyType.Strawberry]:F2}, " +
                $"레몬: x{_currentMultipliers[JellyType.Lemon]:F2}, " +
                $"포도: x{_currentMultipliers[JellyType.Grape]:F2}");
        }

        public void LoadMarketState(
            string savedHourKey,
            float strawberryMult,
            float lemonMult,
            float grapeMult,
            List<float> strawberryHist,
            List<float> lemonHist,
            List<float> grapeHist)
        {
            InitializeQuotes();

            LastRefreshHourKey = string.IsNullOrEmpty(savedHourKey)
                ? FormatHourKey(DateTime.Now)
                : savedHourKey;

            ApplyLoadedJellyState(JellyType.Strawberry, strawberryMult, strawberryHist);
            ApplyLoadedJellyState(JellyType.Lemon, lemonMult, lemonHist);
            ApplyLoadedJellyState(JellyType.Grape, grapeMult, grapeHist);

            _isLoadedFromSave = true;
            OnMarketUpdated?.Invoke();
        }

        public void ResetMarketState()
        {
            InitializeQuotes();
            JellyType[] types = JellyMetadata.MarketTypes;
            for (int i = 0; i < types.Length; i++)
            {
                _history[types[i]].Clear();
            }

            _hasManualTruckOverride = false;
            _isLoadedFromSave = false;
            _lastCheckedHourBucket = GetHourBucket(DateTime.Now);

            RefreshMarketPrices(initial: true, notifyRefreshEvent: false);
            UpdateTruckStateFromClock(DateTime.Now, forceNotify: true);
        }

        private void ApplyLoadedJellyState(JellyType type, float savedMultiplier, List<float> savedHistory)
        {
            float clampedMult = savedMultiplier > 0f
                ? RoundMultiplier(Mathf.Clamp(savedMultiplier, minMultiplier, maxMultiplier))
                : 1.0f;

            List<float> hist = _history[type];
            hist.Clear();

            if (savedHistory != null)
            {
                int start = Mathf.Max(0, savedHistory.Count - MaxHistoryCount);
                for (int i = start; i < savedHistory.Count; i++)
                {
                    hist.Add(RoundMultiplier(Mathf.Clamp(savedHistory[i], minMultiplier, maxMultiplier)));
                }
            }

            if (hist.Count == 0)
            {
                hist.Add(clampedMult);
            }

            _currentMultipliers[type] = clampedMult;
            float prev = hist.Count >= 2 ? hist[hist.Count - 2] : clampedMult;
            _previousMultipliers[type] = prev;
            _trends[type] = CalculateTrend(prev, clampedMult, hist.Count < 2);
        }

        private void AppendHistory(JellyType type, float multiplier)
        {
            if (!_history.TryGetValue(type, out List<float> list))
            {
                list = new List<float>(MaxHistoryCount);
                _history[type] = list;
            }

            list.Add(multiplier);
            while (list.Count > MaxHistoryCount)
            {
                list.RemoveAt(0);
            }
        }

        public List<float> GetHistoryCopy(JellyType type)
        {
            if (_history.TryGetValue(type, out List<float> list))
            {
                return new List<float>(list);
            }

            return new List<float>();
        }

        public string GetHistorySummaryText(JellyType type)
        {
            if (type == JellyType.Golden)
            {
                int normalPrice = GetCurrentUnitPrice(JellyType.Golden, includeTruckBonus: false);
                int bonusPrice = Mathf.Max(1, Mathf.RoundToInt(normalPrice * (1.0f + truckBonusRate)));
                return $"고정가 {normalPrice}골드 (트럭 시 {bonusPrice}골드)";
            }

            if (!_history.TryGetValue(type, out List<float> list) || list.Count == 0)
            {
                return "기록 없음";
            }

            string[] tokens = new string[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                tokens[i] = $"{list[i]:F1}x";
            }

            return $"최근5시: {string.Join(" → ", tokens)}";
        }

        public void ToggleGoldenTruckManual()
        {
            _hasManualTruckOverride = true;
            isTruckActive = !isTruckActive;
            OnTruckStateChanged?.Invoke(isTruckActive);
            OnMarketUpdated?.Invoke();
            Debug.Log($"[시세매니저] 황금 트럭 수동 전환 -> {(isTruckActive ? "등장 (+20% 보너스)" : "종료")}");
        }

        public float GetMultiplier(JellyType type)
        {
            if (type == JellyType.Golden)
            {
                return 1.0f;
            }

            return _currentMultipliers.TryGetValue(type, out float mult) ? mult : 1.0f;
        }

        public PriceTrend GetTrend(JellyType type)
        {
            return _trends.TryGetValue(type, out PriceTrend trend) ? trend : PriceTrend.Flat;
        }

        public string GetTrendSymbol(JellyType type)
        {
            switch (GetTrend(type))
            {
                case PriceTrend.Up: return "▲";
                case PriceTrend.Down: return "▼";
                default: return "-";
            }
        }

        public int GetCurrentUnitPrice(JellyType type, bool includeTruckBonus = true)
        {
            int basePrice = JellyMetadata.GetBasePrice(type);
            float mult = GetMultiplier(type);
            float truckMultiplier = (includeTruckBonus && isTruckActive) ? (1.0f + truckBonusRate) : 1.0f;
            return Mathf.Max(1, Mathf.RoundToInt(basePrice * mult * truckMultiplier));
        }

        public JellyMarketQuote GetQuote(JellyType type)
        {
            return new JellyMarketQuote
            {
                Type = type,
                Multiplier = GetMultiplier(type),
                PreviousMultiplier = _previousMultipliers.TryGetValue(type, out float prev) ? prev : 1.0f,
                Trend = GetTrend(type),
                BasePrice = JellyMetadata.GetBasePrice(type),
                UnitPrice = GetCurrentUnitPrice(type)
            };
        }

        public TimeSpan GetTimeUntilNextRefresh()
        {
            DateTime now = DateTime.Now;
            DateTime nextHour = GetHourBucket(now).AddHours(1);
            TimeSpan remaining = nextHour - now;
            return remaining.TotalSeconds > 0 ? remaining : TimeSpan.Zero;
        }

        private static PriceTrend CalculateTrend(float prev, float next, bool initial)
        {
            if (initial)
            {
                return PriceTrend.Flat;
            }

            if (next > prev + 0.005f)
            {
                return PriceTrend.Up;
            }

            if (next < prev - 0.005f)
            {
                return PriceTrend.Down;
            }

            return PriceTrend.Flat;
        }

        private static DateTime GetHourBucket(DateTime time)
        {
            return new DateTime(time.Year, time.Month, time.Day, time.Hour, 0, 0, time.Kind);
        }

        private static string FormatHourKey(DateTime time)
        {
            return time.ToString(HourKeyFormat);
        }

        private static float RoundMultiplier(float value)
        {
            return Mathf.Round(value * 100f) / 100f;
        }

        private void HandleDebugHotkeys()
        {
            if (WasF1Pressed())
            {
                Debug.Log("[시세매니저] [F1] 시세를 강제로 갱신했습니다.");
                RefreshMarketPrices();
            }

            if (WasF2Pressed())
            {
                Debug.Log("[시세매니저] [F2] 황금 트럭 상태를 강제로 전환했습니다.");
                ToggleGoldenTruckManual();
            }

            if (WasF3Pressed())
            {
                Debug.Log($"[시세매니저] [F3] 골드 +{debugGoldBonus:N0} 지급!");
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddGold(debugGoldBonus);
                }
            }
        }

        private static bool WasF1Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F1);
#else
            return false;
#endif
        }

        private static bool WasF2Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F2);
#else
            return false;
#endif
        }

        private static bool WasF3Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F3);
#else
            return false;
#endif
        }
    }
}
