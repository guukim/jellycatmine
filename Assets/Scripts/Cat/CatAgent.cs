using System.Collections;
using JellyMine.Core;
using JellyMine.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace JellyMine.Cat
{
    public enum CatState
    {
        Idle = 0,
        MoveToVein = 1,
        Mining = 2,
        CarryToCart = 3,
        Deposit = 4,
        Slacking = 5,
        Startled = 6,
        Stunned = 7,
        MoveToDeco = 8,
        Sleep = 9,
        Bounced = 10,
        EatingSnack = 11,
        MoveToLoaf = 12,
        Loaf = 13
    }

    public class CatAgent : MonoBehaviour
    {
        private const float BreathAngularSpeed = (Mathf.PI * 2f) / 1.5f; // 약 1.5초 호흡 주기

        [Header("고양이 개성")]
        [SerializeField] private CatType catType = CatType.Cheese;

        [Header("연결 참조")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Transform visualTransform;
        [SerializeField] private SpriteRenderer visualSpriteRenderer;
        [SerializeField] private GameObject statusBubbleRoot;
        [SerializeField] private Text statusBubbleText;
        [SerializeField] private Canvas statusBubbleCanvas;
        [SerializeField] private SpriteRenderer carriedJellyRenderer;

        [Header("이동 및 채굴 설정")]
        [SerializeField] private float moveSpeed = 2.6f;
        [SerializeField] private float miningDuration = 1.6f;
        [SerializeField] private float depositDuration = 0.25f;
        [SerializeField] private float stopDistance = 0.20f;
        [SerializeField] private float idleSearchInterval = 0.20f;
        [SerializeField] private float startledDuration = 0.8f;
        [SerializeField] private float footStandOffsetY = 0.02f;

        [Header("개성 및 일상 루틴 수치")]
        [SerializeField, Range(0f, 1f)] private float baseGoldenBonusChance = 0.05f;
        [SerializeField, Range(0f, 1f)] private float feverGoldenBonusChance = 0.15f;
        [SerializeField, Range(0f, 1f)] private float calicoEatChance = 0.10f;
        [SerializeField] private float calicoBuffDuration = 10.0f;
        [SerializeField, Range(0f, 1f)] private float blackDynamiteChance = 0.15f;
        [SerializeField] private float blackPreExplosionShakeDuration = 0.36f;
        [SerializeField] private float blackStunDuration = 3.0f;
        [SerializeField] private float cushionSleepDuration = 4.5f;
        [SerializeField] private float catnipBuffDuration = 15.0f;
        [SerializeField] private float trampolinePlayDuration = 4.0f;
        [SerializeField] private float snackEatDuration = 4.5f;
        [SerializeField] private float loafRestDuration = 4.0f;

        private GridCell _targetVeinCell;
        private Vector3 _veinStandOffset;
        private GridCell _targetDecoCell;
        private GridCell _targetLoafCell;

        private float _searchTimer;
        private float _motionTimer;
        private float _miningElapsed;
        private bool _pendingBlackDynamite;
        private float _depositTimer;
        private float _startledTimer;
        private float _sparkleTimer;
        private float _stunTimer;
        private float _routineTimer;
        private float _bubbleAutoHideTimer;

        // 운반 중인 젤리 데이터
        private JellyType _carriedJellyType;
        private int _carriedAmount;
        private bool _hasGoldenBonus;

        // 개성 버프 및 일상 루틴 피로도
        private float _calicoBuffTimer;
        private float _catnipBuffTimer;
        private int _snackBonusCharges;
        private int _workCount;
        private int _routineThreshold;
        private int _lastBounceCycle;

        // 비주얼 자식 Transform 기본값 캐시
        private Vector3 _visualBaseLocalPos = Vector3.zero;
        private Vector3 _visualBaseLocalScale = Vector3.one;
        private Vector3 _carryBaseLocalPos = new Vector3(0f, 1.08f, 0f);
        private Vector3 _carryBaseLocalScale = new Vector3(0.46f, 0.46f, 1f);
        private Color _baseColor = Color.white;
        private Font _runtimeOsFont;
        private bool _registeredInGrid;

        public CatType Type => catType;
        public CatState CurrentState { get; private set; } = CatState.Idle;

        private void Awake()
        {
            EnsureVisualSetup();
            CacheBaseVisualTransforms();

            _routineThreshold = Random.Range(2, 4);
            ApplyBubbleFont();
            HideBubble();
            HideCarriedJelly();
        }

        public void ConfigureRuntime(
            CatType type,
            GridManager grid,
            GameManager gm,
            Transform visual,
            SpriteRenderer visualRenderer,
            GameObject bubbleRoot,
            Text bubbleText,
            Canvas bubbleCanvas,
            SpriteRenderer carryRenderer,
            Color baseCoatColor)
        {
            catType = type;
            gridManager = grid;
            gameManager = gm;
            visualTransform = visual;
            visualSpriteRenderer = visualRenderer;
            statusBubbleRoot = bubbleRoot;
            statusBubbleText = bubbleText;
            statusBubbleCanvas = bubbleCanvas;
            carriedJellyRenderer = carryRenderer;
            _baseColor = baseCoatColor;

            EnsureVisualSetup();
            if (visualSpriteRenderer != null)
            {
                visualSpriteRenderer.color = _baseColor;
            }

            CacheBaseVisualTransforms();
            ApplyBubbleFont();
            HideBubble();
            HideCarriedJelly();
        }

        private void EnsureVisualSetup()
        {
            if (visualTransform != null && visualSpriteRenderer != null)
            {
                return;
            }

            // 기존 씬처럼 루트에 SpriteRenderer가 직접 붙어 있는 경우 자동으로 Visual 자식으로 안전 이관
            SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
            if (visualTransform == null)
            {
                Transform existingVisual = transform.Find("Visual");
                if (existingVisual != null)
                {
                    visualTransform = existingVisual;
                    visualSpriteRenderer = existingVisual.GetComponent<SpriteRenderer>();
                }
                else
                {
                    GameObject visualObj = new GameObject("Visual");
                    visualObj.transform.SetParent(transform, false);
                    visualObj.transform.localPosition = Vector3.zero;
                    visualObj.transform.localRotation = Quaternion.identity;
                    visualObj.transform.localScale = Vector3.one;
                    visualTransform = visualObj.transform;
                    visualSpriteRenderer = visualObj.AddComponent<SpriteRenderer>();
                }
            }
            else if (visualSpriteRenderer == null)
            {
                visualSpriteRenderer = visualTransform.GetComponent<SpriteRenderer>();
                if (visualSpriteRenderer == null)
                {
                    visualSpriteRenderer = visualTransform.gameObject.AddComponent<SpriteRenderer>();
                }
            }

            if (rootSr != null && rootSr != visualSpriteRenderer)
            {
                if (visualSpriteRenderer.sprite == null)
                {
                    visualSpriteRenderer.sprite = rootSr.sprite;
                    visualSpriteRenderer.color = rootSr.color;
                    visualSpriteRenderer.flipX = rootSr.flipX;
                    visualSpriteRenderer.sortingLayerID = rootSr.sortingLayerID;
                    visualSpriteRenderer.sortingOrder = rootSr.sortingOrder;
                }

                rootSr.enabled = false;
            }
        }

        private void CacheBaseVisualTransforms()
        {
            if (visualTransform != null)
            {
                _visualBaseLocalPos = visualTransform.localPosition;
                _visualBaseLocalScale = visualTransform.localScale == Vector3.zero
                    ? Vector3.one
                    : visualTransform.localScale;
            }

            if (visualSpriteRenderer != null)
            {
                _baseColor = visualSpriteRenderer.color;
            }

            if (carriedJellyRenderer != null)
            {
                _carryBaseLocalPos = carriedJellyRenderer.transform.localPosition;
                _carryBaseLocalScale = carriedJellyRenderer.transform.localScale == Vector3.zero
                    ? new Vector3(0.46f, 0.46f, 1f)
                    : carriedJellyRenderer.transform.localScale;
            }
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
                case CatState.MoveToVein:
                    UpdateMoveToVein();
                    break;
                case CatState.Mining:
                    UpdateMining();
                    break;
                case CatState.CarryToCart:
                    UpdateCarryToCart();
                    break;
                case CatState.Deposit:
                    UpdateDeposit();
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
                case CatState.MoveToDeco:
                    UpdateMoveToDeco();
                    break;
                case CatState.Sleep:
                    UpdateSleep();
                    break;
                case CatState.Bounced:
                    UpdateBounced();
                    break;
                case CatState.EatingSnack:
                    UpdateEatingSnack();
                    break;
                case CatState.MoveToLoaf:
                    UpdateMoveToLoaf();
                    break;
                case CatState.Loaf:
                    UpdateLoaf();
                    break;
            }
        }

        private void OnDisable()
        {
            ReleaseAllReservations();
            ResetVisualTransform();
        }

        private void OnDestroy()
        {
            ReleaseAllReservations();
            ResetVisualTransform();
            if (_registeredInGrid && gridManager != null)
            {
                gridManager.UnregisterCat(this);
                _registeredInGrid = false;
            }
        }

        private void TransitionToState(CatState nextState)
        {
            ResetVisualTransform();
            _motionTimer = 0f;
            CurrentState = nextState;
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
                   CurrentState == CatState.Sleep ||
                   CurrentState == CatState.EatingSnack ||
                   CurrentState == CatState.Loaf;
        }

        public void EnterSlacking()
        {
            if (CurrentState == CatState.Slacking)
            {
                return;
            }

            ReleaseAllReservations();
            HideCarriedJelly();
            TransitionToState(CatState.Slacking);
            ShowBubble("zzZ", new Color(0.75f, 0.85f, 1.0f, 1f));
        }

        public void TriggerStartledRecovery()
        {
            if (CurrentState != CatState.Slacking && CurrentState != CatState.Startled)
            {
                return;
            }

            ReleaseAllReservations();
            HideCarriedJelly();
            _startledTimer = startledDuration;
            TransitionToState(CatState.Startled);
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
            // 대기 중에도 아주 미세한 호흡감 유지
            _motionTimer += Time.deltaTime;
            ApplyBreathingMotion(baseScaleX: 1.0f, baseScaleY: 1.0f, ampX: 0.02f, ampY: 0.02f);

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

            if (_workCount >= _routineThreshold)
            {
                StartDailyRoutine();
                return;
            }

            GridCell veinCell = gridManager.PickBestOreVein(transform.position);
            if (veinCell != null)
            {
                _targetVeinCell = veinCell;
                _veinStandOffset = new Vector3(Random.Range(-0.26f, 0.26f), -0.14f + footStandOffsetY, 0f);
                TransitionToState(CatState.MoveToVein);
            }
        }

        private void StartDailyRoutine()
        {
            if (gridManager.TryReserveRandomAvailableDeco(out GridCell decoCell))
            {
                _targetDecoCell = decoCell;
                TransitionToState(CatState.MoveToDeco);
                return;
            }

            if (gridManager.TryGetRandomEmptyRestCell(out GridCell restCell))
            {
                _targetLoafCell = restCell;
                TransitionToState(CatState.MoveToLoaf);
                return;
            }

            EnterLoafState();
        }

        private void UpdateMoveToVein()
        {
            if (_targetVeinCell == null || _targetVeinCell.CurrentOre == null)
            {
                ReleaseVeinCell();
                TransitionToState(CatState.Idle);
                return;
            }

            Vector3 targetPos = _targetVeinCell.WorldPosition + _veinStandOffset;
            if (MoveTowardPosition(targetPos, isCarrying: false))
            {
                _miningElapsed = 0f;
                _pendingBlackDynamite = catType == CatType.Black && Random.value < blackDynamiteChance;
                TransitionToState(CatState.Mining);
            }
        }

        private void UpdateMining()
        {
            if (_targetVeinCell == null || _targetVeinCell.CurrentOre == null)
            {
                ReleaseVeinCell();
                TransitionToState(CatState.Idle);
                return;
            }

            float speedMultiplier = GetEffectiveMiningMultiplier();
            _miningElapsed += Time.deltaTime * speedMultiplier;
            _motionTimer += Time.deltaTime * speedMultiplier;

            float remaining = miningDuration - _miningElapsed;
            bool isPreExplosionShake = _pendingBlackDynamite && remaining <= blackPreExplosionShakeDuration;

            if (isPreExplosionShake)
            {
                ApplyPreExplosionTremorMotion();
            }
            else
            {
                ApplyMiningPeckMotion();
                _targetVeinCell.CurrentOre.PlayMiningHitPulse();
            }

            if (_miningElapsed < miningDuration)
            {
                return;
            }

            JellyOre vein = _targetVeinCell.CurrentOre;
            JellyType minedType = vein.Type;
            bool triggerDynamite = _pendingBlackDynamite;
            _pendingBlackDynamite = false;
            vein.ResetVisualScale();
            ReleaseVeinCell();

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            int snackExtra = ConsumeSnackBonusIfAny();

            // 1. 깜장이(폭탄마): 15% 다이너마이트 발동 -> 젤리 3개 한꺼번에 채굴 + 3초 기절
            if (triggerDynamite)
            {
                vein.PlayBurstReaction();
                TriggerBlackDynamite(minedType, 3 + snackExtra);
                return;
            }

            // 2. 삼색이(먹보): 10% 확률로 운반하지 않고 그 자리에서 먹어버림 -> 10초 가속
            if (catType == CatType.Calico && Random.value < calicoEatChance)
            {
                _calicoBuffTimer = calicoBuffDuration;
                _sparkleTimer = 0.7f;
                _workCount += 1;
                TransitionToState(CatState.Idle);
                ShowTemporaryBubble("냠!", new Color(1.0f, 0.72f, 0.42f, 1f), 1.4f);
                Debug.Log($"[삼색이] '{name}'이(가) {JellyMetadata.GetDisplayName(minedType)} 젤리를 냠! 먹어치우고 10초간 채굴 속도 2배가 되었습니다.");
                _searchTimer = 0.1f;
                return;
            }

            // 3. 정상 채굴 완료 -> 머리 위에 젤리 띄우고 광차로 운반(CarryToCart)
            _carriedJellyType = minedType;
            _carriedAmount = 1 + snackExtra;

            float goldenChance = (ProductivityManager.Instance != null && ProductivityManager.Instance.IsFeverActive)
                ? feverGoldenBonusChance
                : baseGoldenBonusChance;
            _hasGoldenBonus = Random.value < goldenChance;

            ShowCarriedJelly(_carriedJellyType);
            TransitionToState(CatState.CarryToCart);
        }

        private void UpdateCarryToCart()
        {
            if (gridManager == null)
            {
                TransitionToState(CatState.Idle);
                return;
            }

            Vector3 cartPos = gridManager.GetDropoffCartWorldPosition() + new Vector3(0f, footStandOffsetY, 0f);
            if (MoveTowardPosition(cartPos, isCarrying: true))
            {
                _depositTimer = depositDuration;
                TransitionToState(CatState.Deposit);
            }
        }

        private void UpdateDeposit()
        {
            _depositTimer -= Time.deltaTime;
            _motionTimer += Time.deltaTime;

            // 광차에 톡 던져 넣는 짧은 숙임 연출
            float t = 1f - Mathf.Clamp01(_depositTimer / Mathf.Max(0.01f, depositDuration));
            if (visualTransform != null)
            {
                float nod = Mathf.Sin(t * Mathf.PI);
                visualTransform.localPosition = _visualBaseLocalPos + new Vector3(0f, nod * 0.05f, 0f);
                visualTransform.localScale = new Vector3(
                    _visualBaseLocalScale.x * (1f + nod * 0.06f),
                    _visualBaseLocalScale.y * (1f - nod * 0.06f),
                    _visualBaseLocalScale.z);
            }

            if (_depositTimer > 0f)
            {
                return;
            }

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            if (gameManager != null && _carriedAmount > 0)
            {
                gameManager.AddJelly(_carriedJellyType, _carriedAmount);
                if (_hasGoldenBonus)
                {
                    gameManager.AddJelly(JellyType.Golden, 1);
                    _sparkleTimer = 0.65f;
                    ShowTemporaryBubble("★황금+1!", new Color(1.0f, 0.88f, 0.25f, 1f), 1.2f);
                }
                else if (_carriedAmount > 1)
                {
                    ShowTemporaryBubble($"+{_carriedAmount}!", new Color(0.68f, 0.96f, 0.78f, 1f), 0.9f);
                }
            }

            if (gridManager != null)
            {
                gridManager.PlayDropoffCartPulse();
            }

            HideCarriedJelly();
            _carriedAmount = 0;
            _hasGoldenBonus = false;
            _workCount += 1;
            _searchTimer = 0.1f;
            TransitionToState(CatState.Idle);
        }

        private void TriggerBlackDynamite(JellyType minedType, int totalAmount)
        {
            if (gameManager != null)
            {
                gameManager.AddJelly(minedType, totalAmount);

                float goldenChance = (ProductivityManager.Instance != null && ProductivityManager.Instance.IsFeverActive)
                    ? feverGoldenBonusChance
                    : baseGoldenBonusChance;
                if (Random.value < goldenChance)
                {
                    gameManager.AddJelly(JellyType.Golden, 1);
                }
            }

            StartCoroutine(PlayCameraShake(0.24f, 0.09f));

            _workCount += 1;
            _stunTimer = blackStunDuration;
            TransitionToState(CatState.Stunned);
            ShowBubble("펑!", new Color(1.0f, 0.40f, 0.20f, 1f));
            Debug.Log($"[깜장이] '{name}'의 다이너마이트 발동! {JellyMetadata.GetDisplayName(minedType)} 젤리 {totalAmount}개를 한꺼번에 채굴하고 3초간 기절합니다.");
        }

        private void UpdateStunned()
        {
            _stunTimer -= Time.deltaTime;
            _motionTimer += Time.deltaTime;

            if (_stunTimer <= blackStunDuration - 0.45f && statusBubbleText != null && statusBubbleText.text != "으악..")
            {
                ShowBubble("으악..", new Color(0.85f, 0.78f, 1.0f, 1f));
            }

            // 기절: 짧은 진동 + 살짝 기울어진 자세
            if (visualTransform != null)
            {
                float ratio = Mathf.Clamp01(_stunTimer / Mathf.Max(0.01f, blackStunDuration));
                float vibAmp = Mathf.Lerp(0.015f, 0.06f, ratio);
                float vibX = Mathf.Sin(_motionTimer * 46f) * vibAmp;
                float tiltZ = -13f + Mathf.Sin(_motionTimer * 18f) * 3.5f;

                visualTransform.localPosition = _visualBaseLocalPos + new Vector3(vibX, 0f, 0f);
                visualTransform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
                visualTransform.localScale = new Vector3(
                    _visualBaseLocalScale.x * 1.05f,
                    _visualBaseLocalScale.y * 0.90f,
                    _visualBaseLocalScale.z);
            }

            if (_stunTimer <= 0f)
            {
                HideBubble();
                _searchTimer = 0f;
                TransitionToState(CatState.Idle);
            }
        }

        private void UpdateMoveToDeco()
        {
            if (_targetDecoCell == null ||
                _targetDecoCell.CurrentDeco == null ||
                !_targetDecoCell.CurrentDeco.IsPrimaryFunctionalInstance)
            {
                ReleaseDecoCell();
                TransitionToState(CatState.Idle);
                return;
            }

            Vector3 targetPos = _targetDecoCell.WorldPosition + new Vector3(0f, footStandOffsetY, 0f);
            if (!MoveTowardPosition(targetPos, isCarrying: false))
            {
                return;
            }

            DecoFunctionType funcType = _targetDecoCell.CurrentDeco.FunctionType;
            switch (funcType)
            {
                case DecoFunctionType.Cushion:
                    _routineTimer = cushionSleepDuration;
                    TransitionToState(CatState.Sleep);
                    ShowBubble("Zzz", new Color(0.62f, 0.96f, 0.74f, 1f));
                    break;

                case DecoFunctionType.Trampoline:
                    _routineTimer = trampolinePlayDuration;
                    _lastBounceCycle = -1;
                    TransitionToState(CatState.Bounced);
                    ShowBubble("보잉~", new Color(1.0f, 0.88f, 0.30f, 1f));
                    break;

                case DecoFunctionType.Bowl:
                    _routineTimer = snackEatDuration;
                    TransitionToState(CatState.EatingSnack);
                    ShowBubble("냠냠", new Color(1.0f, 0.76f, 0.56f, 1f));
                    break;

                default:
                    CompleteRoutineAndReturnIdle();
                    break;
            }
        }

        private void UpdateSleep()
        {
            if (_targetDecoCell == null || _targetDecoCell.CurrentDeco == null)
            {
                CancelRoutineAndReturnIdle();
                return;
            }

            _routineTimer -= Time.deltaTime;
            _motionTimer += Time.deltaTime;

            // 회전 없이 느린 호흡 주기(1.5초)로 부드럽게 숨 쉬는 낮잠 모션
            ApplyBreathingMotion(baseScaleX: 1.06f, baseScaleY: 0.86f, ampX: 0.035f, ampY: 0.035f);

            if (_routineTimer <= 0f)
            {
                _catnipBuffTimer = catnipBuffDuration;
                _sparkleTimer = 0.6f;
                CompleteRoutineAndReturnIdle("개운! x1.5", new Color(0.55f, 0.98f, 0.72f, 1f));
                Debug.Log($"[캣닙방석] '{name}'이(가) 낮잠 후 15초간 이동/채굴 속도 1.5배 버프를 얻었습니다!");
            }
        }

        private void UpdateBounced()
        {
            if (_targetDecoCell == null || _targetDecoCell.CurrentDeco == null)
            {
                CancelRoutineAndReturnIdle();
                return;
            }

            _routineTimer -= Time.deltaTime;
            float elapsed = trampolinePlayDuration - Mathf.Max(0f, _routineTimer);
            float cycleDuration = 1.0f;
            int cycleIndex = Mathf.FloorToInt(elapsed / cycleDuration);
            float cycleT = (elapsed % cycleDuration) / cycleDuration;

            if (cycleIndex != _lastBounceCycle)
            {
                _lastBounceCycle = cycleIndex;
                _targetDecoCell.CurrentDeco.PlayBounceReaction();
            }

            // 트램펄린 튕김: 착지 스쿼시(0~0.16, 0.86~1.0) + 체공 포물선(0.16~0.86)
            if (visualTransform != null)
            {
                if (cycleT < 0.16f)
                {
                    float sq = Mathf.Sin((cycleT / 0.16f) * Mathf.PI);
                    visualTransform.localPosition = _visualBaseLocalPos;
                    visualTransform.localRotation = Quaternion.identity;
                    visualTransform.localScale = new Vector3(
                        _visualBaseLocalScale.x * (1f + sq * 0.24f),
                        _visualBaseLocalScale.y * (1f - sq * 0.24f),
                        _visualBaseLocalScale.z);
                }
                else if (cycleT > 0.86f)
                {
                    float landT = (cycleT - 0.86f) / 0.14f;
                    float sq = Mathf.Sin(landT * Mathf.PI);
                    visualTransform.localPosition = _visualBaseLocalPos;
                    visualTransform.localRotation = Quaternion.identity;
                    visualTransform.localScale = new Vector3(
                        _visualBaseLocalScale.x * (1f + sq * 0.26f),
                        _visualBaseLocalScale.y * (1f - sq * 0.26f),
                        _visualBaseLocalScale.z);
                }
                else
                {
                    float airT = (cycleT - 0.16f) / 0.70f;
                    float arcHeight = Mathf.Sin(airT * Mathf.PI) * 1.45f;
                    float stretch = Mathf.Sin(airT * Mathf.PI) * 0.16f;
                    visualTransform.localPosition = _visualBaseLocalPos + new Vector3(0f, arcHeight, 0f);
                    visualTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(airT * Mathf.PI * 2f) * 10f);
                    visualTransform.localScale = new Vector3(
                        _visualBaseLocalScale.x * (1f - stretch * 0.65f),
                        _visualBaseLocalScale.y * (1f + stretch),
                        _visualBaseLocalScale.z);
                }
            }

            if (_routineTimer <= 0f)
            {
                int bonusCount = Random.Range(1, 3);
                if (gameManager == null)
                {
                    gameManager = GameManager.Instance;
                }

                for (int i = 0; i < bonusCount; i++)
                {
                    JellyType bonusType = gridManager != null ? gridManager.RollRandomJellyType() : JellyType.Strawberry;
                    if (gameManager != null)
                    {
                        gameManager.AddJelly(bonusType, 1);
                    }
                }

                _sparkleTimer = 0.6f;
                CompleteRoutineAndReturnIdle($"보잉~ +{bonusCount}!", new Color(1.0f, 0.90f, 0.30f, 1f));
                Debug.Log($"[푸딩트램펄린] '{name}'이(가) 신나게 튕겨 놀며 보너스 젤리 {bonusCount}개를 획득했습니다!");
            }
        }

        private void UpdateEatingSnack()
        {
            if (_targetDecoCell == null || _targetDecoCell.CurrentDeco == null)
            {
                CancelRoutineAndReturnIdle();
                return;
            }

            _routineTimer -= Time.deltaTime;
            _motionTimer += Time.deltaTime;

            // 회전 없이 부드러운 호흡 + 리듬감 있는 냠냠 스케일 변화
            if (visualTransform != null)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(_motionTimer * BreathAngularSpeed);
                float chew = Mathf.Abs(Mathf.Sin(_motionTimer * 7.5f)) * 0.045f;
                visualTransform.localPosition = _visualBaseLocalPos + new Vector3(0f, -chew * 0.45f, 0f);
                visualTransform.localRotation = Quaternion.identity;
                visualTransform.localScale = new Vector3(
                    _visualBaseLocalScale.x * (1.02f + breath * 0.03f + chew * 0.5f),
                    _visualBaseLocalScale.y * (0.97f - breath * 0.03f - chew),
                    _visualBaseLocalScale.z);
            }

            if (_routineTimer <= 0f)
            {
                _snackBonusCharges += 2;
                _sparkleTimer = 0.6f;
                CompleteRoutineAndReturnIdle("배불러! +1", new Color(1.0f, 0.80f, 0.52f, 1f));
                Debug.Log($"[고양이밥그릇] '{name}'이(가) 밥을 먹고 다음 2회 채굴 시 젤리 +1 버프를 얻었습니다!");
            }
        }

        private void UpdateMoveToLoaf()
        {
            if (_targetLoafCell == null)
            {
                EnterLoafState();
                return;
            }

            Vector3 targetPos = _targetLoafCell.WorldPosition + new Vector3(0f, footStandOffsetY, 0f);
            if (MoveTowardPosition(targetPos, isCarrying: false))
            {
                EnterLoafState();
            }
        }

        private void EnterLoafState()
        {
            _targetLoafCell = null;
            _routineTimer = loafRestDuration;
            TransitionToState(CatState.Loaf);
            ShowBubble("멍..", new Color(0.86f, 0.86f, 0.96f, 1f));
        }

        private void UpdateLoaf()
        {
            _routineTimer -= Time.deltaTime;
            _motionTimer += Time.deltaTime;

            // 회전 없이 느린 호흡 주기(1.5초)로 식빵 굽기
            ApplyBreathingMotion(baseScaleX: 1.09f, baseScaleY: 0.80f, ampX: 0.03f, ampY: 0.03f);

            if (_routineTimer <= 0f)
            {
                CompleteRoutineAndReturnIdle();
            }
        }

        private void UpdateSlacking()
        {
            _motionTimer += Time.deltaTime;
            // 자리비움 휴식: 회전 없이 느린 1.5초 호흡으로 뻗어 자기
            ApplyBreathingMotion(baseScaleX: 1.11f, baseScaleY: 0.76f, ampX: 0.04f, ampY: 0.03f);
        }

        private void UpdateStartled()
        {
            _startledTimer -= Time.deltaTime;
            _motionTimer += Time.deltaTime;

            // 놀람: 짧은 진동 + 깜짝 점프 + 살짝 기울어진 자세 + 착지 스쿼시
            if (visualTransform != null)
            {
                float progress = 1f - Mathf.Clamp01(_startledTimer / Mathf.Max(0.01f, startledDuration));
                float vibX = Mathf.Sin(_motionTimer * 52f) * 0.06f * (1f - progress);
                float tiltZ = 9f * (1f - progress) + Mathf.Sin(_motionTimer * 32f) * 4f * (1f - progress);

                if (progress < 0.78f)
                {
                    float jumpT = progress / 0.78f;
                    float jumpY = Mathf.Sin(jumpT * Mathf.PI) * 0.36f;
                    float stretch = Mathf.Sin(jumpT * Mathf.PI) * 0.16f;
                    visualTransform.localPosition = _visualBaseLocalPos + new Vector3(vibX, jumpY, 0f);
                    visualTransform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
                    visualTransform.localScale = new Vector3(
                        _visualBaseLocalScale.x * (1f - stretch * 0.5f),
                        _visualBaseLocalScale.y * (1f + stretch),
                        _visualBaseLocalScale.z);
                }
                else
                {
                    float landT = (progress - 0.78f) / 0.22f;
                    float sq = Mathf.Sin(landT * Mathf.PI);
                    visualTransform.localPosition = _visualBaseLocalPos + new Vector3(vibX * 0.4f, 0f, 0f);
                    visualTransform.localRotation = Quaternion.Euler(0f, 0f, tiltZ * 0.4f);
                    visualTransform.localScale = new Vector3(
                        _visualBaseLocalScale.x * (1f + sq * 0.18f),
                        _visualBaseLocalScale.y * (1f - sq * 0.18f),
                        _visualBaseLocalScale.z);
                }
            }

            if (_startledTimer <= 0f)
            {
                HideBubble();
                _searchTimer = 0f;
                TransitionToState(CatState.Idle);
            }
        }

        private void ApplyMiningPeckMotion()
        {
            if (visualTransform == null)
            {
                return;
            }

            float facing = (visualSpriteRenderer != null && visualSpriteRenderer.flipX) ? -1f : 1f;
            float phase = (_motionTimer * 2.6f) % 1.0f;

            float offsetX;
            float offsetY;
            float rotZ;
            float sx;
            float sy;

            if (phase < 0.62f)
            {
                // 뒤로 살짝 젖히며 준비
                float t = phase / 0.62f;
                offsetX = -facing * 0.045f * t;
                offsetY = 0.02f * t;
                rotZ = facing * 6.5f * t;
                sx = 1f - 0.03f * t;
                sy = 1f + 0.05f * t;
            }
            else if (phase < 0.82f)
            {
                // 전진 콕! 타격 + 살짝 찌그러짐
                float t = (phase - 0.62f) / 0.20f;
                float strike = Mathf.Sin(t * Mathf.PI);
                offsetX = facing * 0.14f * strike;
                offsetY = -0.02f * strike;
                rotZ = -facing * 12f * strike;
                sx = 1f + 0.11f * strike;
                sy = 1f - 0.12f * strike;
            }
            else
            {
                // 부드러운 복귀
                float t = (phase - 0.82f) / 0.18f;
                float ease = 1f - t;
                offsetX = facing * 0.03f * ease;
                offsetY = 0f;
                rotZ = -facing * 3f * ease;
                sx = 1f + 0.03f * ease;
                sy = 1f - 0.03f * ease;
            }

            visualTransform.localPosition = _visualBaseLocalPos + new Vector3(offsetX, offsetY, 0f);
            visualTransform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            visualTransform.localScale = new Vector3(
                _visualBaseLocalScale.x * sx,
                _visualBaseLocalScale.y * sy,
                _visualBaseLocalScale.z);
        }

        private void ApplyPreExplosionTremorMotion()
        {
            if (visualTransform == null)
            {
                return;
            }

            // 깜장이 다이너마이트 폭발 직전 짧은 고주파 떨림 + 팽창
            float vibX = Mathf.Sin(Time.time * 78f) * 0.065f;
            float vibY = Mathf.Cos(Time.time * 66f) * 0.03f;
            float puff = 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 30f));

            visualTransform.localPosition = _visualBaseLocalPos + new Vector3(vibX, vibY, 0f);
            visualTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 55f) * 7f);
            visualTransform.localScale = new Vector3(
                _visualBaseLocalScale.x * puff,
                _visualBaseLocalScale.y * (2f - puff * 0.96f),
                _visualBaseLocalScale.z);

            if (visualSpriteRenderer != null && _sparkleTimer <= 0f)
            {
                float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * 42f);
                visualSpriteRenderer.color = Color.Lerp(_baseColor, new Color(1.0f, 0.55f, 0.35f, 1f), flash * 0.65f);
            }
        }

        private void ApplyBreathingMotion(float baseScaleX, float baseScaleY, float ampX, float ampY)
        {
            if (visualTransform == null)
            {
                return;
            }

            float breath = 0.5f + 0.5f * Mathf.Sin(_motionTimer * BreathAngularSpeed);
            visualTransform.localPosition = _visualBaseLocalPos;
            visualTransform.localRotation = Quaternion.identity;
            visualTransform.localScale = new Vector3(
                _visualBaseLocalScale.x * (baseScaleX + ampX * breath),
                _visualBaseLocalScale.y * (baseScaleY - ampY * breath),
                _visualBaseLocalScale.z);
        }

        private bool MoveTowardPosition(Vector3 targetPos, bool isCarrying)
        {
            Vector3 currentPos = transform.position;
            Vector3 delta = targetPos - currentPos;

            if (Mathf.Abs(delta.x) > 0.01f && visualSpriteRenderer != null)
            {
                visualSpriteRenderer.flipX = delta.x < 0f;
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

            // 이동/운반: 스쿼시 & 스트레치 + 좌우 뒤뚱 회전(±5도 내외)
            _motionTimer += Time.deltaTime * 10.5f * catnipMoveBonus;
            float waddle = Mathf.Sin(_motionTimer);
            float stepBounce = Mathf.Abs(waddle);

            if (visualTransform != null)
            {
                float sx = Mathf.Lerp(1.06f, 0.95f, stepBounce);
                float sy = Mathf.Lerp(0.94f, 1.07f, stepBounce);
                visualTransform.localPosition = _visualBaseLocalPos + new Vector3(0f, stepBounce * 0.075f, 0f);
                visualTransform.localRotation = Quaternion.Euler(0f, 0f, waddle * 5.2f);
                visualTransform.localScale = new Vector3(
                    _visualBaseLocalScale.x * sx,
                    _visualBaseLocalScale.y * sy,
                    _visualBaseLocalScale.z);
            }

            // 운반 중인 젤리도 리듬감 있게 함께 흔들기
            if (isCarrying && carriedJellyRenderer != null && carriedJellyRenderer.gameObject.activeSelf)
            {
                float jellyWave = Mathf.Sin(_motionTimer - 0.55f);
                float jellyBounce = Mathf.Abs(jellyWave);
                Transform carryTr = carriedJellyRenderer.transform;
                carryTr.localPosition = _carryBaseLocalPos + new Vector3(-jellyWave * 0.045f, jellyBounce * 0.09f, 0f);
                carryTr.localRotation = Quaternion.Euler(0f, 0f, -jellyWave * 8.5f);
                carryTr.localScale = _carryBaseLocalScale * (1f + jellyBounce * 0.06f);
            }

            return (targetPos - nextPos).sqrMagnitude <= stopDistance * stopDistance;
        }

        private void CompleteRoutineAndReturnIdle(string finishBubble = null, Color? finishColor = null)
        {
            ReleaseDecoCell();
            _targetLoafCell = null;
            _workCount = 0;
            _routineThreshold = Random.Range(2, 4);
            TransitionToState(CatState.Idle);

            if (!string.IsNullOrEmpty(finishBubble))
            {
                ShowTemporaryBubble(finishBubble, finishColor ?? Color.white, 1.3f);
            }
            else
            {
                HideBubble();
            }

            _searchTimer = 0.1f;
        }

        private void CancelRoutineAndReturnIdle()
        {
            ReleaseDecoCell();
            _targetLoafCell = null;
            HideBubble();
            TransitionToState(CatState.Idle);
            _searchTimer = 0.1f;
        }

        private int ConsumeSnackBonusIfAny()
        {
            if (_snackBonusCharges <= 0)
            {
                return 0;
            }

            _snackBonusCharges -= 1;
            return 1;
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
            float collectionMult = CollectionBuffManager.Instance != null ? CollectionBuffManager.Instance.MiningSpeedMultiplier : 1.0f;
            float feverMult = ProductivityManager.Instance != null ? ProductivityManager.Instance.MiningSpeedMultiplier : 1.0f;
            float personalityMult = catType == CatType.Black ? 0.8f : 1.0f;
            float calicoMult = _calicoBuffTimer > 0f ? 2.0f : 1.0f;
            float catnipMult = _catnipBuffTimer > 0f ? 1.5f : 1.0f;

            return pickaxeMult * collectionMult * feverMult * personalityMult * calicoMult * catnipMult;
        }

        private void UpdateSparkleEffect()
        {
            if (_sparkleTimer <= 0f)
            {
                return;
            }

            _sparkleTimer -= Time.deltaTime;
            if (visualSpriteRenderer != null)
            {
                if (_sparkleTimer > 0f)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(_sparkleTimer * 36f);
                    visualSpriteRenderer.color = Color.Lerp(_baseColor, new Color(1.0f, 0.96f, 0.55f, 1f), flash);
                }
                else
                {
                    visualSpriteRenderer.color = _baseColor;
                }
            }
        }

        private void UpdateIsoSortingOrder()
        {
            if (visualSpriteRenderer == null || gridManager == null)
            {
                return;
            }

            int order = gridManager.GetIsoSortingOrderForWorld(transform.position, 2);
            if (CurrentState == CatState.Bounced)
            {
                order += 30;
            }

            visualSpriteRenderer.sortingOrder = order;

            if (carriedJellyRenderer != null)
            {
                carriedJellyRenderer.sortingOrder = order + 4;
            }

            if (statusBubbleCanvas != null)
            {
                statusBubbleCanvas.sortingOrder = order + 10;
            }
        }

        private void ShowCarriedJelly(JellyType type)
        {
            if (carriedJellyRenderer == null)
            {
                return;
            }

            if (gridManager != null)
            {
                carriedJellyRenderer.sprite = gridManager.GetJellySprite(type);
            }

            carriedJellyRenderer.color = Color.white;
            carriedJellyRenderer.transform.localPosition = _carryBaseLocalPos;
            carriedJellyRenderer.transform.localRotation = Quaternion.identity;
            carriedJellyRenderer.transform.localScale = _carryBaseLocalScale;
            carriedJellyRenderer.gameObject.SetActive(true);
        }

        private void HideCarriedJelly()
        {
            if (carriedJellyRenderer != null)
            {
                carriedJellyRenderer.transform.localPosition = _carryBaseLocalPos;
                carriedJellyRenderer.transform.localRotation = Quaternion.identity;
                carriedJellyRenderer.transform.localScale = _carryBaseLocalScale;
                carriedJellyRenderer.gameObject.SetActive(false);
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

        private void ReleaseAllReservations()
        {
            ReleaseVeinCell();
            ReleaseDecoCell();
            _targetLoafCell = null;
        }

        private void ReleaseVeinCell()
        {
            if (_targetVeinCell != null)
            {
                if (_targetVeinCell.CurrentOre != null)
                {
                    _targetVeinCell.CurrentOre.ResetVisualScale();
                }

                if (gridManager != null)
                {
                    gridManager.ReleaseVeinWorker(_targetVeinCell);
                }

                _targetVeinCell = null;
            }
        }

        private void ReleaseDecoCell()
        {
            if (_targetDecoCell != null)
            {
                if (gridManager != null)
                {
                    gridManager.ReleaseDecoOccupation(_targetDecoCell);
                }
                else
                {
                    _targetDecoCell.isDecoOccupied = false;
                }

                _targetDecoCell = null;
            }
        }

        private void ResetVisualTransform()
        {
            if (visualTransform != null)
            {
                visualTransform.localPosition = _visualBaseLocalPos;
                visualTransform.localRotation = Quaternion.identity;
                visualTransform.localScale = _visualBaseLocalScale;
            }

            if (visualSpriteRenderer != null && _sparkleTimer <= 0f)
            {
                visualSpriteRenderer.color = _baseColor;
            }

            if (carriedJellyRenderer != null)
            {
                carriedJellyRenderer.transform.localPosition = _carryBaseLocalPos;
                carriedJellyRenderer.transform.localRotation = Quaternion.identity;
                carriedJellyRenderer.transform.localScale = _carryBaseLocalScale;
            }
        }
    }
}
