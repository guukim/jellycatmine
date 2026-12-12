using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JellyMine.Core
{
    public class ProductivityManager : MonoBehaviour
    {
        public static ProductivityManager Instance { get; private set; }

        [Header("뽀모도로 및 피버 설정")]
        [SerializeField] private float focusDurationSeconds = 25f * 60f;
        [SerializeField] private float feverDurationSeconds = 5f * 60f;
        [SerializeField] private float feverMiningSpeedMultiplier = 2.0f;
        [SerializeField, Range(0f, 1f)] private float feverGoldenDropBonus = 0.22f;

        [Header("오디오 슬롯 (클립은 인스펙터에서 자유롭게 교체)")]
        [SerializeField] private AudioSource bgmAudioSource;
        [SerializeField] private AudioSource rainAudioSource;

        public bool IsFocusRunning { get; private set; }
        public bool IsFeverActive { get; private set; }
        public float RemainingFocusSeconds { get; private set; }
        public float RemainingFeverSeconds { get; private set; }

        public bool IsBgmEnabled { get; private set; }
        public bool IsRainEnabled { get; private set; }

        public float MiningSpeedMultiplier => IsFeverActive ? feverMiningSpeedMultiplier : 1.0f;
        public float GoldenDropBonus => IsFeverActive ? feverGoldenDropBonus : 0.0f;

        public event Action OnProductivityStateChanged;
        public event Action OnAudioStateChanged;

        private float _uiNotifyTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RemainingFocusSeconds = focusDurationSeconds;
            RemainingFeverSeconds = 0f;
            ConfigureAudioSource(bgmAudioSource);
            ConfigureAudioSource(rainAudioSource);
        }

        private void Update()
        {
            if (WasF6Pressed())
            {
                Debug.Log("[집중타이머] [F6] 테스트 집중 완료! 5분간 피버 모드(채굴 2배 + 황금 확률 상승)를 발동합니다.");
                CompleteFocusAndStartFever();
            }

            bool stateDirty = false;

            if (IsFeverActive)
            {
                RemainingFeverSeconds -= Time.unscaledDeltaTime;
                if (RemainingFeverSeconds <= 0f)
                {
                    RemainingFeverSeconds = 0f;
                    IsFeverActive = false;
                    Debug.Log("[집중타이머] 피버 모드가 종료되었습니다. 다시 집중을 시작할 수 있습니다.");
                    stateDirty = true;
                }
            }
            else if (IsFocusRunning)
            {
                RemainingFocusSeconds -= Time.unscaledDeltaTime;
                if (RemainingFocusSeconds <= 0f)
                {
                    CompleteFocusAndStartFever();
                    return;
                }
            }

            if (stateDirty)
            {
                OnProductivityStateChanged?.Invoke();
            }
            else if (IsFocusRunning || IsFeverActive)
            {
                _uiNotifyTimer += Time.unscaledDeltaTime;
                if (_uiNotifyTimer >= 0.5f)
                {
                    _uiNotifyTimer = 0f;
                    OnProductivityStateChanged?.Invoke();
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ToggleFocusTimer()
        {
            if (IsFeverActive)
            {
                Debug.Log("[집중타이머] 현재 피버 모드가 진행 중입니다!");
                return;
            }

            IsFocusRunning = !IsFocusRunning;
            if (RemainingFocusSeconds <= 0f)
            {
                RemainingFocusSeconds = focusDurationSeconds;
            }

            Debug.Log(IsFocusRunning
                ? "[집중타이머] 25분 집중 타이머를 시작했습니다."
                : "[집중타이머] 집중 타이머를 일시정지했습니다.");

            OnProductivityStateChanged?.Invoke();
        }

        public void CompleteFocusAndStartFever()
        {
            IsFocusRunning = false;
            RemainingFocusSeconds = focusDurationSeconds;
            IsFeverActive = true;
            RemainingFeverSeconds = feverDurationSeconds;
            _uiNotifyTimer = 0f;
            OnProductivityStateChanged?.Invoke();
        }

        public void ToggleBgm()
        {
            IsBgmEnabled = !IsBgmEnabled;
            ApplyAudioPlayback(bgmAudioSource, IsBgmEnabled, "Lo-fi BGM");
            OnAudioStateChanged?.Invoke();
        }

        public void ToggleRain()
        {
            IsRainEnabled = !IsRainEnabled;
            ApplyAudioPlayback(rainAudioSource, IsRainEnabled, "빗소리 환경음");
            OnAudioStateChanged?.Invoke();
        }

        public string GetFormattedTimerText()
        {
            float seconds = IsFeverActive ? RemainingFeverSeconds : RemainingFocusSeconds;
            TimeSpan ts = TimeSpan.FromSeconds(Mathf.CeilToInt(Mathf.Max(0f, seconds)));
            return $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        }

        private static void ConfigureAudioSource(AudioSource source)
        {
            if (source == null)
            {
                return;
            }

            source.loop = true;
            source.playOnAwake = false;
        }

        private static void ApplyAudioPlayback(AudioSource source, bool enabled, string label)
        {
            if (source == null)
            {
                Debug.LogWarning($"[오디오] {label} AudioSource가 연결되어 있지 않습니다.");
                return;
            }

            if (enabled)
            {
                if (source.clip != null)
                {
                    source.Play();
                    Debug.Log($"[오디오] {label} 켜짐");
                }
                else
                {
                    Debug.Log($"[오디오] {label} 켜짐 (인스펙터에서 오디오 클립을 연결하면 바로 재생됩니다.)");
                }
            }
            else
            {
                source.Pause();
                Debug.Log($"[오디오] {label} 꺼짐");
            }
        }

        private static bool WasF6Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F6);
#else
            return false;
#endif
        }
    }
}
