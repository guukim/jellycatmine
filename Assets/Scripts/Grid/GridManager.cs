using System.Collections.Generic;
using JellyMine.Cat;
using JellyMine.Core;
using UnityEngine;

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
        [SerializeField] private Color tileColorLight = new Color(0.86f, 0.90f, 0.96f, 0.25f);
        [SerializeField] private Color tileColorDark = new Color(0.75f, 0.80f, 0.90f, 0.25f);
        [SerializeField] private Transform tilesRoot;
        [SerializeField] private Transform oresRoot;

        private GridCell[,] _cells;
        private readonly List<GridCell> _emptyCellsBuffer = new List<GridCell>(25);
        private readonly List<CatAgent> _activeCats = new List<CatAgent>(MaxActiveCatSlots);
        private float _spawnTimer;
        private Sprite _fallbackSprite;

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

        public Vector3 GetGridCenterWorld()
        {
            float cx = (columns - 1) * 0.5f;
            float cy = (rows - 1) * 0.5f;
            float isoX = (cx - cy) * tileWidth * 0.5f;
            float isoY = (cx + cy) * tileHeight * 0.5f;
            return new Vector3(isoX + gridOriginOffset.x, isoY + gridOriginOffset.y, 0f);
        }

        // 바닥 섬(-100)보다 항상 높은 양수 sortingOrder 유지: 10 + (10 - (x + y)) * 4 + layerOffset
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

            cell.Clear();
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
