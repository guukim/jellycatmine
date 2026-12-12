using JellyMine.Core;
using UnityEngine;

namespace JellyMine.Grid
{
    public class IslandThemeManager : MonoBehaviour
    {
        public static IslandThemeManager Instance { get; private set; }

        [Header("연결 참조")]
        [SerializeField] private SpriteRenderer islandRenderer;

        [Header("섬 테마 스프라이트 3종")]
        [SerializeField] private Sprite springCherrySprite;
        [SerializeField] private Sprite starryNightSprite;
        [SerializeField] private Sprite sweetBakerySprite;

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
            if (GameManager.Instance != null)
            {
                ApplyTheme(GameManager.Instance.ActiveTheme);
            }
            else
            {
                ApplyTheme(IslandThemeType.SpringCherry);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ApplyTheme(IslandThemeType theme)
        {
            if (islandRenderer == null)
            {
                return;
            }

            Sprite targetSprite = ResolveThemeSprite(theme);
            if (targetSprite != null)
            {
                islandRenderer.sprite = targetSprite;
                islandRenderer.color = Color.white;
                islandRenderer.sortingOrder = GridManager.IslandSortingOrder;
            }
        }

        private Sprite ResolveThemeSprite(IslandThemeType theme)
        {
            switch (theme)
            {
                case IslandThemeType.StarryNight:
                    return starryNightSprite != null ? starryNightSprite : springCherrySprite;
                case IslandThemeType.SweetBakery:
                    return sweetBakerySprite != null ? sweetBakerySprite : springCherrySprite;
                default:
                    return springCherrySprite;
            }
        }
    }
}
