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
        [SerializeField] private float blackStunDuration = 3.0f;
        [SerializeField] private float cushionSleepDuration = 4.5f;
        [SerializeField] private float catnipBuffDuration = 15.0f;
        [SerializeField] private float trampolinePlayDuration = 4.0f;
        [SerializeField] private float snackEatDuration = 4.5f;
        [SerializeField] private float loafRestDuration = 4.0f;

        private SpriteRenderer _spriteRenderer;
        private GridCell _targetVeinCell;
        private Vector3 _veinStandOffset;
        private GridCell _targetDecoCell;
        private GridCell _targetLoafCell;

        private float _searchTimer;
        private float _animTimer;
        private float _miningElapsed;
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
        private Vector3 _bounceOriginPos;
        private int _lastBounceCycle;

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

            _routineThreshold = Random.Range(2, 4); // 2~3회 작업 후 일상 루틴
            ApplyBubbleFont();
            HideBubble();
            HideCarriedJelly();
        }

        public void ConfigureRuntime(
            CatType type,
            GridManager grid,
            GameManager gm,
            GameObject bubbleRoot,
            Text bubbleText,
            Canvas bubbleCanvas,
            SpriteRenderer carryRenderer,
            Color baseCoatColor)
        {
            catType = type;
            gridManager = grid;
            gameManager = gm;
            statusBubbleRoot = bubbleRoot;
            statusBubbleText = bubbleText;
            statusBubbleCanvas = bubbleCanvas;
            carriedJellyRenderer = carryRenderer;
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
            HideCarriedJelly();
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
        }

        private void OnDestroy()
        {
            ReleaseAllReservations();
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

            if (CurrentState == CatState.Bounced)
            {
                transform.position = _bounceOriginPos;
            }

            ReleaseAllReservations();
            HideCarriedJelly();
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

            ReleaseAllReservations();
            HideCarriedJelly();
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

            // 작업 2~3회 누적 시 일상 루틴(빈 가구 상호작용 또는 식빵 굽기) 진입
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
                CurrentState = CatState.MoveToVein;
            }
        }

        private void StartDailyRoutine()
        {
            if (gridManager.TryReserveRandomAvailableDeco(out GridCell decoCell))
            {
                _targetDecoCell = decoCell;
                _animTimer = 0f;
                CurrentState = CatState.MoveToDeco;
                return;
            }

            if (gridManager.TryGetRandomEmptyRestCell(out GridCell restCell))
            {
                _targetLoafCell = restCell;
                _animTimer = 0f;
                CurrentState = CatState.MoveToLoaf;
                return;
            }

            // 빈 타일마저 없으면 제자리에서 식빵 굽기
            EnterLoafState();
        }

        private void UpdateMoveToVein()
        {
            if (_targetVeinCell == null || _targetVeinCell.CurrentOre == null)
            {
                ReleaseVeinCell();
                CurrentState = CatState.Idle;
                return;
            }

            Vector3 targetPos = _targetVeinCell.WorldPosition + _veinStandOffset;
            if (MoveTowardPosition(targetPos))
            {
                _animTimer = 0f;
                _miningElapsed = 0f;
                ResetVisualTransform();
                CurrentState = CatState.Mining;
            }
        }

        private void UpdateMining()
        {
            if (_targetVeinCell == null || _targetVeinCell.CurrentOre == null)
            {
                ReleaseVeinCell();
                CurrentState = CatState.Idle;
                return;
            }

            float speedMultiplier = GetEffectiveMiningMultiplier();
            _miningElapsed += Time.deltaTime * speedMultiplier;

            _animTimer += Time.deltaTime * 16f * speedMultiplier;
            float tilt = Mathf.Sin(_animTimer) * 11f;
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _targetVeinCell.CurrentOre.PlayMiningHitPulse();

            if (_miningElapsed < miningDuration)
            {
                return;
            }

            JellyOre vein = _targetVeinCell.CurrentOre;
            JellyType minedType = vein.Type;
            vein.ResetVisualScale();
            ReleaseVeinCell();

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            int snackExtra = ConsumeSnackBonusIfAny();

            // 1. 깜장이(폭탄마): 15% 확률로 광맥 다이너마이트 발동 -> 젤리 3개 한꺼번에 채굴 + 3초 기절
            if (catType == CatType.Black && Random.value < blackDynamiteChance)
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
                ResetVisualTransform();
                ShowTemporaryBubble("냠!", new Color(1.0f, 0.72f, 0.42f, 1f), 1.4f);
                Debug.Log($"[삼색이] '{name}'이(가) {JellyMetadata.GetDisplayName(minedType)} 젤리를 냠! 먹어치우고 10초간 채굴 속도 2배가 되었습니다.");
                _searchTimer = 0.1f;
                CurrentState = CatState.Idle;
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
            ResetVisualTransform();
            _animTimer = 0f;
            CurrentState = CatState.CarryToCart;
        }

        private void UpdateCarryToCart()
        {
            if (gridManager == null)
            {
                CurrentState = CatState.Idle;
                return;
            }

            Vector3 cartPos = gridManager.GetDropoffCartWorldPosition() + new Vector3(0f, footStandOffsetY, 0f);
            if (MoveTowardPosition(cartPos))
            {
                _depositTimer = depositDuration;
                ResetVisualTransform();
                CurrentState = CatState.Deposit;
            }
        }

        private void UpdateDeposit()
        {
            _depositTimer -= Time.deltaTime;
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
            CurrentState = CatState.Idle;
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
            _animTimer = 0f;
            CurrentState = CatState.Stunned;
            ShowBubble("펑!", new Color(1.0f, 0.40f, 0.20f, 1f));
            Debug.Log($"[깜장이] '{name}'의 다이너마이트 발동! {JellyMetadata.GetDisplayName(minedType)} 젤리 {totalAmount}개를 한꺼번에 채굴하고 3초간 기절합니다.");
        }

        private void UpdateStunned()
        {
            _stunTimer -= Time.deltaTime;
            _animTimer += Time.deltaTime * 22f;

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

        private void UpdateMoveToDeco()
        {
            if (_targetDecoCell == null ||
                _targetDecoCell.CurrentDeco == null ||
                !_targetDecoCell.CurrentDeco.IsPrimaryFunctionalInstance)
            {
                ReleaseDecoCell();
                CurrentState = CatState.Idle;
                return;
            }

            Vector3 targetPos = _targetDecoCell.WorldPosition + new Vector3(0f, footStandOffsetY, 0f);
            if (!MoveTowardPosition(targetPos))
            {
                return;
            }

            ResetVisualTransform();
            _animTimer = 0f;

            // 비주얼 스킨이 아닌 기능 타입(FunctionType) 기준으로 상호작용 실행
            DecoFunctionType funcType = _targetDecoCell.CurrentDeco.FunctionType;
            switch (funcType)
            {
                case DecoFunctionType.Cushion:
                    _routineTimer = cushionSleepDuration;
                    CurrentState = CatState.Sleep;
                    ShowBubble("Zzz", new Color(0.62f, 0.96f, 0.74f, 1f));
                    break;

                case DecoFunctionType.Trampoline:
                    _routineTimer = trampolinePlayDuration;
                    _bounceOriginPos = targetPos;
                    _lastBounceCycle = -1;
                    CurrentState = CatState.Bounced;
                    ShowBubble("보잉~", new Color(1.0f, 0.88f, 0.30f, 1f));
                    break;

                case DecoFunctionType.Bowl:
                    _routineTimer = snackEatDuration;
                    CurrentState = CatState.EatingSnack;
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
            _animTimer += Time.deltaTime * 2.5f;
            float breathe = 1f + Mathf.Sin(_animTimer) * 0.05f;
            transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            transform.localScale = new Vector3(_baseScale.x * 1.06f, _baseScale.y * 0.80f * breathe, _baseScale.z);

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
                transform.position = _bounceOriginPos;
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

            float arcHeight = Mathf.Sin(cycleT * Mathf.PI) * 1.45f;
            transform.position = _bounceOriginPos + new Vector3(0f, arcHeight, 0f);

            float stretch = 1f + Mathf.Sin(cycleT * Mathf.PI) * 0.20f;
            transform.localScale = new Vector3(_baseScale.x * (2f - stretch), _baseScale.y * stretch, _baseScale.z);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(cycleT * Mathf.PI * 2f) * 14f);

            if (_routineTimer <= 0f)
            {
                transform.position = _bounceOriginPos;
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
            _animTimer += Time.deltaTime * 10f;
            float munch = Mathf.Abs(Mathf.Sin(_animTimer)) * 0.08f;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_animTimer) * 6f);
            transform.localScale = new Vector3(_baseScale.x * (1f + munch * 0.5f), _baseScale.y * (1f - munch), _baseScale.z);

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
            if (MoveTowardPosition(targetPos))
            {
                EnterLoafState();
            }
        }

        private void EnterLoafState()
        {
            _targetLoafCell = null;
            _animTimer = 0f;
            _routineTimer = loafRestDuration;
            ResetVisualTransform();
            CurrentState = CatState.Loaf;
            ShowBubble("멍..", new Color(0.86f, 0.86f, 0.96f, 1f));
        }

        private void UpdateLoaf()
        {
            _routineTimer -= Time.deltaTime;
            _animTimer += Time.deltaTime * 2.0f;
            float breathe = 1f + Mathf.Sin(_animTimer) * 0.03f;
            transform.localRotation = Quaternion.identity;
            transform.localScale = new Vector3(_baseScale.x * 1.12f, _baseScale.y * 0.74f * breathe, _baseScale.z);

            if (_routineTimer <= 0f)
            {
                CompleteRoutineAndReturnIdle();
            }
        }

        private void CompleteRoutineAndReturnIdle(string finishBubble = null, Color? finishColor = null)
        {
            ReleaseDecoCell();
            _targetLoafCell = null;
            _workCount = 0;
            _routineThreshold = Random.Range(2, 4);
            ResetVisualTransform();

            if (!string.IsNullOrEmpty(finishBubble))
            {
                ShowTemporaryBubble(finishBubble, finishColor ?? Color.white, 1.3f);
            }
            else
            {
                HideBubble();
            }

            _searchTimer = 0.1f;
            CurrentState = CatState.Idle;
        }

        private void CancelRoutineAndReturnIdle()
        {
            ReleaseDecoCell();
            _targetLoafCell = null;
            HideBubble();
            ResetVisualTransform();
            _searchTimer = 0.1f;
            CurrentState = CatState.Idle;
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
            carriedJellyRenderer.gameObject.SetActive(true);
        }

        private void HideCarriedJelly()
        {
            if (carriedJellyRenderer != null)
            {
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
            transform.localRotation = Quaternion.identity;
            if (_baseScale != Vector3.zero)
            {
                transform.localScale = _baseScale;
            }
        }
    }
}
