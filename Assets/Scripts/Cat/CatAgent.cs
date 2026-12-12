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
        Startled = 4
    }

    [RequireComponent(typeof(SpriteRenderer))]
    public class CatAgent : MonoBehaviour
    {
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

        private SpriteRenderer _spriteRenderer;
        private GridCell _targetCell;
        private float _searchTimer;
        private float _animTimer;
        private float _startledTimer;
        private float _sparkleTimer;
        private Vector3 _baseScale;
        private Color _baseColor = Color.white;
        private Font _runtimeOsFont;
        private bool _registeredInGrid;

        public CatState CurrentState { get; private set; } = CatState.Idle;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
            if (_spriteRenderer != null)
            {
                _baseColor = _spriteRenderer.color;
            }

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
            }
        }

        private void OnDisable()
        {
            ReleaseTargetCell();
        }

        private void OnDestroy()
        {
            ReleaseTargetCell();
            if (_registeredInGrid && gridManager != null)
            {
                gridManager.UnregisterCat(this);
                _registeredInGrid = false;
            }
        }

        public void EnterSlacking()
        {
            if (CurrentState == CatState.Slacking)
            {
                return;
            }

            ReleaseTargetCell();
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
            _animTimer = 0f;
            _startledTimer = startledDuration;
            CurrentState = CatState.Startled;
            ShowBubble("!", new Color(1.0f, 0.35f, 0.30f, 1f));
        }

        public void TriggerBonusJellySparkle(JellyType bonusType)
        {
            _sparkleTimer = 0.75f;
            if (CurrentState != CatState.Slacking && CurrentState != CatState.Startled)
            {
                ShowBubble($"★{JellyMetadata.GetDisplayName(bonusType)}+1", new Color(1.0f, 0.88f, 0.25f, 1f));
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

            if (gridManager != null && gridManager.TryReserveNearestAvailableOre(transform.position, out GridCell cell))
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

            Vector3 targetPos = _targetCell.WorldPosition + new Vector3(0f, footStandOffsetY, 0f);
            Vector3 currentPos = transform.position;
            Vector3 delta = targetPos - currentPos;

            if (Mathf.Abs(delta.x) > 0.01f && _spriteRenderer != null)
            {
                _spriteRenderer.flipX = delta.x < 0f;
            }

            float feverMoveBonus = ProductivityManager.Instance != null && ProductivityManager.Instance.IsFeverActive
                ? 1.35f
                : 1.0f;

            Vector3 nextPos = Vector3.MoveTowards(currentPos, targetPos, moveSpeed * feverMoveBonus * Time.deltaTime);
            transform.position = nextPos;

            _animTimer += Time.deltaTime * 12f;
            float hop = 1f + Mathf.Abs(Mathf.Sin(_animTimer)) * 0.09f;
            transform.localScale = new Vector3(_baseScale.x, _baseScale.y * hop, _baseScale.z);

            if ((targetPos - nextPos).sqrMagnitude <= stopDistance * stopDistance)
            {
                _animTimer = 0f;
                ResetVisualTransform();
                CurrentState = CatState.Mining;
            }
        }

        private void UpdateMining()
        {
            if (!IsTargetValid())
            {
                CancelTargetAndReturnIdle();
                return;
            }

            float speedMultiplier = ProductivityManager.Instance != null
                ? ProductivityManager.Instance.MiningSpeedMultiplier
                : 1.0f;

            _animTimer += Time.deltaTime * 16f * speedMultiplier;
            float tilt = Mathf.Sin(_animTimer) * 11f;
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

            bool depleted = _targetCell.CurrentOre.ApplyMining(miningPower * speedMultiplier * Time.deltaTime);
            if (!depleted)
            {
                return;
            }

            JellyType minedType = _targetCell.CurrentOre.Type;

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            if (gameManager != null)
            {
                gameManager.AddJelly(minedType, 1);
            }

            if (gridManager != null)
            {
                gridManager.ConsumeOre(_targetCell);
            }

            _targetCell = null;
            _searchTimer = 0f;
            ResetVisualTransform();
            CurrentState = CatState.Idle;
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
                    if (CurrentState != CatState.Slacking && CurrentState != CatState.Startled)
                    {
                        HideBubble();
                    }
                }
            }
        }

        private void UpdateIsoSortingOrder()
        {
            if (_spriteRenderer == null || gridManager == null)
            {
                return;
            }

            int order = gridManager.GetIsoSortingOrderForWorld(transform.position, 2);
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

        private void HideBubble()
        {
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
