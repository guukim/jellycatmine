using JellyMine.Core;
using JellyMine.Grid;
using UnityEngine;

namespace JellyMine.Cat
{
    public enum CatState
    {
        Idle = 0,
        MoveToOre = 1,
        Mining = 2
    }

    [RequireComponent(typeof(SpriteRenderer))]
    public class CatAgent : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameManager gameManager;

        [Header("Movement & Mining")]
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float miningPower = 1.0f;
        [SerializeField] private float stopDistance = 0.2f;
        [SerializeField] private float idleSearchInterval = 0.25f;

        private SpriteRenderer _spriteRenderer;
        private GridCell _targetCell;
        private float _searchTimer;
        private float _animTimer;
        private Vector3 _baseScale;

        public CatState CurrentState { get; private set; } = CatState.Idle;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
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
        }

        private void Update()
        {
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
            }
        }

        private void OnDisable()
        {
            ReleaseTargetCell();
        }

        private void OnDestroy()
        {
            ReleaseTargetCell();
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

            Vector3 targetPos = _targetCell.WorldPosition;
            Vector3 currentPos = transform.position;
            Vector3 delta = targetPos - currentPos;

            if (Mathf.Abs(delta.x) > 0.01f && _spriteRenderer != null)
            {
                _spriteRenderer.flipX = delta.x < 0f;
            }

            Vector3 nextPos = Vector3.MoveTowards(currentPos, targetPos, moveSpeed * Time.deltaTime);
            transform.position = nextPos;

            // Simple walk hop feel
            _animTimer += Time.deltaTime * 12f;
            float hop = 1f + Mathf.Abs(Mathf.Sin(_animTimer)) * 0.08f;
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

            // Simple mining wiggle animation
            _animTimer += Time.deltaTime * 16f;
            float tilt = Mathf.Sin(_animTimer) * 10f;
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

            bool depleted = _targetCell.CurrentOre.ApplyMining(miningPower * Time.deltaTime);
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
