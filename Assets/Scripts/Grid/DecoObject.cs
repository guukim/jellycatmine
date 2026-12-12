using JellyMine.Core;
using UnityEngine;

namespace JellyMine.Grid
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class DecoObject : MonoBehaviour
    {
        private SpriteRenderer _spriteRenderer;
        private Vector3 _baseScale = Vector3.one;
        private float _bounceAnimTimer;

        public DecoType Type { get; private set; }
        public DecoFunctionType FunctionType { get; private set; }
        public string SkinId { get; private set; }
        public GridCell Cell { get; private set; }

        // 동일 기능 타입 중 섬에서 실제 상호작용 효과를 발동하는 대표 1개 여부
        public bool IsPrimaryFunctionalInstance { get; set; }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (_bounceAnimTimer > 0f)
            {
                _bounceAnimTimer -= Time.deltaTime;
                if (_bounceAnimTimer > 0f)
                {
                    float t = _bounceAnimTimer / 0.45f;
                    float wobble = Mathf.Sin(t * Mathf.PI * 3f) * 0.22f * t;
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

        public void Initialize(
            DecoType type,
            string skinId,
            DecoFunctionType functionType,
            GridCell cell,
            Sprite sprite,
            int sortingOrder,
            float scale = 1.0f)
        {
            Type = type;
            SkinId = DecoCatalog.ResolveSkinId(skinId, type);
            FunctionType = functionType;
            Cell = cell;
            _bounceAnimTimer = 0f;

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (sprite != null)
            {
                _spriteRenderer.sprite = sprite;
            }

            _spriteRenderer.color = Color.white;
            _spriteRenderer.sortingOrder = sortingOrder;

            _baseScale = new Vector3(scale, scale, 1f);
            transform.localScale = _baseScale;
            name = $"데코_{ShopCatalog.GetDecoShortName(type)}_{cell.X}_{cell.Y}";
        }

        public void PlayBounceReaction()
        {
            _bounceAnimTimer = 0.45f;
        }
    }
}
