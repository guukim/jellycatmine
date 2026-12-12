using JellyMine.Core;
using UnityEngine;

namespace JellyMine.Grid
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class JellyOre : MonoBehaviour
    {
        [SerializeField] private float maxDurability = 1.6f;

        private SpriteRenderer _spriteRenderer;
        private Vector3 _baseScale = Vector3.one;
        private float _pulseTimer;
        private float _reactionTimer;

        public JellyType Type { get; private set; }
        public GridCell Cell { get; private set; }
        public bool IsPermanentVein { get; private set; } = true;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (_reactionTimer > 0f)
            {
                _reactionTimer -= Time.deltaTime;
                if (_reactionTimer > 0f)
                {
                    float t = _reactionTimer / 0.25f;
                    float wobble = Mathf.Sin(t * Mathf.PI * 3f) * 0.14f * t;
                    transform.localScale = new Vector3(
                        _baseScale.x * (1f + wobble),
                        _baseScale.y * (1f - wobble),
                        1f);
                }
                else
                {
                    transform.localScale = _baseScale;
                }
            }
        }

        public void InitializeVein(
            JellyType type,
            GridCell cell,
            Sprite sprite,
            int sortingOrder,
            bool tintWithMetadataColor = false,
            float scaleOverride = 1.18f)
        {
            Type = type;
            Cell = cell;
            IsPermanentVein = true;
            _pulseTimer = 0f;
            _reactionTimer = 0f;

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (sprite != null)
            {
                _spriteRenderer.sprite = sprite;
            }

            _spriteRenderer.color = tintWithMetadataColor ? JellyMetadata.GetColor(type) : Color.white;
            _spriteRenderer.sortingOrder = sortingOrder;

            _baseScale = new Vector3(scaleOverride, scaleOverride, 1f);
            transform.localScale = _baseScale;
            name = $"고정광맥_{JellyMetadata.GetDisplayName(type)}_{cell.X}_{cell.Y}";
        }

        public void PlayMiningHitPulse()
        {
            _pulseTimer += Time.deltaTime * 20f;
            float wobble = 1.0f + Mathf.Sin(_pulseTimer) * 0.06f;
            transform.localScale = new Vector3(
                _baseScale.x * wobble,
                _baseScale.y * (2f - wobble),
                1f);
        }

        public void ResetVisualScale()
        {
            if (_reactionTimer <= 0f)
            {
                transform.localScale = _baseScale;
            }
        }

        public void PlayBurstReaction()
        {
            _reactionTimer = 0.25f;
        }
    }
}
