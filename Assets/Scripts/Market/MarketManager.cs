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

        [Header("Market Configuration")]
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

        private float _checkTimer;
        private DateTime _lastCheckedHourBucket;
        private bool _hasManualTruckOverride;

        public event Action OnMarketUpdated;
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
            _lastCheckedHourBucket = GetHourBucket(now);

            RefreshMarketPrices(initial: true);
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
                RefreshMarketPrices(initial: false);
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
            RefreshMarketPrices(initial: false);
        }

        private void RefreshMarketPrices(bool initial)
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

                if (initial)
                {
                    _trends[type] = PriceTrend.Flat;
                }
                else if (next > prev + 0.005f)
                {
                    _trends[type] = PriceTrend.Up;
                }
                else if (next < prev - 0.005f)
                {
                    _trends[type] = PriceTrend.Down;
                }
                else
                {
                    _trends[type] = PriceTrend.Flat;
                }
            }

            OnMarketUpdated?.Invoke();
            Debug.Log(
                $"[MarketManager] Prices updated | " +
                $"Strawberry: x{_currentMultipliers[JellyType.Strawberry]:F2}, " +
                $"Lemon: x{_currentMultipliers[JellyType.Lemon]:F2}, " +
                $"Grape: x{_currentMultipliers[JellyType.Grape]:F2}");
        }

        public void ToggleGoldenTruckManual()
        {
            _hasManualTruckOverride = true;
            isTruckActive = !isTruckActive;
            OnTruckStateChanged?.Invoke(isTruckActive);
            OnMarketUpdated?.Invoke();
            Debug.Log($"[MarketManager] Golden Truck manually toggled -> {(isTruckActive ? "ACTIVE (+20%)" : "INACTIVE")}");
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

        private static DateTime GetHourBucket(DateTime time)
        {
            return new DateTime(time.Year, time.Month, time.Day, time.Hour, 0, 0, time.Kind);
        }

        private static float RoundMultiplier(float value)
        {
            return Mathf.Round(value * 100f) / 100f;
        }

        private void HandleDebugHotkeys()
        {
            if (WasF1Pressed())
            {
                Debug.Log("[MarketManager] [F1] Force market refresh.");
                RefreshMarketPrices();
            }

            if (WasF2Pressed())
            {
                Debug.Log("[MarketManager] [F2] Force Golden Truck toggle.");
                ToggleGoldenTruckManual();
            }

            if (WasF3Pressed())
            {
                Debug.Log($"[MarketManager] [F3] Add +{debugGoldBonus} Gold.");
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
