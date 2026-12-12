using System;
using JellyMine.Cat;
using JellyMine.Grid;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JellyMine.Core
{
    public class DesktopInputWatcher : MonoBehaviour
    {
        public static DesktopInputWatcher Instance { get; private set; }

        [Header("연결 참조")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameManager gameManager;

        [Header("입력 누적 및 자리비움 설정")]
        [SerializeField] private int rewardInputThreshold = 100;
        [SerializeField] private float afkThresholdSeconds = 300f;
        [SerializeField] private float afkCheckInterval = 1.0f;
        [SerializeField] private float mouseDistancePerCount = 80f;

        public int CurrentInputCount { get; private set; }
        public int RewardInputThreshold => Mathf.Max(1, rewardInputThreshold);
        public float IdleSeconds { get; private set; }
        public bool IsAfk { get; private set; }

        public event Action<int, int> OnInputCountChanged;
        public event Action<bool> OnAfkStateChanged;

        private float _checkTimer;
        private bool _isForcedAfk;
        private float _afkInputIgnoreUntil;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        private uint _lastObservedInputTick;
        private bool _hasObservedWinTick;
#else
        private float _lastEditorInputTime;
        private Vector2 _lastMousePosition;
        private bool _hasLastMousePosition;
        private float _accumulatedMouseDistance;
#endif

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
            ResolveReferences();

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (TryReadWinLastInputTick(out uint tick, out float idleSec))
            {
                _lastObservedInputTick = tick;
                _hasObservedWinTick = true;
                IdleSeconds = idleSec;
            }
#else
            _lastEditorInputTime = Time.unscaledTime;
#endif

            OnInputCountChanged?.Invoke(CurrentInputCount, RewardInputThreshold);
        }

        private void Update()
        {
            if (WasF5Pressed())
            {
                TriggerTestAfk();
                return;
            }

            PollImmediateInputActivity();

            _checkTimer += Time.unscaledDeltaTime;
            if (_checkTimer >= afkCheckInterval)
            {
                _checkTimer -= afkCheckInterval;
                CheckAfkThreshold();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ResolveReferences()
        {
            if (gridManager == null)
            {
                gridManager = GridManager.Instance;
            }

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }
        }

        public void TriggerTestAfk()
        {
            _isForcedAfk = true;
            _afkInputIgnoreUntil = Time.unscaledTime + 0.45f;
            IdleSeconds = afkThresholdSeconds;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (TryReadWinLastInputTick(out uint tick, out _))
            {
                _lastObservedInputTick = tick;
                _hasObservedWinTick = true;
            }
#else
            _hasLastMousePosition = false;
#endif

            Debug.Log("[입력감지] [F5] 테스트 자리비움 발동! 고양이들이 딴짓을 시작합니다.");
            SetAfkState(true);
        }

        private void PollImmediateInputActivity()
        {
            if (Time.unscaledTime < _afkInputIgnoreUntil)
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if (TryReadWinLastInputTick(out uint ignoreTick, out _))
                {
                    _lastObservedInputTick = ignoreTick;
                    _hasObservedWinTick = true;
                }
#else
                if (TryGetPointerPosition(out Vector2 ignorePos))
                {
                    _lastMousePosition = ignorePos;
                    _hasLastMousePosition = true;
                }
#endif
                return;
            }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (TryReadWinLastInputTick(out uint currentTick, out float idleSec))
            {
                if (!_hasObservedWinTick)
                {
                    _lastObservedInputTick = currentTick;
                    _hasObservedWinTick = true;
                    return;
                }

                if (currentTick != _lastObservedInputTick)
                {
                    _lastObservedInputTick = currentTick;
                    IdleSeconds = idleSec;
                    HandleUserReturnedAndCountInput(1);
                }
            }
#else
            int inputDelta = 0;
            bool movedOrActed = false;

            if (WasAnyNonF5KeyPressed())
            {
                inputDelta += 1;
                movedOrActed = true;
            }

            if (WasAnyMouseButtonPressed())
            {
                inputDelta += 1;
                movedOrActed = true;
            }

            if (TryGetPointerPosition(out Vector2 currentPos))
            {
                if (_hasLastMousePosition)
                {
                    float dist = Vector2.Distance(currentPos, _lastMousePosition);
                    if (dist > 2.5f)
                    {
                        movedOrActed = true;
                        _accumulatedMouseDistance += dist;
                        while (_accumulatedMouseDistance >= mouseDistancePerCount)
                        {
                            _accumulatedMouseDistance -= mouseDistancePerCount;
                            inputDelta += 1;
                        }
                    }
                }

                _lastMousePosition = currentPos;
                _hasLastMousePosition = true;
            }

            if (movedOrActed)
            {
                _lastEditorInputTime = Time.unscaledTime;
                IdleSeconds = 0f;
                HandleUserReturnedAndCountInput(inputDelta);
            }
#endif
        }

        private void CheckAfkThreshold()
        {
            if (_isForcedAfk)
            {
                SetAfkState(true);
                return;
            }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (TryReadWinLastInputTick(out _, out float idleSec))
            {
                IdleSeconds = idleSec;
            }
#else
            IdleSeconds = Mathf.Max(0f, Time.unscaledTime - _lastEditorInputTime);
#endif

            if (!IsAfk && IdleSeconds >= afkThresholdSeconds)
            {
                Debug.Log($"[입력감지] {afkThresholdSeconds:F0}초 동안 입력이 없어 자리비움 상태로 전환합니다.");
                SetAfkState(true);
            }
        }

        private void HandleUserReturnedAndCountInput(int inputDelta)
        {
            if (IsAfk || _isForcedAfk)
            {
                _isForcedAfk = false;
                Debug.Log("[입력감지] 유저 복귀 감지! 고양이들이 화들짝 놀라 채굴로 복귀합니다.");
                SetAfkState(false);
            }

            if (inputDelta <= 0)
            {
                return;
            }

            CurrentInputCount += inputDelta;

            int threshold = RewardInputThreshold;
            while (CurrentInputCount >= threshold)
            {
                CurrentInputCount -= threshold;
                GrantInputAccumulationReward();
            }

            OnInputCountChanged?.Invoke(CurrentInputCount, threshold);
        }

        private void GrantInputAccumulationReward()
        {
            ResolveReferences();

            JellyType bonusType = gridManager != null
                ? gridManager.RollRandomJellyType()
                : JellyType.Strawberry;

            if (gameManager != null)
            {
                gameManager.AddJelly(bonusType, 1);
            }

            CatAgent luckyCat = gridManager != null ? gridManager.GetRandomActiveCat() : null;
            if (luckyCat != null)
            {
                luckyCat.TriggerBonusJellySparkle(bonusType);
                Debug.Log($"[입력감지] 입력 {RewardInputThreshold}회 누적 보상! '{luckyCat.name}'이(가) 반짝이며 {JellyMetadata.GetDisplayName(bonusType)} 젤리 1개를 획득했습니다.");
            }
            else
            {
                Debug.Log($"[입력감지] 입력 {RewardInputThreshold}회 누적 보상! {JellyMetadata.GetDisplayName(bonusType)} 젤리 1개를 획득했습니다.");
            }
        }

        private void SetAfkState(bool afk)
        {
            if (IsAfk == afk)
            {
                return;
            }

            IsAfk = afk;
            ResolveReferences();

            if (gridManager != null)
            {
                gridManager.NotifyAllCatsAfkState(IsAfk);
            }

            OnAfkStateChanged?.Invoke(IsAfk);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static bool TryReadWinLastInputTick(out uint tick, out float idleSeconds)
        {
            LASTINPUTINFO info = new LASTINPUTINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO))
            };

            if (GetLastInputInfo(ref info))
            {
                tick = info.dwTime;
                uint elapsedMs = unchecked((uint)Environment.TickCount - info.dwTime);
                idleSeconds = elapsedMs / 1000f;
                return true;
            }

            tick = 0;
            idleSeconds = 0f;
            return false;
        }
#endif

        private static bool WasF5Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F5);
#else
            return false;
#endif
        }

#if !(UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        private static bool WasAnyNonF5KeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null || !Keyboard.current.anyKey.wasPressedThisFrame)
            {
                return false;
            }

            return !Keyboard.current.f5Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.anyKeyDown && !Input.GetKeyDown(KeyCode.F5)
                && !Input.GetMouseButtonDown(0)
                && !Input.GetMouseButtonDown(1)
                && !Input.GetMouseButtonDown(2);
#else
            return false;
#endif
        }

        private static bool WasAnyMouseButtonPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null &&
                   (Mouse.current.leftButton.wasPressedThisFrame ||
                    Mouse.current.rightButton.wasPressedThisFrame ||
                    Mouse.current.middleButton.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
#else
            return false;
#endif
        }

        private static bool TryGetPointerPosition(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                pos = Mouse.current.position.ReadValue();
                return true;
            }

            pos = Vector2.zero;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            pos = Input.mousePosition;
            return true;
#else
            pos = Vector2.zero;
            return false;
#endif
        }
#endif
    }
}
