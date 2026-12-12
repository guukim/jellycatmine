using System;
using JellyMine.Core;
using JellyMine.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JellyMine.Grid
{
    public class PlacementController : MonoBehaviour
    {
        public static PlacementController Instance { get; private set; }

        [Header("연결 참조")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Sprite highlightDiamondSprite;

        [Header("꾸미기 팔레트 UI")]
        [SerializeField] private GameObject placementBarPanel;
        [SerializeField] private Button puddingSelectButton;
        [SerializeField] private Text puddingSelectButtonText;
        [SerializeField] private Image puddingSelectButtonImage;
        [SerializeField] private Button catnipSelectButton;
        [SerializeField] private Text catnipSelectButtonText;
        [SerializeField] private Image catnipSelectButtonImage;
        [SerializeField] private Button snackBowlSelectButton;
        [SerializeField] private Text snackBowlSelectButtonText;
        [SerializeField] private Image snackBowlSelectButtonImage;
        [SerializeField] private Button exitPlacementButton;
        [SerializeField] private Text helperStatusText;

        [Header("하이라이트 색상")]
        [SerializeField] private Color validEmptyColor = new Color(0.32f, 0.96f, 0.68f, 0.42f);
        [SerializeField] private Color placedDecoColor = new Color(1.00f, 0.78f, 0.25f, 0.44f);
        [SerializeField] private Color blockedCellColor = new Color(0.95f, 0.36f, 0.36f, 0.18f);
        [SerializeField] private Color selectedBtnColor = new Color(0.90f, 0.62f, 0.22f, 1f);
        [SerializeField] private Color unselectedBtnColor = new Color(0.24f, 0.23f, 0.34f, 1f);

        private Transform _highlightsRoot;
        private SpriteRenderer[,] _highlightRenderers;
        private DecoType _selectedDeco = DecoType.PuddingTrampoline;
        private Font _runtimeOsFont;
        private string _tempFeedback;
        private float _tempFeedbackTimer;

        public bool IsPlacementMode { get; private set; }
        public event Action<bool> OnPlacementModeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ApplyPaletteFont();

            if (placementBarPanel != null)
            {
                placementBarPanel.SetActive(false);
            }
        }

        private void Start()
        {
            ResolveReferences();
            BindButtons();
            BuildHighlightPool();

            if (gameManager != null)
            {
                gameManager.OnProgressionChanged += RefreshPaletteUI;
            }

            SetPlacementMode(false);
        }

        private void Update()
        {
            if (!IsPlacementMode)
            {
                return;
            }

            if (_tempFeedbackTimer > 0f)
            {
                _tempFeedbackTimer -= Time.unscaledDeltaTime;
                if (_tempFeedbackTimer <= 0f)
                {
                    _tempFeedback = null;
                    RefreshPaletteUI();
                }
            }

            UpdateHighlightsAndInput();
        }

        private void OnDestroy()
        {
            if (gameManager != null)
            {
                gameManager.OnProgressionChanged -= RefreshPaletteUI;
            }

            if (puddingSelectButton != null)
            {
                puddingSelectButton.onClick.RemoveAllListeners();
            }

            if (catnipSelectButton != null)
            {
                catnipSelectButton.onClick.RemoveAllListeners();
            }

            if (snackBowlSelectButton != null)
            {
                snackBowlSelectButton.onClick.RemoveAllListeners();
            }

            if (exitPlacementButton != null)
            {
                exitPlacementButton.onClick.RemoveAllListeners();
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ResolveReferences()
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

        private void ApplyPaletteFont()
        {
            if (placementBarPanel == null)
            {
                return;
            }

            _runtimeOsFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "NanumGothic", "Segoe UI", "Arial" },
                12);

            if (_runtimeOsFont == null)
            {
                return;
            }

            Text[] texts = placementBarPanel.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                {
                    texts[i].font = _runtimeOsFont;
                }
            }
        }

        private void BindButtons()
        {
            if (puddingSelectButton != null)
            {
                puddingSelectButton.onClick.RemoveAllListeners();
                puddingSelectButton.onClick.AddListener(() => SelectDeco(DecoType.PuddingTrampoline));
            }

            if (catnipSelectButton != null)
            {
                catnipSelectButton.onClick.RemoveAllListeners();
                catnipSelectButton.onClick.AddListener(() => SelectDeco(DecoType.CatnipCushion));
            }

            if (snackBowlSelectButton != null)
            {
                snackBowlSelectButton.onClick.RemoveAllListeners();
                snackBowlSelectButton.onClick.AddListener(() => SelectDeco(DecoType.SnackBowl));
            }

            if (exitPlacementButton != null)
            {
                exitPlacementButton.onClick.RemoveAllListeners();
                exitPlacementButton.onClick.AddListener(() => SetPlacementMode(false));
            }
        }

        private void BuildHighlightPool()
        {
            ResolveReferences();
            if (gridManager == null || _highlightRenderers != null)
            {
                return;
            }

            GameObject rootObj = new GameObject("배치하이라이트묶음");
            rootObj.transform.SetParent(transform, false);
            _highlightsRoot = rootObj.transform;

            int cols = gridManager.Columns;
            int rows = gridManager.Rows;
            _highlightRenderers = new SpriteRenderer[cols, rows];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    GameObject tileObj = new GameObject($"하이라이트_{x}_{y}");
                    tileObj.transform.SetParent(_highlightsRoot, false);
                    tileObj.transform.position = gridManager.GridToIsoWorld(x, y);
                    tileObj.transform.localScale = Vector3.one;

                    SpriteRenderer sr = tileObj.AddComponent<SpriteRenderer>();
                    sr.sprite = highlightDiamondSprite;
                    sr.color = validEmptyColor;
                    sr.sortingOrder = GridManager.IslandSortingOrder + 5;
                    _highlightRenderers[x, y] = sr;
                }
            }

            rootObj.SetActive(false);
        }

        public void TogglePlacementMode()
        {
            SetPlacementMode(!IsPlacementMode);
        }

        public void SetPlacementMode(bool enabled)
        {
            ResolveReferences();
            BuildHighlightPool();

            IsPlacementMode = enabled;

            if (enabled)
            {
                // 시야 확보를 위해 열려 있는 다른 팝업 닫기
                ShopPopupUI shop = FindFirstObjectByType<ShopPopupUI>(FindObjectsInactive.Include);
                if (shop != null)
                {
                    shop.Close();
                }

                MarketPopupUI market = FindFirstObjectByType<MarketPopupUI>(FindObjectsInactive.Include);
                if (market != null)
                {
                    market.Close();
                }

                // 보유 중인 데코가 있으면 자동 선택
                if (gameManager != null && gameManager.GetDecoCount(_selectedDeco) <= 0)
                {
                    DecoType[] allDecos = ShopCatalog.AllDecoTypes;
                    for (int i = 0; i < allDecos.Length; i++)
                    {
                        if (gameManager.GetDecoCount(allDecos[i]) > 0)
                        {
                            _selectedDeco = allDecos[i];
                            break;
                        }
                    }
                }
            }

            if (_highlightsRoot != null)
            {
                _highlightsRoot.gameObject.SetActive(enabled);
            }

            if (placementBarPanel != null)
            {
                placementBarPanel.SetActive(enabled);
            }

            RefreshPaletteUI();
            OnPlacementModeChanged?.Invoke(IsPlacementMode);

            if (enabled)
            {
                Debug.Log("[꾸미기] 5x5 데코 배치 모드를 켰습니다. 빈 칸 클릭: 배치 / 데코 칸 클릭·우클릭: 회수");
            }
        }

        public void SelectDeco(DecoType type)
        {
            _selectedDeco = type;
            RefreshPaletteUI();
        }

        private void RefreshPaletteUI()
        {
            ResolveReferences();
            int puddingCount = gameManager != null ? gameManager.GetDecoCount(DecoType.PuddingTrampoline) : 0;
            int catnipCount = gameManager != null ? gameManager.GetDecoCount(DecoType.CatnipCushion) : 0;
            int snackCount = gameManager != null ? gameManager.GetDecoCount(DecoType.SnackBowl) : 0;

            if (puddingSelectButtonText != null)
            {
                puddingSelectButtonText.text = $"푸딩 ({puddingCount})";
            }

            if (puddingSelectButtonImage != null)
            {
                puddingSelectButtonImage.color = _selectedDeco == DecoType.PuddingTrampoline
                    ? selectedBtnColor
                    : unselectedBtnColor;
            }

            if (catnipSelectButtonText != null)
            {
                catnipSelectButtonText.text = $"캣닙방석 ({catnipCount})";
            }

            if (catnipSelectButtonImage != null)
            {
                catnipSelectButtonImage.color = _selectedDeco == DecoType.CatnipCushion
                    ? selectedBtnColor
                    : unselectedBtnColor;
            }

            if (snackBowlSelectButtonText != null)
            {
                snackBowlSelectButtonText.text = $"밥그릇 ({snackCount})";
            }

            if (snackBowlSelectButtonImage != null)
            {
                snackBowlSelectButtonImage.color = _selectedDeco == DecoType.SnackBowl
                    ? selectedBtnColor
                    : unselectedBtnColor;
            }

            if (helperStatusText != null)
            {
                helperStatusText.text = !string.IsNullOrEmpty(_tempFeedback)
                    ? _tempFeedback
                    : "빈 칸 클릭: 배치  |  데코 칸 클릭·우클릭: 회수";
            }
        }

        private void ShowTempFeedback(string message)
        {
            _tempFeedback = message;
            _tempFeedbackTimer = 1.6f;
            RefreshPaletteUI();
        }

        private void UpdateHighlightsAndInput()
        {
            if (gridManager == null || _highlightRenderers == null)
            {
                return;
            }

            Camera cam = Camera.main;
            GridCell hoveredCell = null;
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!pointerOverUi && cam != null && TryGetPointerScreenPosition(out Vector2 screenPos))
            {
                Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
                gridManager.TryWorldToGridCell(worldPos, out hoveredCell);
            }

            int cols = gridManager.Columns;
            int rows = gridManager.Rows;
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    GridCell cell = gridManager.GetCell(x, y);
                    SpriteRenderer sr = _highlightRenderers[x, y];
                    if (cell == null || sr == null)
                    {
                        continue;
                    }

                    Color baseColor;
                    if (cell.HasDeco)
                    {
                        baseColor = placedDecoColor;
                    }
                    else if (cell.CanPlaceDeco)
                    {
                        baseColor = validEmptyColor;
                    }
                    else
                    {
                        baseColor = blockedCellColor;
                    }

                    if (hoveredCell == cell)
                    {
                        baseColor.a = Mathf.Clamp01(baseColor.a + 0.28f);
                    }

                    sr.color = baseColor;
                }
            }

            if (pointerOverUi || hoveredCell == null)
            {
                return;
            }

            if (WasRightMousePressed())
            {
                TryRetrieveDecoAtCell(hoveredCell);
                return;
            }

            if (WasLeftMousePressed())
            {
                if (hoveredCell.HasDeco)
                {
                    TryRetrieveDecoAtCell(hoveredCell);
                }
                else if (hoveredCell.CanPlaceDeco)
                {
                    TryPlaceSelectedDecoAtCell(hoveredCell);
                }
                else
                {
                    ShowTempFeedback("고정 광맥·광차 구역에는 배치할 수 없습니다.");
                }
            }
        }

        private void TryPlaceSelectedDecoAtCell(GridCell cell)
        {
            ResolveReferences();
            if (gameManager == null || gridManager == null)
            {
                return;
            }

            DecoFunctionType funcType = DecoCatalog.GetFunctionType(_selectedDeco);
            string activeSkinId = gameManager.GetActiveSkinForFunction(funcType);

            if (gridManager.HasPlacedSkin(activeSkinId))
            {
                ShowTempFeedback($"{ShopCatalog.GetDecoName(_selectedDeco)}은(는) 이미 섬에 배치되어 있습니다.");
                return;
            }

            if (gameManager.GetDecoCount(_selectedDeco) <= 0)
            {
                ShowTempFeedback($"보유한 {ShopCatalog.GetDecoName(_selectedDeco)}이(가) 없습니다. 상점에서 구매하세요!");
                return;
            }

            bool alreadyHasSameFunction = gridManager.GetPlacedDecoCountByFunction(funcType) >= 1;
            if (gridManager.TryPlaceDeco(cell.X, cell.Y, _selectedDeco, activeSkinId))
            {
                gameManager.TryConsumeDecoFromInventory(_selectedDeco);
                ShowTempFeedback(alreadyHasSameFunction
                    ? $"{ShopCatalog.GetDecoName(_selectedDeco)} 장식용 배치 완료!"
                    : $"{ShopCatalog.GetDecoName(_selectedDeco)} 배치 완료!");
                Debug.Log($"[꾸미기] ({cell.X},{cell.Y}) 칸에 '{ShopCatalog.GetDecoName(_selectedDeco)}' (스킨:{activeSkinId}) 배치 완료.");
            }
        }

        private void TryRetrieveDecoAtCell(GridCell cell)
        {
            ResolveReferences();
            if (gameManager == null || gridManager == null)
            {
                return;
            }

            if (gridManager.TryRemoveDeco(cell.X, cell.Y, out DecoType removed))
            {
                gameManager.ReturnDecoToInventory(removed);
                ShowTempFeedback($"{ShopCatalog.GetDecoName(removed)} 회수 완료!");
                Debug.Log($"[꾸미기] ({cell.X},{cell.Y}) 칸의 '{ShopCatalog.GetDecoName(removed)}'을(를) 인벤토리로 회수했습니다.");
            }
        }

        private static bool TryGetPointerScreenPosition(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                pos = Mouse.current.position.ReadValue();
                return true;
            }

            pos = Vector2.zero;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            pos = Input.mousePosition;
            return true;
#else
            pos = Vector2.zero;
            return false;
#endif
        }

        private static bool WasLeftMousePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        private static bool WasRightMousePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(1);
#else
            return false;
#endif
        }
    }
}
