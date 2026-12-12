using JellyMine.Core;
using UnityEngine;

namespace JellyMine.Grid
{
    public class PanelDecorController : MonoBehaviour
    {
        public static PanelDecorController Instance { get; private set; }

        public const int PanelSortingOrder = -20;

        [Header("좌·우 패널 슬롯 렌더러")]
        [SerializeField] private SpriteRenderer leftPanelRenderer;
        [SerializeField] private SpriteRenderer rightPanelRenderer;

        [Header("좌측 패널 전용 스프라이트 (북서쪽 경계)")]
        [SerializeField] private Sprite leftSafetySprite;
        [SerializeField] private Sprite leftBannerSprite;
        [SerializeField] private Sprite leftDangerSprite;

        [Header("우측 패널 전용 스프라이트 (북동쪽 경계)")]
        [SerializeField] private Sprite rightSafetySprite;
        [SerializeField] private Sprite rightBannerSprite;
        [SerializeField] private Sprite rightDangerSprite;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureNoFlip();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                ApplyPanels(GameManager.Instance.LeftPanel, GameManager.Instance.RightPanel);
            }
            else
            {
                ApplyPanels(PanelType.None, PanelType.None);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ApplyPanels(PanelType leftPanel, PanelType rightPanel)
        {
            ApplySingleSlot(leftPanelRenderer, leftPanel, isRightSlot: false);
            ApplySingleSlot(rightPanelRenderer, rightPanel, isRightSlot: true);
        }

        private void ApplySingleSlot(SpriteRenderer targetRenderer, PanelType panel, bool isRightSlot)
        {
            if (targetRenderer == null)
            {
                return;
            }

            // 좌/우 전용 아트를 사용하므로 flipX는 항상 false 유지
            targetRenderer.flipX = false;
            targetRenderer.color = Color.white;
            targetRenderer.sortingOrder = PanelSortingOrder;

            if (panel == PanelType.None)
            {
                targetRenderer.sprite = null;
                targetRenderer.enabled = false;
                return;
            }

            Sprite sprite = ResolvePanelSprite(panel, isRightSlot);
            targetRenderer.sprite = sprite;
            targetRenderer.enabled = sprite != null;
        }

        private Sprite ResolvePanelSprite(PanelType panel, bool isRightSlot)
        {
            switch (panel)
            {
                case PanelType.SafetySign:
                    return isRightSlot ? rightSafetySprite : leftSafetySprite;
                case PanelType.JellyBanner:
                    return isRightSlot ? rightBannerSprite : leftBannerSprite;
                case PanelType.DangerSign:
                    return isRightSlot ? rightDangerSprite : leftDangerSprite;
                default:
                    return null;
            }
        }

        private void EnsureNoFlip()
        {
            if (leftPanelRenderer != null)
            {
                leftPanelRenderer.flipX = false;
                leftPanelRenderer.sortingOrder = PanelSortingOrder;
            }

            if (rightPanelRenderer != null)
            {
                rightPanelRenderer.flipX = false;
                rightPanelRenderer.sortingOrder = PanelSortingOrder;
            }
        }
    }
}
