using JellyMine.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JellyMine.Market
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class GoldenTruckController : MonoBehaviour
    {
        private enum TruckState
        {
            Hidden = 0,
            Entering = 1,
            Parked = 2,
            Exiting = 3
        }

        [Header("연결 참조")]
        [SerializeField] private MarketManager marketManager;
        [SerializeField] private MarketPopupUI marketPopupUI;
        [SerializeField] private GameObject bonusBannerRoot;
        [SerializeField] private Text bonusBannerText;

        [Header("이동 및 위치 설정")]
        [SerializeField] private float laneY = -3.45f;
        [SerializeField] private float enterStartX = 6.5f;
        [SerializeField] private float parkedX = 0f;
        [SerializeField] private float exitEndX = -6.5f;
        [SerializeField] private float enterSmoothTime = 0.45f;
        [SerializeField] private float exitSpeed = 6.5f;
        [SerializeField] private float arriveThreshold = 0.03f;

        private SpriteRenderer _spriteRenderer;
        private BoxCollider2D _boxCollider;
        private TruckState _state = TruckState.Hidden;
        private float _velocityX;
        private Vector3 _bannerBaseLocalPos;
        private float _bobTimer;
        private Font _runtimeOsFont;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _boxCollider = GetComponent<BoxCollider2D>();

            if (bonusBannerRoot != null)
            {
                _bannerBaseLocalPos = bonusBannerRoot.transform.localPosition;
            }

            ApplyBannerFont();
            SetHiddenImmediate();
        }

        private void Start()
        {
            ResolveReferences();

            if (marketManager != null)
            {
                marketManager.OnTruckStateChanged += HandleTruckStateChanged;
                if (marketManager.isTruckActive)
                {
                    StartEnterAnimation();
                }
                else
                {
                    SetHiddenImmediate();
                }
            }
        }

        private void Update()
        {
            UpdateMovement();
            UpdateBannerBob();
            HandleTruckClick();
        }

        private void OnDestroy()
        {
            if (marketManager != null)
            {
                marketManager.OnTruckStateChanged -= HandleTruckStateChanged;
            }
        }

        private void ResolveReferences()
        {
            if (marketManager == null)
            {
                marketManager = MarketManager.Instance;
            }

            if (marketPopupUI == null)
            {
                marketPopupUI = FindFirstObjectByType<MarketPopupUI>(FindObjectsInactive.Include);
            }
        }

        private void ApplyBannerFont()
        {
            if (bonusBannerText == null)
            {
                return;
            }

            _runtimeOsFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "NanumGothic", "Segoe UI", "Arial" },
                16);

            if (_runtimeOsFont != null)
            {
                bonusBannerText.font = _runtimeOsFont;
            }

            bonusBannerText.text = "+20% 매입!";
        }

        private void HandleTruckStateChanged(bool isActive)
        {
            if (isActive)
            {
                StartEnterAnimation();
            }
            else
            {
                StartExitAnimation();
            }
        }

        private void StartEnterAnimation()
        {
            if (_state == TruckState.Hidden || _state == TruckState.Exiting)
            {
                transform.position = new Vector3(enterStartX, laneY, 0f);
                _velocityX = 0f;
            }

            _spriteRenderer.enabled = true;
            _boxCollider.enabled = true;
            SetBannerVisible(true);
            _state = TruckState.Entering;
        }

        private void StartExitAnimation()
        {
            if (_state == TruckState.Hidden)
            {
                return;
            }

            SetBannerVisible(false);
            _state = TruckState.Exiting;
        }

        private void SetHiddenImmediate()
        {
            _state = TruckState.Hidden;
            _velocityX = 0f;
            transform.position = new Vector3(enterStartX, laneY, 0f);
            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = false;
            }

            if (_boxCollider != null)
            {
                _boxCollider.enabled = false;
            }

            SetBannerVisible(false);
        }

        private void UpdateMovement()
        {
            if (_state == TruckState.Entering)
            {
                Vector3 pos = transform.position;
                pos.x = Mathf.SmoothDamp(pos.x, parkedX, ref _velocityX, enterSmoothTime, 14f, Time.deltaTime);
                pos.y = laneY;
                transform.position = pos;

                if (Mathf.Abs(pos.x - parkedX) <= arriveThreshold)
                {
                    transform.position = new Vector3(parkedX, laneY, 0f);
                    _velocityX = 0f;
                    _state = TruckState.Parked;
                }
            }
            else if (_state == TruckState.Exiting)
            {
                Vector3 pos = transform.position;
                pos.x = Mathf.MoveTowards(pos.x, exitEndX, exitSpeed * Time.deltaTime);
                pos.y = laneY;
                transform.position = pos;

                if (Mathf.Abs(pos.x - exitEndX) <= arriveThreshold)
                {
                    SetHiddenImmediate();
                }
            }
        }

        private void UpdateBannerBob()
        {
            if (bonusBannerRoot == null || !bonusBannerRoot.activeSelf)
            {
                return;
            }

            _bobTimer += Time.deltaTime * 4.5f;
            float offsetY = Mathf.Sin(_bobTimer) * 0.05f;
            bonusBannerRoot.transform.localPosition = _bannerBaseLocalPos + new Vector3(0f, offsetY, 0f);
        }

        private void HandleTruckClick()
        {
            if (_state != TruckState.Entering && _state != TruckState.Parked)
            {
                return;
            }

            if (!TryGetLeftClickScreenPosition(out Vector2 screenPos))
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 worldPoint = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            if (_boxCollider != null && _boxCollider.OverlapPoint(worldPoint))
            {
                ResolveReferences();
                if (marketPopupUI != null)
                {
                    marketPopupUI.Open();
                    Debug.Log("[황금트럭] 트럭을 클릭해 젤리 판매소 팝업을 열었습니다.");
                }
            }
        }

        private void SetBannerVisible(bool visible)
        {
            if (bonusBannerRoot != null)
            {
                bonusBannerRoot.SetActive(visible);
            }
        }

        private static bool TryGetLeftClickScreenPosition(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                screenPos = Mouse.current.position.ReadValue();
                return true;
            }

            screenPos = Vector2.zero;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0))
            {
                screenPos = Input.mousePosition;
                return true;
            }

            screenPos = Vector2.zero;
            return false;
#else
            screenPos = Vector2.zero;
            return false;
#endif
        }
    }
}
