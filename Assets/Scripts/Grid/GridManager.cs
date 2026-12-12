using System.Collections.Generic;
using JellyMine.Cat;
using JellyMine.Core;
using UnityEngine;
using UnityEngine.UI;

namespace JellyMine.Grid
{
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        public const int MaxActiveCatSlots = 4;
        public const int IslandSortingOrder = -100;

        [Header("5x5 아이소메트릭 그리드 배치 (island_5x5 정렬)")]
        [SerializeField] private int columns = 5;
        [SerializeField] private int rows = 5;
        [SerializeField] private float tileWidth = 1.562f;
        [SerializeField] private float tileHeight = 0.827f;
        [SerializeField] private Vector2 gridOriginOffset = new Vector2(0f, -0.685f);
        [SerializeField] private float veinHeightOffset = 0.0f;
        [SerializeField] private float veinSpriteScale = 1.18f;
        [SerializeField] private float cartHeightOffset = 0.0f;
        [SerializeField] private float cartSpriteScale = 1.0f;
        [SerializeField] private float decoHeightOffset = 0.0f;
        [SerializeField] private float decoSpriteScale = 1.0f;

        [Header("고정 작업 구역 좌표 (배치 잠금)")]
        [SerializeField] private Vector2Int strawberryVeinCoord = new Vector2Int(0, 4);
        [SerializeField] private Vector2Int lemonVeinCoord = new Vector2Int(2, 4);
        [SerializeField] private Vector2Int grapeVeinCoord = new Vector2Int(4, 4);
        [SerializeField] private Vector2Int dropoffCartCoord = new Vector2Int(2, 0);

        [Header("출근 고양이 슬롯 제한")]
        [SerializeField] private int maxActiveCats = MaxActiveCatSlots;

        [Header("픽셀 아트 스프라이트")]
        [SerializeField] private Sprite strawberryOreSprite;
        [SerializeField] private Sprite lemonOreSprite;
        [SerializeField] private Sprite grapeOreSprite;
        [SerializeField] private Sprite goldenOreSprite;
        [SerializeField] private Sprite mineCartSprite;

        [Header("고양이 및 기능성 데코 스프라이트")]
        [SerializeField] private Sprite catCheeseSprite;
        [SerializeField] private Sprite catCalicoSprite;
        [SerializeField] private Sprite catBlackSprite;
        [SerializeField] private Sprite puddingTrampolineSprite;
        [SerializeField] private Sprite catnipCushionSprite;
        [SerializeField] private Sprite snackBowlSprite;
        [SerializeField] private Sprite uiSquareSprite;

        [Header("계층 컨테이너")]
        [SerializeField] private Transform veinsRoot;
        [SerializeField] private Transform decosRoot;
        [SerializeField] private Transform catsRoot;

        private GridCell[,] _cells;
        private readonly List<GridCell> _veinCells = new List<GridCell>(3);
        private GridCell _dropoffCartCell;
        private Transform _dropoffCartTransform;
        private Vector3 _dropoffCartBaseScale = Vector3.one;
        private float _cartPulseTimer;

        private readonly List<CatAgent> _activeCats = new List<CatAgent>(MaxActiveCatSlots);
        private Sprite _fallbackSprite;
        private bool _hasSyncedInitialCats;

