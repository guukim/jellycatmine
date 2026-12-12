using JellyMine.Core;
using UnityEngine;

namespace JellyMine.Grid
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class JellyOre : MonoBehaviour
    {
        [SerializeField] private float maxDurability = 1.5f;

        private SpriteRenderer _spriteRenderer;
        private Vector3 _baseScale = Vector3.one;
        private float _currentDurability;
        private float _pulseTimer;

        public JellyType Type { get; private set; }
        public GridCell Cell { get; private set; }
        public float ProgressNormalized => maxDurability > 0f
            ? Mathf.Clamp01(1f - (_currentDurability / maxDurability))
            : 1f;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Initialize(
            JellyType type,
            GridCell cell,
            Sprite sprite,
            int sortingOrder,
            float durability = 1.5f,
            bool tintWithMetadataColor = false,
            float scaleOverride = 1.0f)
        {
            Type = type;
            Cell = cell;
            maxDurability = Mathf.Max(0.1f, durability);
            _currentDurability = maxDurability;
            _pulseTimer = 0f;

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

            float scale = (type == JellyType.Golden ? 1.08f : 1.0f) * scaleOverride;
            _baseScale = new Vector3(scale, scale, 1f);
            transform.localScale = _baseScale;
            name = $"젤리광석_{JellyMetadata.GetDisplayName(type)}_{cell.X}_{cell.Y}";
        }

        public bool ApplyMining(float amount)
        {
            if (amount <= 0f)
            {
                return false;
            }

            _currentDurability -= amount;
            _pulseTimer += Time.deltaTime * 18f;

            float shrink = Mathf.Lerp(1.0f, 0.55f, ProgressNormalized);
            float wobble = 1.0f + Mathf.Sin(_pulseTimer) * 0.08f;
            transform.localScale = new Vector3(
                _baseScale.x * shrink * wobble,
                _baseScale.y * shrink * (2f - wobble),
                1f);

            return _currentDurability <= 0f;
        }
    }
}
