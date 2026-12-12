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
        [SerializeField] private float oreHeightOffset = -0.02f;
        [SerializeField] private float oreSpriteScale = 0.96f;
        [SerializeField] private float decoHeightOffset = 0.02f;
        [SerializeField] private float decoSpriteScale = 0.95f;
        [SerializeField] private bool showDebugTileSprites = false;

        [Header("출근 고양이 슬롯 제한")]
        [SerializeField] private int maxActiveCats = MaxActiveCatSlots;

        [Header("광석 스폰 설정")]
        [SerializeField] private float spawnInterval = 2.0f;
        [SerializeField] private int initialOreCount = 4;
        [SerializeField] private int maxActiveOres = 8;
        [SerializeField] private float defaultOreDurability = 1.5f;
        [SerializeField, Range(0f, 1f)] private float goldenSpawnChance = 0.08f;

        [Header("픽셀 아트 스프라이트")]
        [SerializeField] private Sprite tileSprite;
        [SerializeField] private Sprite oreSprite;
        [SerializeField] private Sprite strawberryOreSprite;
        [SerializeField] private Sprite lemonOreSprite;
        [SerializeField] private Sprite grapeOreSprite;
        [SerializeField] private Sprite goldenOreSprite;

        [Header("고양이 및 기능성 데코 스프라이트")]
        [SerializeField] private Sprite catCheeseSprite;
        [SerializeField] private Sprite catCalicoSprite;
        [SerializeField] private Sprite catBlackSprite;
        [SerializeField] private Sprite puddingTrampolineSprite;
        [SerializeField] private Sprite catnipCushionSprite;
        [SerializeField] private Sprite uiSquareSprite;

        [Header("계층 컨테이너")]
        [SerializeField] private Color tileColorLight = new Color(0.86f, 0.90f, 0.96f, 0.25f);
        [SerializeField] private Color tileColorDark = new Color(0.75f, 0.80f, 0.90f, 0.25f);
        [SerializeField] private Transform tilesRoot;
        [SerializeField] private Transform oresRoot;
        [SerializeField] private Transform decosRoot;
        [SerializeField] private Transform catsRoot;

        private GridCell[,] _cells;
        private readonly List<GridCell> _emptyCellsBuffer = new List<GridCell>(25);
        private readonly List<CatAgent> _activeCats = new List<CatAgent>(MaxActiveCatSlots);
        private float _spawnTimer;
        private Sprite _fallbackSprite;
        private bool _hasSyncedInitialCats;

        public int Columns => columns;
        public int Rows => rows;
        public float TileWidth => tileWidth;
        public float TileHeight => tileHeight;
        public int MaxActiveCats => Mathf.Clamp(maxActiveCats, 1, MaxActiveCatSlots);
        public IReadOnlyList<CatAgent> ActiveCats => _activeCats;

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
            BuildGrid();
        }

        private void Start()
        {
            if (!_hasSyncedInitialCats && GameManager.Instance != null)
            {
                SyncCatsWithOwnedList(GameManager.Instance.OwnedCats);
            }

            for (int i = 0; i < initialOreCount; i++)
            {
                if (!TrySpawnRandomOre())
                {
                    break;
                }
            }
        }

        private void Update()
        {
            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= spawnInterval)
            {
                _spawnTimer -= spawnInterval;
                TrySpawnRandomOre();
            }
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

            // 마름모 내부 정밀 판정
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

        public Vector3 GetGridCenterWorld()
        {
            float cx = (columns - 1) * 0.5f;
            float cy = (rows - 1) * 0.5f;
            float isoX = (cx - cy) * tileWidth * 0.5f;
            float isoY = (cx + cy) * tileHeight * 0.5f;
            return new Vector3(isoX + gridOriginOffset.x, isoY + gridOriginOffset.y, 0f);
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

            // 기존 씬/동적 고양이 정리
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

            Sprite resolvedSprite = ResolveCatSprite(type, out Color tintColor);

            GameObject catObj = new GameObject($"고양이_{ShopCatalog.GetCatName(type)}_{_activeCats.Count + 1}");
            catObj.transform.SetParent(catsRoot, false);
            catObj.transform.position = spawnPos;
            catObj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            SpriteRenderer sr = catObj.AddComponent<SpriteRenderer>();
            sr.sprite = resolvedSprite != null ? resolvedSprite : GetFallbackSprite();
            sr.color = tintColor;
            sr.sortingOrder = GetIsoSortingOrderForWorld(spawnPos, 2);

            // 머리 위 상태 말풍선 자동 생성
            GameObject bubbleObj = new GameObject("상태말풍선", typeof(RectTransform), typeof(Canvas));
            bubbleObj.transform.SetParent(catObj.transform, false);
            bubbleObj.transform.localPosition = new Vector3(0f, 1.32f, 0f);
            bubbleObj.transform.localScale = new Vector3(0.015f, 0.015f, 1f);

            Canvas bubbleCanvas = bubbleObj.GetComponent<Canvas>();
            bubbleCanvas.renderMode = RenderMode.WorldSpace;
            bubbleCanvas.sortingOrder = sr.sortingOrder + 10;

            RectTransform bubbleRect = bubbleObj.GetComponent<RectTransform>();
            bubbleRect.sizeDelta = new Vector2(96f, 28f);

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
            agent.ConfigureRuntime(type, this, GameManager.Instance, bubbleObj, bubbleText, bubbleCanvas, tintColor);
            return agent;
        }

        private Sprite ResolveCatSprite(CatType type, out Color tintColor)
        {
            switch (type)
            {
                case CatType.Calico:
                    if (catCalicoSprite != null)
                    {
                        tintColor = Color.white;
                        return catCalicoSprite;
                    }

                    tintColor = ShopCatalog.GetCatFallbackTint(CatType.Calico);
                    return catCheeseSprite;

                case CatType.Black:
                    if (catBlackSprite != null)
                    {
                        tintColor = Color.white;
                        return catBlackSprite;
                    }

                    tintColor = ShopCatalog.GetCatFallbackTint(CatType.Black);
                    return catCheeseSprite;

                default:
                    tintColor = Color.white;
                    return catCheeseSprite;
            }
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

        public bool TryPlaceDeco(int x, int y, DecoType type)
        {
            GridCell cell = GetCell(x, y);
            if (cell == null || !cell.CanPlaceDeco)
            {
                return false;
            }

            EnsureRoots();

            GameObject decoObj = new GameObject($"데코_{ShopCatalog.GetDecoShortName(type)}_{x}_{y}");
            decoObj.transform.SetParent(decosRoot, false);
            decoObj.transform.position = cell.WorldPosition + new Vector3(0f, decoHeightOffset, 0f);

            DecoObject deco = decoObj.AddComponent<DecoObject>();
            Sprite sprite = ResolveDecoSprite(type);
            int sortingOrder = GetIsoSortingOrder(x, y, 1);
            deco.Initialize(type, cell, sprite, sortingOrder, decoSpriteScale);

            cell.CurrentDeco = deco;
            cell.isDecoOccupied = false;
            return true;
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
                        list.Add(new PlacedDecoRecord(x, y, cell.CurrentDeco.Type));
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
                GridCell cell = GetCell(rec.x, rec.y);
                if (cell == null)
                {
                    continue;
                }

                // 만약 해당 칸에 초기 광석이 생성돼 있었다면 치우고 데코 복원
                if (cell.CurrentOre != null)
                {
                    ConsumeOre(cell);
                }

                TryPlaceDeco(rec.x, rec.y, rec.decoType);
            }
        }

        public bool TryGetNearbyTrampoline(Vector3 worldPos, float radius, out GridCell trampolineCell)
        {
            trampolineCell = null;
            if (_cells == null)
            {
                return false;
            }

            float radiusSqr = radius * radius;
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    GridCell cell = _cells[x, y];
                    if (cell.CurrentDeco == null || cell.CurrentDeco.Type != DecoType.PuddingTrampoline)
                    {
                        continue;
                    }

                    if ((cell.WorldPosition - worldPos).sqrMagnitude <= radiusSqr)
                    {
                        trampolineCell = cell;
                        return true;
                    }
                }
            }

            return false;
        }

        public bool TryReserveAvailableCatnipCushion(Vector3 fromPos, out GridCell cushionCell)
        {
            cushionCell = null;
            if (_cells == null)
            {
                return false;
            }

            float bestDistSqr = float.MaxValue;
            GridCell bestCell = null;

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    GridCell cell = _cells[x, y];
                    if (cell.CurrentDeco == null ||
                        cell.CurrentDeco.Type != DecoType.CatnipCushion ||
                        cell.isDecoOccupied)
                    {
                        continue;
                    }

                    float distSqr = (cell.WorldPosition - fromPos).sqrMagnitude;
                    if (distSqr < bestDistSqr)
                    {
                        bestDistSqr = distSqr;
                        bestCell = cell;
                    }
                }
            }

            if (bestCell != null)
            {
                bestCell.isDecoOccupied = true;
                cushionCell = bestCell;
                return true;
            }

            return false;
        }

        public void ReleaseDecoOccupation(GridCell cell)
        {
            if (cell != null)
            {
                cell.isDecoOccupied = false;
            }
        }

        public List<JellyType> HarvestOresInArea(int centerX, int centerY, int radius = 1)
        {
            List<JellyType> harvested = new List<JellyType>();
            if (_cells == null)
            {
                return harvested;
            }

            for (int y = centerY - radius; y <= centerY + radius; y++)
            {
                for (int x = centerX - radius; x <= centerX + radius; x++)
                {
                    GridCell cell = GetCell(x, y);
                    if (cell == null || cell.CurrentOre == null)
                    {
                        continue;
                    }

                    harvested.Add(cell.CurrentOre.Type);
                    ConsumeOre(cell);
                }
            }

            return harvested;
        }

        private Sprite ResolveDecoSprite(DecoType type)
        {
            switch (type)
            {
                case DecoType.PuddingTrampoline:
                    return puddingTrampolineSprite != null ? puddingTrampolineSprite : GetFallbackSprite();
                case DecoType.CatnipCushion:
                    return catnipCushionSprite != null ? catnipCushionSprite : GetFallbackSprite();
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

        private void EnsureRoots()
        {
            if (tilesRoot == null)
            {
                GameObject tilesObj = new GameObject("타일묶음");
                tilesObj.transform.SetParent(transform, false);
                tilesRoot = tilesObj.transform;
            }

            if (oresRoot == null)
            {
                GameObject oresObj = new GameObject("광석묶음");
                oresObj.transform.SetParent(transform, false);
                oresRoot = oresObj.transform;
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

        private void BuildGrid()
        {
            _cells = new GridCell[columns, rows];
            Sprite resolvedTileSprite = tileSprite != null ? tileSprite : GetFallbackSprite();

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    Vector3 worldPos = GridToIsoWorld(x, y);
                    _cells[x, y] = new GridCell(x, y, worldPos);

                    if (!showDebugTileSprites)
                    {
                        continue;
                    }

                    GameObject tileObj = new GameObject($"타일_{x}_{y}");
                    tileObj.transform.SetParent(tilesRoot, false);
                    tileObj.transform.position = worldPos;
                    tileObj.transform.localScale = Vector3.one;

                    SpriteRenderer sr = tileObj.AddComponent<SpriteRenderer>();
                    sr.sprite = resolvedTileSprite;
                    sr.color = ((x + y) % 2 == 0) ? tileColorLight : tileColorDark;
                    sr.sortingOrder = IslandSortingOrder + 1;
                }
            }
        }

        public GridCell GetCell(int x, int y)
        {
            if (_cells == null || x < 0 || x >= columns || y < 0 || y >= rows)
            {
                return null;
            }

            return _cells[x, y];
        }

        public int GetActiveOreCount()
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
                    if (_cells[x, y].CurrentOre != null)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        public bool TrySpawnRandomOre()
        {
            if (_cells == null || GetActiveOreCount() >= maxActiveOres)
            {
                return false;
            }

            _emptyCellsBuffer.Clear();
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    GridCell cell = _cells[x, y];
                    if (cell.IsEmpty && !cell.isReserved)
                    {
                        _emptyCellsBuffer.Add(cell);
                    }
                }
            }

            if (_emptyCellsBuffer.Count == 0)
            {
                return false;
            }

            GridCell targetCell = _emptyCellsBuffer[Random.Range(0, _emptyCellsBuffer.Count)];
            JellyType type = RollRandomJellyType();
            SpawnOreAtCell(targetCell, type);
            return true;
        }

        public JellyType RollRandomJellyType()
        {
            float bonusChance = ProductivityManager.Instance != null
                ? ProductivityManager.Instance.GoldenDropBonus
                : 0f;

            float effectiveGoldenChance = Mathf.Clamp01(goldenSpawnChance + bonusChance);
            if (Random.value < effectiveGoldenChance)
            {
                return JellyType.Golden;
            }

            JellyType[] normalTypes = JellyMetadata.MarketTypes;
            return normalTypes[Random.Range(0, normalTypes.Length)];
        }

        private Sprite ResolveOreSprite(JellyType type, out bool tintWithMetadataColor)
        {
            Sprite dedicated = null;
            switch (type)
            {
                case JellyType.Strawberry:
                    dedicated = strawberryOreSprite;
                    break;
                case JellyType.Lemon:
                    dedicated = lemonOreSprite;
                    break;
                case JellyType.Grape:
                    dedicated = grapeOreSprite;
                    break;
                case JellyType.Golden:
                    dedicated = goldenOreSprite;
                    break;
            }

            if (dedicated != null)
            {
                tintWithMetadataColor = false;
                return dedicated;
            }

            tintWithMetadataColor = true;
            return oreSprite != null ? oreSprite : GetFallbackSprite();
        }

        private void SpawnOreAtCell(GridCell cell, JellyType type)
        {
            GameObject oreObj = new GameObject($"젤리광석_{JellyMetadata.GetDisplayName(type)}_{cell.X}_{cell.Y}");
            oreObj.transform.SetParent(oresRoot, false);
            oreObj.transform.position = cell.WorldPosition + new Vector3(0f, oreHeightOffset, 0f);

            JellyOre ore = oreObj.AddComponent<JellyOre>();
            Sprite resolvedOreSprite = ResolveOreSprite(type, out bool tintColor);
            float durability = type == JellyType.Golden ? defaultOreDurability * 1.4f : defaultOreDurability;
            int sortingOrder = GetIsoSortingOrder(cell.X, cell.Y, 0);
            float scale = tintColor ? 0.64f : oreSpriteScale;

            ore.Initialize(type, cell, resolvedOreSprite, sortingOrder, durability, tintColor, scale);

            cell.CurrentOre = ore;
            cell.isReserved = false;
        }

        public bool TryReserveNearestAvailableOre(Vector3 fromPosition, out GridCell reservedCell)
        {
            reservedCell = null;
            if (_cells == null)
            {
                return false;
            }

            float bestDistSqr = float.MaxValue;
            GridCell bestCell = null;

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    GridCell cell = _cells[x, y];
                    if (!cell.HasAvailableOre)
                    {
                        continue;
                    }

                    float distSqr = (cell.WorldPosition - fromPosition).sqrMagnitude;
                    if (distSqr < bestDistSqr)
                    {
                        bestDistSqr = distSqr;
                        bestCell = cell;
                    }
                }
            }

            if (bestCell != null && bestCell.TryReserve())
            {
                reservedCell = bestCell;
                return true;
            }

            return false;
        }

        public void ReleaseReservation(GridCell cell)
        {
            if (cell != null)
            {
                cell.ReleaseReservation();
            }
        }

        public void ConsumeOre(GridCell cell)
        {
            if (cell == null)
            {
                return;
            }

            if (cell.CurrentOre != null)
            {
                Destroy(cell.CurrentOre.gameObject);
            }

            cell.ClearOre();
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