        public int Columns => columns;
        public int Rows => rows;
        public float TileWidth => tileWidth;
        public float TileHeight => tileHeight;
        public int MaxActiveCats => Mathf.Clamp(maxActiveCats, 1, MaxActiveCatSlots);
        public IReadOnlyList<CatAgent> ActiveCats => _activeCats;
        public GridCell DropoffCartCell => _dropoffCartCell;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            maxActiveCats = Mathf.Clamp(maxActiveCats, 1, MaxActiveCatSlots);
            EnsureRoots();
            BuildGridAndFixedWorkZones();
        }

        private void Start()
        {
            if (!_hasSyncedInitialCats && GameManager.Instance != null)
            {
                SyncCatsWithOwnedList(GameManager.Instance.OwnedCats);
            }
        }

        private void Update()
        {
            UpdateDropoffCartPulse();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public Vector3 GridToIsoWorld(int x, int y)
        {
            float isoX = (x - y) * tileWidth * 0.5f;
            float isoY = (x + y) * tileHeight * 0.5f;
            return new Vector3(isoX + gridOriginOffset.x, isoY + gridOriginOffset.y, 0f);
        }

        public bool TryWorldToGridCell(Vector3 worldPos, out GridCell cell)
        {
            cell = null;
            if (_cells == null)
            {
                return false;
            }

            float halfW = Mathf.Max(0.01f, tileWidth * 0.5f);
            float halfH = Mathf.Max(0.01f, tileHeight * 0.5f);
            float dx = (worldPos.x - gridOriginOffset.x) / halfW;
            float dy = (worldPos.y - gridOriginOffset.y) / halfH;

            int gx = Mathf.RoundToInt((dx + dy) * 0.5f);
            int gy = Mathf.RoundToInt((dy - dx) * 0.5f);

            if (gx < 0 || gx >= columns || gy < 0 || gy >= rows)
            {
                return false;
            }

            Vector3 center = GridToIsoWorld(gx, gy);
            float normX = Mathf.Abs(worldPos.x - center.x) / halfW;
            float normY = Mathf.Abs(worldPos.y - center.y) / halfH;
            if (normX + normY > 1.15f)
            {
                return false;
            }

            cell = _cells[gx, gy];
            return true;
        }

        public int GetIsoSortingOrder(int x, int y, int layerOffset = 0)
        {
            int depthOrder = 10 + (10 - (x + y)) * 4;
            return Mathf.Max(10, depthOrder) + layerOffset;
        }

        public int GetIsoSortingOrderForWorld(Vector3 worldPos, int layerOffset = 0)
        {
            float halfH = Mathf.Max(0.01f, tileHeight * 0.5f);
            float gridSum = (worldPos.y - gridOriginOffset.y) / halfH;
            int depthOrder = 10 + Mathf.RoundToInt((10f - gridSum) * 4f);
            return Mathf.Max(10, depthOrder) + layerOffset;
        }

        public GridCell GetCell(int x, int y)
        {
            if (_cells == null || x < 0 || x >= columns || y < 0 || y >= rows)
            {
                return null;
            }

            return _cells[x, y];
        }

        public Sprite GetJellySprite(JellyType type)
        {
            switch (type)
            {
                case JellyType.Strawberry: return strawberryOreSprite != null ? strawberryOreSprite : GetFallbackSprite();
                case JellyType.Lemon: return lemonOreSprite != null ? lemonOreSprite : GetFallbackSprite();
                case JellyType.Grape: return grapeOreSprite != null ? grapeOreSprite : GetFallbackSprite();
                case JellyType.Golden: return goldenOreSprite != null ? goldenOreSprite : GetFallbackSprite();
                default: return GetFallbackSprite();
            }
        }

        public JellyType RollRandomJellyType()
        {
            float bonusChance = ProductivityManager.Instance != null
                ? ProductivityManager.Instance.GoldenDropBonus
                : 0f;

            float effectiveGoldenChance = Mathf.Clamp01(0.05f + bonusChance);
            if (Random.value < effectiveGoldenChance)
            {
                return JellyType.Golden;
            }

            JellyType[] normalTypes = JellyMetadata.MarketTypes;
            return normalTypes[Random.Range(0, normalTypes.Length)];
        }

        // 가장 작업 인원이 적은 고정 광맥을 우선 선택(동률 시 랜덤/거리 고려)
        public GridCell PickBestOreVein(Vector3 fromPosition)
        {
            if (_veinCells.Count == 0)
            {
                return null;
            }

            int minMiners = int.MaxValue;
            for (int i = 0; i < _veinCells.Count; i++)
            {
                if (_veinCells[i].activeMinersCount < minMiners)
                {
                    minMiners = _veinCells[i].activeMinersCount;
                }
            }

            List<GridCell> candidates = new List<GridCell>(3);
            for (int i = 0; i < _veinCells.Count; i++)
            {
                if (_veinCells[i].activeMinersCount == minMiners)
                {
                    candidates.Add(_veinCells[i]);
                }
            }

            GridCell chosen = candidates[Random.Range(0, candidates.Count)];
            chosen.activeMinersCount += 1;
            return chosen;
        }

        public void ReleaseVeinWorker(GridCell cell)
        {
            if (cell != null && cell.activeMinersCount > 0)
            {
                cell.activeMinersCount -= 1;
            }
        }

        public Vector3 GetDropoffCartWorldPosition()
        {
            if (_dropoffCartCell != null)
            {
                return _dropoffCartCell.WorldPosition;
            }

            return GridToIsoWorld(dropoffCartCoord.x, dropoffCartCoord.y);
        }

        public void PlayDropoffCartPulse()
        {
            _cartPulseTimer = 0.28f;
        }

        private void UpdateDropoffCartPulse()
        {
            if (_dropoffCartTransform == null || _cartPulseTimer <= 0f)
            {
                return;
            }

            _cartPulseTimer -= Time.deltaTime;
            if (_cartPulseTimer > 0f)
            {
                float t = _cartPulseTimer / 0.28f;
                float bounce = Mathf.Sin(t * Mathf.PI) * 0.14f;
                _dropoffCartTransform.localScale = new Vector3(
                    _dropoffCartBaseScale.x * (1f + bounce),
                    _dropoffCartBaseScale.y * (1f - bounce * 0.6f),
                    1f);
            }
            else
            {
                _dropoffCartTransform.localScale = _dropoffCartBaseScale;
            }
        }

        public bool TryReserveRandomAvailableDeco(out GridCell decoCell)
        {
            decoCell = null;
            if (_cells == null)
            {
                return false;
            }

            // 기능 타입(Trampoline, Cushion, Bowl)별로 활성 대표 1개만 상호작용 대상이 됩니다.
            List<GridCell> available = new List<GridCell>();
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    GridCell cell = _cells[x, y];
                    if (cell.CurrentDeco != null &&
                        cell.CurrentDeco.IsPrimaryFunctionalInstance &&
                        !cell.isDecoOccupied)
                    {
                        available.Add(cell);
                    }
                }
            }

            if (available.Count == 0)
            {
                return false;
            }

            decoCell = available[Random.Range(0, available.Count)];
            decoCell.isDecoOccupied = true;
            return true;
        }

        public bool TryGetRandomEmptyRestCell(out GridCell restCell)
        {
            restCell = null;
            if (_cells == null)
            {
                return false;
            }

            List<GridCell> emptyCells = new List<GridCell>(20);
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    GridCell cell = _cells[x, y];
                    if (cell.IsEmpty)
                    {
                        emptyCells.Add(cell);
                    }
                }
            }

            if (emptyCells.Count == 0)
            {
                return false;
            }

            restCell = emptyCells[Random.Range(0, emptyCells.Count)];
            return true;
        }

        public void ReleaseDecoOccupation(GridCell cell)
        {
            if (cell != null)
            {
                cell.isDecoOccupied = false;
            }
        }

        public int GetPlacedDecoCount(DecoType type)
        {
            if (_cells == null)
            {
                return 0;
            }

            int count = 0;
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    if (_cells[x, y].CurrentDeco != null && _cells[x, y].CurrentDeco.Type == type)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        public int GetPlacedDecoCountByFunction(DecoFunctionType funcType)
        {
            if (_cells == null)
            {
                return 0;
            }

            int count = 0;
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    if (_cells[x, y].CurrentDeco != null && _cells[x, y].CurrentDeco.FunctionType == funcType)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        public bool HasPlacedSkin(string skinId)
        {
            if (_cells == null || string.IsNullOrEmpty(skinId))
            {
                return false;
            }

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    if (_cells[x, y].CurrentDeco != null && _cells[x, y].CurrentDeco.SkinId == skinId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool TryPlaceDeco(int x, int y, DecoType type)
        {
            string activeSkinId = GameManager.Instance != null
                ? GameManager.Instance.GetActiveSkinForFunction(DecoCatalog.GetFunctionType(type))
                : DecoCatalog.GetDefaultSkinId(type);
            return TryPlaceDeco(x, y, type, activeSkinId);
        }

        public bool TryPlaceDeco(int x, int y, DecoType type, string skinId)
        {
            GridCell cell = GetCell(x, y);
            if (cell == null || !cell.CanPlaceDeco)
            {
                return false;
            }

            string resolvedSkinId = DecoCatalog.ResolveSkinId(skinId, type);
            if (HasPlacedSkin(resolvedSkinId))
            {
                return false;
            }

            EnsureRoots();

            DecoFunctionType funcType = DecoCatalog.GetFunctionType(resolvedSkinId, type);
            GameObject decoObj = new GameObject($"데코_{ShopCatalog.GetDecoShortName(type)}_{x}_{y}");
            decoObj.transform.SetParent(decosRoot, false);
            decoObj.transform.position = cell.WorldPosition + new Vector3(0f, decoHeightOffset, 0f);

            DecoObject deco = decoObj.AddComponent<DecoObject>();
            Sprite sprite = ResolveDecoSprite(resolvedSkinId, type);
            int sortingOrder = GetIsoSortingOrder(x, y, 1);
            deco.Initialize(type, resolvedSkinId, funcType, cell, sprite, sortingOrder, decoSpriteScale);

            cell.CurrentDeco = deco;
            cell.isDecoOccupied = false;

            RefreshActiveFunctionalDecos();
            return true;
        }

        // 같은 기능 타입의 가구/스킨이 여러 개 배치되어도 기능 타입별 1개에만 활성 효과 부여 (나머지는 순수 장식)
        public void RefreshActiveFunctionalDecos()
        {
            if (_cells == null)
            {
                return;
            }

            HashSet<DecoFunctionType> claimedFunctions = new HashSet<DecoFunctionType>();
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    DecoObject deco = _cells[x, y].CurrentDeco;
                    if (deco == null)
                    {
                        continue;
                    }

                    bool isPrimary = claimedFunctions.Add(deco.FunctionType);
                    deco.IsPrimaryFunctionalInstance = isPrimary;
                }
            }
        }

        public bool TryRemoveDeco(int x, int y, out DecoType removedType)
        {
            removedType = DecoType.PuddingTrampoline;
            GridCell cell = GetCell(x, y);
            if (cell == null || cell.CurrentDeco == null)
            {
                return false;
            }

            removedType = cell.CurrentDeco.Type;
            Destroy(cell.CurrentDeco.gameObject);
            cell.ClearDeco();
            RefreshActiveFunctionalDecos();
            return true;
        }

        public List<PlacedDecoRecord> GetPlacedDecoRecords()
        {
            List<PlacedDecoRecord> list = new List<PlacedDecoRecord>();
            if (_cells == null)
            {
                return list;
            }

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    GridCell cell = _cells[x, y];
                    if (cell.CurrentDeco != null)
                    {
                        list.Add(new PlacedDecoRecord(x, y, cell.CurrentDeco.Type, cell.CurrentDeco.SkinId));
                    }
                }
            }

            return list;
        }

        public void ClearAllDecos()
        {
            if (_cells == null)
            {
                return;
            }

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    GridCell cell = _cells[x, y];
                    if (cell.CurrentDeco != null)
                    {
                        Destroy(cell.CurrentDeco.gameObject);
                        cell.ClearDeco();
                    }
                }
            }
        }

        public void RestorePlacedDecos(List<PlacedDecoRecord> records)
        {
            ClearAllDecos();
            if (records == null || _cells == null)
            {
                return;
            }

            for (int i = 0; i < records.Count; i++)
            {
                PlacedDecoRecord rec = records[i];
                TryPlaceDeco(rec.x, rec.y, rec.decoType, rec.skinId);
            }

            RefreshActiveFunctionalDecos();
        }

        public bool TryRegisterCat(CatAgent cat)
        {
            if (cat == null)
            {
                return false;
            }

            if (_activeCats.Contains(cat))
            {
                return true;
            }

            if (_activeCats.Count >= MaxActiveCats)
            {
                Debug.LogWarning($"[그리드매니저] 동시 출근 고양이 최대 슬롯({MaxActiveCats}마리)을 초과하여 '{cat.name}'을(를) 대기 처리했습니다.");
                return false;
            }

            _activeCats.Add(cat);
            return true;
        }

        public void UnregisterCat(CatAgent cat)
        {
            if (cat != null)
            {
                _activeCats.Remove(cat);
            }
        }

        public void SyncCatsWithOwnedList(IReadOnlyList<CatType> ownedCats)
        {
            EnsureRoots();
            _hasSyncedInitialCats = true;

            CatAgent[] existing = FindObjectsByType<CatAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null)
                {
                    existing[i].gameObject.SetActive(false);
                    Destroy(existing[i].gameObject);
                }
            }

            _activeCats.Clear();

            for (int i = 0; i < _veinCells.Count; i++)
            {
                _veinCells[i].activeMinersCount = 0;
            }

            if (ownedCats == null || ownedCats.Count == 0)
            {
                SpawnCat(CatType.Cheese, 0);
                return;
            }

            int count = Mathf.Min(ownedCats.Count, MaxActiveCats);
            for (int i = 0; i < count; i++)
            {
                SpawnCat(ownedCats[i], i);
            }
        }

        public CatAgent SpawnCat(CatType type, int slotIndexHint = -1)
        {
            EnsureRoots();
            CleanupDeadCats();

            if (_activeCats.Count >= MaxActiveCats)
            {
                Debug.LogWarning($"[그리드매니저] 최대 출근 인원({MaxActiveCats}마리)에 도달해 스폰할 수 없습니다.");
                return null;
            }

            Vector2Int[] spawnCoords =
            {
                new Vector2Int(2, 2),
                new Vector2Int(1, 2),
                new Vector2Int(3, 2),
                new Vector2Int(2, 1)
            };

            int idx = slotIndexHint >= 0 ? slotIndexHint % spawnCoords.Length : _activeCats.Count % spawnCoords.Length;
            Vector2Int coord = spawnCoords[idx];
            Vector3 spawnPos = GridToIsoWorld(coord.x, coord.y) + new Vector3(0f, 0.02f, 0f);

            Sprite resolvedSprite = ResolveCatSprite(type);

            GameObject catObj = new GameObject($"고양이_{ShopCatalog.GetCatName(type)}_{_activeCats.Count + 1}");
            catObj.transform.SetParent(catsRoot, false);
            catObj.transform.position = spawnPos;
            catObj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            // 절차적 모션 전용 Visual 자식 오브젝트 (루트 이동/정렬과 분리)
            GameObject visualObj = new GameObject("Visual");
            visualObj.transform.SetParent(catObj.transform, false);
            visualObj.transform.localPosition = Vector3.zero;
            visualObj.transform.localRotation = Quaternion.identity;
            visualObj.transform.localScale = Vector3.one;

            SpriteRenderer sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sprite = resolvedSprite != null ? resolvedSprite : GetFallbackSprite();
            sr.color = Color.white;
            sr.sortingOrder = GetIsoSortingOrderForWorld(spawnPos, 2);

            // 머리 위 운반용 젤리 스프라이트
            GameObject carryObj = new GameObject("운반젤리");
            carryObj.transform.SetParent(catObj.transform, false);
            carryObj.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            carryObj.transform.localScale = new Vector3(0.46f, 0.46f, 1f);
            SpriteRenderer carrySr = carryObj.AddComponent<SpriteRenderer>();
            carrySr.sortingOrder = sr.sortingOrder + 4;
            carryObj.SetActive(false);

            // 머리 위 상태 말풍선
            GameObject bubbleObj = new GameObject("상태말풍선", typeof(RectTransform), typeof(Canvas));
            bubbleObj.transform.SetParent(catObj.transform, false);
            bubbleObj.transform.localPosition = new Vector3(0f, 1.46f, 0f);
            bubbleObj.transform.localScale = new Vector3(0.015f, 0.015f, 1f);

            Canvas bubbleCanvas = bubbleObj.GetComponent<Canvas>();
            bubbleCanvas.renderMode = RenderMode.WorldSpace;
            bubbleCanvas.sortingOrder = sr.sortingOrder + 10;

            RectTransform bubbleRect = bubbleObj.GetComponent<RectTransform>();
            bubbleRect.sizeDelta = new Vector2(102f, 28f);

            GameObject bgObj = new GameObject("말풍선배경", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgObj.transform.SetParent(bubbleObj.transform, false);
            Image bgImage = bgObj.GetComponent<Image>();
            bgImage.sprite = uiSquareSprite != null ? uiSquareSprite : GetFallbackSprite();
            bgImage.color = new Color(0.11f, 0.10f, 0.17f, 0.88f);
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            GameObject textObj = new GameObject("말풍선글자", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObj.transform.SetParent(bgObj.transform, false);
            Text bubbleText = textObj.GetComponent<Text>();
            bubbleText.font = GetDefaultRuntimeFont();
            bubbleText.fontSize = 15;
            bubbleText.fontStyle = FontStyle.Bold;
            bubbleText.alignment = TextAnchor.MiddleCenter;
            bubbleText.color = Color.white;
            bubbleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            bubbleText.verticalOverflow = VerticalWrapMode.Overflow;
            bubbleText.raycastTarget = false;
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            bubbleObj.SetActive(false);

            CatAgent agent = catObj.AddComponent<CatAgent>();
            agent.ConfigureRuntime(
                type,
                this,
                GameManager.Instance,
                visualObj.transform,
                sr,
                bubbleObj,
                bubbleText,
                bubbleCanvas,
                carrySr,
                Color.white);
            return agent;
        }

        public CatAgent GetRandomActiveCat()
        {
            CleanupDeadCats();
            if (_activeCats.Count == 0)
            {
                return null;
            }

            return _activeCats[Random.Range(0, _activeCats.Count)];
        }

        public void NotifyAllCatsAfkState(bool isAfk)
        {
            CleanupDeadCats();
            for (int i = 0; i < _activeCats.Count; i++)
            {
                if (isAfk)
                {
                    _activeCats[i].EnterSlacking();
                }
                else
                {
                    _activeCats[i].TriggerStartledRecovery();
                }
            }
        }

        private void EnsureRoots()
        {
            if (veinsRoot == null)
            {
                GameObject veinsObj = new GameObject("고정작업구역묶음");
                veinsObj.transform.SetParent(transform, false);
                veinsRoot = veinsObj.transform;
            }

            if (decosRoot == null)
            {
                GameObject decosObj = new GameObject("데코묶음");
                decosObj.transform.SetParent(transform, false);
                decosRoot = decosObj.transform;
            }

            if (catsRoot == null)
            {
                GameObject existingCatsRoot = GameObject.Find("--- 젤리광산 고양이들 ---");
                if (existingCatsRoot != null)
                {
                    catsRoot = existingCatsRoot.transform;
                }
                else
                {
                    GameObject catsObj = new GameObject("--- 젤리광산 고양이들 ---");
                    catsRoot = catsObj.transform;
                }
            }
        }

        private void BuildGridAndFixedWorkZones()
        {
            _cells = new GridCell[columns, rows];
            _veinCells.Clear();

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    _cells[x, y] = new GridCell(x, y, GridToIsoWorld(x, y));
                }
            }

            // 기존 에디터 프리뷰용 고정 작업 구역 오브젝트가 있다면 정리 후 런타임 재생성
            for (int i = veinsRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(veinsRoot.GetChild(i).gameObject);
            }

            CreateFixedVeinAt(strawberryVeinCoord, JellyType.Strawberry);
            CreateFixedVeinAt(lemonVeinCoord, JellyType.Lemon);
            CreateFixedVeinAt(grapeVeinCoord, JellyType.Grape);
            CreateFixedDropoffCartAt(dropoffCartCoord);
        }

        private void CreateFixedVeinAt(Vector2Int coord, JellyType type)
        {
            GridCell cell = GetCell(coord.x, coord.y);
            if (cell == null)
            {
                return;
            }

            cell.isLockedWorkZone = true;

            GameObject veinObj = new GameObject($"고정광맥_{JellyMetadata.GetDisplayName(type)}_{coord.x}_{coord.y}");
            veinObj.transform.SetParent(veinsRoot, false);
            veinObj.transform.position = cell.WorldPosition + new Vector3(0f, veinHeightOffset, 0f);

            JellyOre vein = veinObj.AddComponent<JellyOre>();
            Sprite sprite = GetJellySprite(type);
            bool tint = sprite == _fallbackSprite;
            int sortingOrder = GetIsoSortingOrder(coord.x, coord.y, 0);
            vein.InitializeVein(type, cell, sprite, sortingOrder, tint, veinSpriteScale);

            cell.CurrentOre = vein;
            _veinCells.Add(cell);
        }

        private void CreateFixedDropoffCartAt(Vector2Int coord)
        {
            GridCell cell = GetCell(coord.x, coord.y);
            if (cell == null)
            {
                return;
            }

            cell.isLockedWorkZone = true;
            cell.isDropoffCart = true;
            _dropoffCartCell = cell;

            GameObject cartObj = new GameObject($"젤리광차_{coord.x}_{coord.y}");
            cartObj.transform.SetParent(veinsRoot, false);
            cartObj.transform.position = cell.WorldPosition + new Vector3(0f, cartHeightOffset, 0f);
            _dropoffCartBaseScale = new Vector3(cartSpriteScale, cartSpriteScale, 1f);
            cartObj.transform.localScale = _dropoffCartBaseScale;

            SpriteRenderer sr = cartObj.AddComponent<SpriteRenderer>();
            sr.sprite = mineCartSprite != null ? mineCartSprite : GetFallbackSprite();
            sr.color = mineCartSprite != null ? Color.white : new Color(0.65f, 0.45f, 0.25f, 1f);
            sr.sortingOrder = GetIsoSortingOrder(coord.x, coord.y, 1);

            _dropoffCartTransform = cartObj.transform;
        }

        private Sprite ResolveCatSprite(CatType type)
        {
            switch (type)
            {
                case CatType.Calico:
                    return catCalicoSprite != null ? catCalicoSprite : catCheeseSprite;
                case CatType.Black:
                    return catBlackSprite != null ? catBlackSprite : catCheeseSprite;
                default:
                    return catCheeseSprite;
            }
        }

        private Sprite ResolveDecoSprite(string skinId, DecoType fallbackType)
        {
            DecoSkinDefinition def = DecoCatalog.GetBySkinId(skinId);
            string spriteKey = def != null ? def.SpriteKey : string.Empty;

            switch (spriteKey)
            {
                case "pudding_trampoline":
                    return puddingTrampolineSprite != null ? puddingTrampolineSprite : GetFallbackSprite();
                case "catnip_cushion":
                    return catnipCushionSprite != null ? catnipCushionSprite : GetFallbackSprite();
                case "snack_bowl":
                    return snackBowlSprite != null ? snackBowlSprite : GetFallbackSprite();
            }

            switch (fallbackType)
            {
                case DecoType.PuddingTrampoline:
                    return puddingTrampolineSprite != null ? puddingTrampolineSprite : GetFallbackSprite();
                case DecoType.CatnipCushion:
                    return catnipCushionSprite != null ? catnipCushionSprite : GetFallbackSprite();
                case DecoType.SnackBowl:
                    return snackBowlSprite != null ? snackBowlSprite : GetFallbackSprite();
                default:
                    return GetFallbackSprite();
            }
        }

        private void CleanupDeadCats()
        {
            for (int i = _activeCats.Count - 1; i >= 0; i--)
            {
                if (_activeCats[i] == null)
                {
                    _activeCats.RemoveAt(i);
                }
            }
        }

        private static Font GetDefaultRuntimeFont()
        {
            Font font = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "NanumGothic", "Segoe UI", "Arial" },
                15);
            if (font != null)
            {
                return font;
            }

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private Sprite GetFallbackSprite()
        {
            if (_fallbackSprite != null)
            {
                return _fallbackSprite;
            }

            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16 * 16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            return _fallbackSprite;
        }
    }
}
