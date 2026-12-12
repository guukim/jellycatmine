using System.Collections;
using System.Collections.Generic;
using JellyMine.Core;
using JellyMine.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace JellyMine.Cat
{
    public enum CatState
    {
        Idle = 0,
        MoveToOre = 1,
        Mining = 2,
        Slacking = 3,
        Startled = 4,
        Stunned = 5,
        Bounced = 6,
        MoveToCushion = 7,
        Sleep = 8
    }

    [RequireComponent(typeof(SpriteRenderer))]
    public class CatAgent : MonoBehaviour
    {
        [Header("고양이 개성")]
        [SerializeField] private CatType catType = CatType.Cheese;

        [Header("연결 참조")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject statusBubbleRoot;
        [SerializeField] private Text statusBubbleText;
        [SerializeField] private Canvas statusBubbleCanvas;

        [Header("이동 및 채굴 설정")]
        [SerializeField] private float moveSpeed = 2.6f;
        [SerializeField] private float miningPower = 1.0f;
        [SerializeField] private float stopDistance = 0.20f;
        [SerializeField] private float idleSearchInterval = 0.25f;
        [SerializeField] private float startledDuration = 0.8f;
        [SerializeField] private float footStandOffsetY = 0.02f;

        [Header("개성 및 데코 상호작용 수치")]
        [SerializeField, Range(0f, 1f)] private float calicoEatChance = 0.10f;
        [SerializeField] private float calicoBuffDuration = 10f;
        [SerializeField, Range(0f, 1f)] private float blackDynamiteChance = 0.15f;
        [SerializeField] private float blackStunDuration = 3.0f;
        [SerializeField, Range(0f, 1f)] private float trampolineTriggerChance = 0.45f;
        [SerializeField] private float trampolineCheckInterval = 0.30f;
        [SerializeField] private float trampolineCooldown = 6.0f;
        [SerializeField] private float bounceDuration = 0.90f;
        [SerializeField] private float cushionSleepDuration = 5.0f;
        [SerializeField] private float catnipBuffDuration = 15.0f;

        private SpriteRenderer _spriteRenderer;
        private GridCell _targetCell;
        private GridCell _targetCushionCell;
        private float _searchTimer;
        private float _animTimer;
        private float _startledTimer;
        private float _sparkleTimer;
        private float _stunTimer;
        private float _bubbleAutoHideTimer;

        // 개성 버프 및 피로도 / 데코 상태
        private float _calicoBuffTimer;
        private float _catnipBuffTimer;
        private int _fatigueCount;
        private int _fatigueThreshold;
        private float _sleepTimer;
        private float _trampolineCheckTimer;
        private float _trampolineCooldownTimer;
        private float _bounceElapsed;
        private Vector3 _bounceOriginPos;
        private bool _bounceRewardGranted;

        private Vector3 _baseScale;
        private Color _baseColor = Color.white;
        private Font _runtimeOsFont;
        private bool _registeredInGrid;

        public CatType Type => catType;
        public CatState CurrentState { get; private set; } = CatState.Idle;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
            if (_spriteRenderer != null)
            {
                _baseColor = _spriteRenderer.color;
            }

            _fatigueThreshold = Random.Range(3, 5);
            ApplyBubbleFont();
            HideBubble();
        }

        public void ConfigureRuntime(
            CatType type,
            GridManager grid,
            GameManager gm,
            GameObject bubbleRoot,
            Text bubbleText,
            Canvas bubbleCanvas,
            Color baseCoatColor)
        {
            catType = type;
            gridManager = grid;
            gameManager = gm;
            statusBubbleRoot = bubbleRoot;
            statusBubbleText = bubbleText;
            statusBubbleCanvas = bubbleCanvas;
            _baseColor = baseCoatColor;

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _baseColor;
            }

            _baseScale = transform.localScale;
            ApplyBubbleFont();
            HideBubble();
        }

        private void Start()
        {
            if (gridManager == null)
            {
                gridManager = GridManager.Instance;
            }

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            if (gridManager != null)
            {
                if (!gridManager.TryRegisterCat(this))
                {
                    gameObject.SetActive(false);
                    return;
                }

                _registeredInGrid = true;
            }

            UpdateIsoSortingOrder();

            if (DesktopInputWatcher.Instance != null && DesktopInputWatcher.Instance.IsAfk)
            {
                EnterSlacking();
            }
        }

        private void Update()
        {
            UpdateTimers();
            UpdateIsoSortingOrder();
            UpdateSparkleEffect();

            switch (CurrentState)
            {
                case CatState.Idle:
                    UpdateIdle();
                    break;
                case CatState.MoveToOre:
                    UpdateMoveToOre();
                    break;
                case CatState.Mining:
                    UpdateMining();
                    break;
                case CatState.Slacking:
                    UpdateSlacking();
                    break;
                case CatState.Startled:
                    UpdateStartled();
                    break;
                case CatState.Stunned:
                    UpdateStunned();
                    break;
                case CatState.Bounced:
                    UpdateBounced();
                    break;
                case CatState.MoveToCushion:
                    UpdateMoveToCushion();
                    break;
                case CatState.Sleep:
                    UpdateSleep();
                    break;
            }
        }

        private void OnDisable()
        {
            ReleaseTargetCell();
            ReleaseCushionCell();
        }

        private void OnDestroy()
        {
            ReleaseTargetCell();
            ReleaseCushionCell();
            if (_registeredInGrid && gridManager != null)
            {
                gridManager.UnregisterCat(this);
                _registeredInGrid = false;
            }
        }

        private void UpdateTimers()
        {
            if (_calicoBuffTimer > 0f)
            {
                _calicoBuffTimer = Mathf.Max(0f, _calicoBuffTimer - Time.deltaTime);
            }

            if (_catnipBuffTimer > 0f)
            {
                _catnipBuffTimer = Mathf.Max(0f, _catnipBuffTimer - Time.deltaTime);
            }

            if (_trampolineCooldownTimer > 0f)
            {
                _trampolineCooldownTimer = Mathf.Max(0f, _trampolineCooldownTimer - Time.deltaTime);
            }

            if (_bubbleAutoHideTimer > 0f)
            {
                _bubbleAutoHideTimer -= Time.deltaTime;
                if (_bubbleAutoHideTimer <= 0f && !IsPersistentBubbleState())
                {
                    HideBubble();
                }
            }
        }

        private bool IsPersistentBubbleState()
        {
            return CurrentState == CatState.Slacking ||
                   CurrentState == CatState.Startled ||
                   CurrentState == CatState.Stunned ||
                   CurrentState == CatState.Bounced ||
                   CurrentState == CatState.Sleep;
        }

        public void EnterSlacking()
        {
            if (CurrentState == CatState.Slacking)
            {
                return;
            }

            if (CurrentState == CatState.Bounced)
            {
                transform.position = _bounceOriginPos;
            }

            ReleaseTargetCell();
            ReleaseCushionCell();
            _animTimer = 0f;
            CurrentState = CatState.Slacking;
            ShowBubble("zzZ", new Color(0.75f, 0.85f, 1.0f, 1f));
        }

        public void TriggerStartledRecovery()
        {
            if (CurrentState != CatState.Slacking && CurrentState != CatState.Startled)
            {
                return;
            }

            ReleaseTargetCell();
            ReleaseCushionCell();
            _animTimer = 0f;
            _startledTimer = startledDuration;
            CurrentState = CatState.Startled;
            ShowBubble("!", new Color(1.0f, 0.35f, 0.30f, 1f));
        }

        public void TriggerBonusJellySparkle(JellyType bonusType)
        {
            _sparkleTimer = 0.75f;
            if (!IsPersistentBubbleState())
            {
                ShowTemporaryBubble($"★{JellyMetadata.GetDisplayName(bonusType)}+1", new Color(1.0f, 0.88f, 0.25f, 1f), 1.0f);
            }
        }

        private void UpdateIdle()
        {
            ResetVisualTransform();

            _searchTimer -= Time.deltaTime;
            if (_searchTimer > 0f)
            {
                return;
            }

            _searchTimer = idleSearchInterval;

            if (gridManager == null)
            {
                gridManager = GridManager.Instance;
            }

            if (gridManager == null)
            {
                return;
            }

            // 채굴 피로도 누적(3~4회) 시 빈 캣닙 방석으로 이동해 꿀잠!
            if (_fatigueCount >= _fatigueThreshold &&
                gridManager.TryReserveAvailableCatnipCushion(transform.position, out GridCell cushionCell))
            {
                _targetCushionCell = cushionCell;
                _animTimer = 0f;
                CurrentState = CatState.MoveToCushion;
                return;
            }

            if (gridManager.TryReserveNearestAvailableOre(transform.position, out GridCell cell))
            {
                _targetCell = cell;
                CurrentState = CatState.MoveToOre;
            }
        }

        private void UpdateMoveToOre()
        {
            if (!IsTargetValid())
            {
                CancelTargetAndReturnIdle();
                return;
            }

            if (TryTriggerTrampolineWhileMoving())
            {
                return;
            }

            Vector3 targetPos = _targetCell.WorldPosition + new Vector3(0f, footStandOffsetY, 0f);
            if (MoveTowardPosition(targetPos))
            {
                _animTimer = 0f;
                ResetVisualTransform();
                CurrentState = CatState.Mining;
            }
        }

        private void UpdateMoveToCushion()
        {
            if (_targetCushionCell == null || _targetCushionCell.CurrentDeco == null)
            {
                ReleaseCushionCell();
                ResetVisualTransform();
                CurrentState = CatState.Idle;
                return;
            }

            if (TryTriggerTrampolineWhileMoving())
            {
                return;
            }

            Vector3 targetPos = _targetCushionCell.WorldPosition + new Vector3(0f, footStandOffsetY, 0f);
            if (MoveTowardPosition(targetPos))
            {
                _animTimer = 0f;
                _sleepTimer = cushionSleepDuration;
                ResetVisualTransform();
                CurrentState = CatState.Sleep;
                ShowBubble("Zzz", new Color(0.62f, 0.96f, 0.74f, 1f));
            }
        }

        private bool MoveTowardPosition(Vector3 targetPos)
        {
            Vector3 currentPos = transform.position;
            Vector3 delta = targetPos - currentPos;

            if (Mathf.Abs(delta.x) > 0.01f && _spriteRenderer != null)
            {
                _spriteRenderer.flipX = delta.x < 0f;
            }

            float feverMoveBonus = ProductivityManager.Instance != null && ProductivityManager.Instance.IsFeverActive
                ? 1.35f
                : 1.0f;
            float catnipMoveBonus = _catnipBuffTimer > 0f ? 1.5f : 1.0f;

            Vector3 nextPos = Vector3.MoveTowards(
                currentPos,
                targetPos,
                moveSpeed * feverMoveBonus * catnipMoveBonus * Time.deltaTime);
            transform.position = nextPos;

            _animTimer += Time.deltaTime * 12f * catnipMoveBonus;
            float hop = 1f + Mathf.Abs(Mathf.Sin(_animTimer)) * 0.09f;
            transform.localScale = new Vector3(_baseScale.x, _baseScale.y * hop, _baseScale.z);

            return (targetPos - nextPos).sqrMagnitude <= stopDistance * stopDistance;
        }

        private bool TryTriggerTrampolineWhileMoving()
        {
            if (_trampolineCooldownTimer > 0f || gridManager == null)
            {
                return false;
            }

            _trampolineCheckTimer -= Time.deltaTime;
            if (_trampolineCheckTimer > 0f)
            {
                return false;
            }

            _trampolineCheckTimer = trampolineCheckInterval;

            if (!gridManager.TryGetNearbyTrampoline(transform.position, 0.58f, out GridCell trampCell))
            {
                return false;
            }

            _trampolineCooldownTimer = trampolineCooldown;
            if (Random.value > trampolineTriggerChance)
            {
                return false;
            }

            ReleaseTargetCell();
            ReleaseCushionCell();

            if (trampCell.CurrentDeco != null)
            {
                trampCell.CurrentDeco.PlayBounceReaction();
            }

            _bounceOriginPos = trampCell.WorldPosition + new Vector3(0f, footStandOffsetY, 0f);
            transform.position = _bounceOriginPos;
            _bounceElapsed = 0f;
            _bounceRewardGranted = false;
            CurrentState = CatState.Bounced;
            ShowBubble("보잉~", new Color(1.0f, 0.88f, 0.30f, 1f));
            return true;
        }

        private void UpdateBounced()
        {
            _bounceElapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(_bounceElapsed / Mathf.Max(0.1f, bounceDuration));

            float arcHeight = Mathf.Sin(progress * Mathf.PI) * 1.65f;
            transform.position = _bounceOriginPos + new Vector3(0f, arcHeight, 0f);

            float stretch = 1f + Mathf.Sin(progress * Mathf.PI) * 0.22f;
            transform.localScale = new Vector3(_baseScale.x * (2f - stretch), _baseScale.y * stretch, _baseScale.z);
            transform.localRotation = Quaternion.Euler(0f, 0f, progress * 360f);

            if (!_bounceRewardGranted && progress >= 0.5f)
            {
                _bounceRewardGranted = true;
                GrantTrampolineCeilingReward();
            }

            if (progress >= 1.0f)
            {
                transform.position = _bounceOriginPos;
                ResetVisualTransform();
                HideBubble();
                _searchTimer = 0.1f;
                CurrentState = CatState.Idle;
            }
        }

        private void GrantTrampolineCeilingReward()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            int bonusCount = Random.Range(1, 3); // 1~2개
            for (int i = 0; i < bonusCount; i++)
            {
                JellyType type = gridManager != null ? gridManager.RollRandomJellyType() : JellyType.Strawberry;
                if (gameManager != null)
                {
                    gameManager.AddJelly(type, 1);
                }
            }

            ShowBubble($"보잉~ +{bonusCount}!", new Color(1.0f, 0.90f, 0.30f, 1f));
            Debug.Log($"[푸딩트램펄린] '{name}'이(가) 천장까지 튕겨 올라 보너스 젤리 {bonusCount}개를 획득했습니다!");
        }

        private void UpdateSleep()
        {
            if (_targetCushionCell == null || _targetCushionCell.CurrentDeco == null)
            {
                ReleaseCushionCell();
                HideBubble();
                ResetVisualTransform();
                CurrentState = CatState.Idle;
                return;
            }

            _sleepTimer -= Time.deltaTime;
            _animTimer += Time.deltaTime * 2.5f;
            float breathe = 1f + Mathf.Sin(_animTimer) * 0.05f;
            transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            transform.localScale = new Vector3(_baseScale.x * 1.06f, _baseScale.y * 0.80f * breathe, _baseScale.z);

            if (_sleepTimer <= 0f)
            {
                ReleaseCushionCell();
                _fatigueCount = 0;
                _fatigueThreshold = Random.Range(3, 5);
                _catnipBuffTimer = catnipBuffDuration;
                _sparkleTimer = 0.6f;

                ResetVisualTransform();
                ShowTemporaryBubble("개운! x1.5", new Color(0.55f, 0.98f, 0.72f, 1f), 1.4f);
                Debug.Log($"[캣닙방석] '{name}'이(가) 5초 꿀잠 후 15초간 이동/채굴 속도 1.5배 버프를 얻었습니다!");
                _searchTimer = 0f;
                CurrentState = CatState.Idle;
            }
        }

        private void UpdateMining()
        {
            if (!IsTargetValid())
            {
                CancelTargetAndReturnIdle();
                return;
            }

            float speedMultiplier = GetEffectiveMiningMultiplier();

            _animTimer += Time.deltaTime * 16f * speedMultiplier;
            float tilt = Mathf.Sin(_animTimer) * 11f;
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

            bool depleted = _targetCell.CurrentOre.ApplyMining(miningPower * speedMultiplier * Time.deltaTime);
            if (!depleted)
            {
                return;
            }

            GridCell minedCell = _targetCell;
            JellyType minedType = minedCell.CurrentOre.Type;
            _targetCell = null;
            _fatigueCount += 1;

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            // 1. 깜장이(폭탄마): 15% 확률로 다이너마이트 발동 -> 3x3 일괄 채굴 + 3초 기절
            if (catType == CatType.Black && Random.value < blackDynamiteChance)
            {
                TriggerBlackDynamite(minedCell);
                return;
            }

            // 2. 삼색이(먹보): 10% 확률로 젤리를 먹어치움 -> 10초 채굴 2배 버프
            if (catType == CatType.Calico && Random.value < calicoEatChance)
            {
                if (gridManager != null)
                {
                    gridManager.ConsumeOre(minedCell);
                }

                _calicoBuffTimer = calicoBuffDuration;
                _sparkleTimer = 0.7f;
                ResetVisualTransform();
                ShowTemporaryBubble("냠!", new Color(1.0f, 0.72f, 0.42f, 1f), 1.4f);
                Debug.Log($"[삼색이] '{name}'이(가) {JellyMetadata.GetDisplayName(minedType)} 젤리를 냠! 먹어치우고 10초간 채굴 속도 2배가 되었습니다.");
                _searchTimer = 0f;
                CurrentState = CatState.Idle;
                return;
            }

            // 3. 기본 수확
            if (gameManager != null)
            {
                gameManager.AddJelly(minedType, 1);
            }

            if (gridManager != null)
            {
                gridManager.ConsumeOre(minedCell);
            }

            _searchTimer = 0f;
            ResetVisualTransform();
            CurrentState = CatState.Idle;
        }

        private void TriggerBlackDynamite(GridCell centerCell)
        {
            int count = 0;
            if (gridManager != null)
            {
                List<JellyType> harvested = gridManager.HarvestOresInArea(centerCell.X, centerCell.Y, 1);
                count = harvested.Count;
                for (int i = 0; i < harvested.Count; i++)
                {
                    if (gameManager != null)
                    {
                        gameManager.AddJelly(harvested[i], 1);
                    }
                }
            }

            StartCoroutine(PlayCameraShake(0.24f, 0.09f));

            _stunTimer = blackStunDuration;
            _animTimer = 0f;
            CurrentState = CatState.Stunned;
            ShowBubble("펑!", new Color(1.0f, 0.40f, 0.20f, 1f));
            Debug.Log($"[깜장이] '{name}'의 다이너마이트 발동! 주변 3x3 광석 {count}개를 즉시 채굴하고 3초간 기절합니다.");
        }

        private void UpdateStunned()
        {
            _stunTimer -= Time.deltaTime;
            _animTimer += Time.deltaTime * 22f;

            // 초반 0.45초는 "펑!", 이후 "으악.." 표시
            if (_stunTimer <= blackStunDuration - 0.45f && statusBubbleText != null && statusBubbleText.text != "으악..")
            {
                ShowBubble("으악..", new Color(0.85f, 0.78f, 1.0f, 1f));
            }

            float wobble = Mathf.Sin(_animTimer) * 16f;
            transform.localRotation = Quaternion.Euler(0f, 0f, wobble);
            transform.localScale = new Vector3(_baseScale.x * 1.05f, _baseScale.y * 0.85f, _baseScale.z);

            if (_stunTimer <= 0f)
            {
                HideBubble();
                ResetVisualTransform();
                _searchTimer = 0f;
                CurrentState = CatState.Idle;
            }
        }

        private IEnumerator PlayCameraShake(float duration, float magnitude)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                yield break;
            }

            Vector3 origin = new Vector3(0f, 0f, cam.transform.position.z);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float damp = 1f - (elapsed / duration);
                float ox = Random.Range(-1f, 1f) * magnitude * damp;
                float oy = Random.Range(-1f, 1f) * magnitude * damp;
                cam.transform.position = origin + new Vector3(ox, oy, 0f);
                yield return null;
            }

            cam.transform.position = origin;
        }

        private float GetEffectiveMiningMultiplier()
        {
            float pickaxeMult = gameManager != null ? gameManager.PickaxeMiningMultiplier : 1.0f;
            float feverMult = ProductivityManager.Instance != null ? ProductivityManager.Instance.MiningSpeedMultiplier : 1.0f;
            float personalityMult = catType == CatType.Black ? 0.8f : 1.0f;
            float calicoMult = _calicoBuffTimer > 0f ? 2.0f : 1.0f;
            float catnipMult = _catnipBuffTimer > 0f ? 1.5f : 1.0f;

            return pickaxeMult * feverMult * personalityMult * calicoMult * catnipMult;
        }

        private void UpdateSlacking()
        {
            _animTimer += Time.deltaTime * 2.2f;
            float breathe = 1f + Mathf.Sin(_animTimer) * 0.04f;
            transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            transform.localScale = new Vector3(_baseScale.x * 1.08f, _baseScale.y * 0.72f * breathe, _baseScale.z);
        }

        private void UpdateStartled()
        {
            _startledTimer -= Time.deltaTime;
            _animTimer += Time.deltaTime * 28f;

            float progress = 1f - Mathf.Clamp01(_startledTimer / Mathf.Max(0.01f, startledDuration));
            float jumpScaleY = 1f + Mathf.Sin(progress * Mathf.PI) * 0.25f;
            float shakeZ = Mathf.Sin(_animTimer) * 12f;

            transform.localRotation = Quaternion.Euler(0f, 0f, shakeZ);
            transform.localScale = new Vector3(_baseScale.x * 0.94f, _baseScale.y * jumpScaleY, _baseScale.z);

            if (_startledTimer <= 0f)
            {
                HideBubble();
                ResetVisualTransform();
                _searchTimer = 0f;
                CurrentState = CatState.Idle;
            }
        }

        private void UpdateSparkleEffect()
        {
            if (_sparkleTimer <= 0f)
            {
                return;
            }

            _sparkleTimer -= Time.deltaTime;
            if (_spriteRenderer != null)
            {
                if (_sparkleTimer > 0f)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(_sparkleTimer * 36f);
                    _spriteRenderer.color = Color.Lerp(_baseColor, new Color(1.0f, 0.96f, 0.55f, 1f), flash);
                }
                else
                {
                    _spriteRenderer.color = _baseColor;
                }
            }
        }

        private void UpdateIsoSortingOrder()
        {
            if (_spriteRenderer == null || gridManager == null)
            {
                return;
            }

            Vector3 refPos = CurrentState == CatState.Bounced ? _bounceOriginPos : transform.position;
            int order = gridManager.GetIsoSortingOrderForWorld(refPos, 2);
            if (CurrentState == CatState.Bounced)
            {
                order += 30;
            }

            _spriteRenderer.sortingOrder = order;

            if (statusBubbleCanvas != null)
            {
                statusBubbleCanvas.sortingOrder = order + 10;
            }
        }

        private void ApplyBubbleFont()
        {
            if (statusBubbleText == null)
            {
                return;
            }

            _runtimeOsFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "NanumGothic", "Segoe UI", "Arial" },
                15);

            if (_runtimeOsFont != null)
            {
                statusBubbleText.font = _runtimeOsFont;
            }
        }

        private void ShowBubble(string message, Color textColor)
        {
            _bubbleAutoHideTimer = 0f;
            if (statusBubbleRoot != null)
            {
                statusBubbleRoot.SetActive(true);
            }

            if (statusBubbleText != null)
            {
                statusBubbleText.text = message;
                statusBubbleText.color = textColor;
            }
        }

        private void ShowTemporaryBubble(string message, Color textColor, float duration)
        {
            ShowBubble(message, textColor);
            _bubbleAutoHideTimer = duration;
        }

        private void HideBubble()
        {
            _bubbleAutoHideTimer = 0f;
            if (statusBubbleRoot != null)
            {
                statusBubbleRoot.SetActive(false);
            }
        }

        private bool IsTargetValid()
        {
            return _targetCell != null && _targetCell.CurrentOre != null;
        }

        private void CancelTargetAndReturnIdle()
        {
            ReleaseTargetCell();
            ResetVisualTransform();
            CurrentState = CatState.Idle;
        }

        private void ReleaseTargetCell()
        {
            if (_targetCell != null)
            {
                if (gridManager != null)
                {
                    gridManager.ReleaseReservation(_targetCell);
                }
                else
                {
                    _targetCell.ReleaseReservation();
                }

                _targetCell = null;
            }
        }

        private void ReleaseCushionCell()
        {
            if (_targetCushionCell != null)
            {
                if (gridManager != null)
                {
                    gridManager.ReleaseDecoOccupation(_targetCushionCell);
                }
                else
                {
                    _targetCushionCell.isDecoOccupied = false;
                }

                _targetCushionCell = null;
            }
        }

        private void ResetVisualTransform()
        {
            transform.localRotation = Quaternion.identity;
            if (_baseScale != Vector3.zero)
            {
                transform.localScale = _baseScale;
            }
        }
    }
}
