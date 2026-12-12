using System.Collections.Generic;
using JellyMine.Core;
using UnityEngine;

namespace JellyMine.Grid
{
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        [Header("Grid Layout (8x8, 48px cell = 384x384 in 480x480)")]
        [SerializeField] private int columns = 8;
        [SerializeField] private int rows = 8;
        [SerializeField] private float cellSize = 1.0f;
        // 480px height = TopBar(44px) + Grid(384px) + BottomDock(52px); +4px (+4/48 unit) centers grid cleanly between bars.
        [SerializeField] private Vector2 gridCenterOffset = new Vector2(0f, 4f / 48f);

        [Header("Ore Spawning")]
        [SerializeField] private float spawnInterval = 2.0f;
        [SerializeField] private int initialOreCount = 4;
        [SerializeField] private int maxActiveOres = 12;
        [SerializeField] private float defaultOreDurability = 1.5f;
        [SerializeField, Range(0f, 1f)] private float goldenSpawnChance = 0.08f;

        [Header("Visuals")]
        [SerializeField] private Sprite tileSprite;
        [SerializeField] private Sprite oreSprite;
        [SerializeField] private Color tileColorLight = new Color(0.24f, 0.22f, 0.30f, 1f);
        [SerializeField] private Color tileColorDark = new Color(0.20f, 0.18f, 0.26f, 1f);
        [SerializeField] private Transform tilesRoot;
        [SerializeField] private Transform oresRoot;

        private GridCell[,] _cells;
        private readonly List<GridCell> _emptyCellsBuffer = new List<GridCell>(64);
        private float _spawnTimer;
        private Sprite _fallbackSprite;

        public int Columns => columns;
        public int Rows => rows;
        public float CellSize => cellSize;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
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

        private void EnsureRoots()
        {
            if (tilesRoot == null)
            {
                GameObject tilesObj = new GameObject("Tiles");
                tilesObj.transform.SetParent(transform, false);
                tilesRoot = tilesObj.transform;
            }

            if (oresRoot == null)
            {
                GameObject oresObj = new GameObject("Ores");
                oresObj.transform.SetParent(transform, false);
                oresRoot = oresObj.transform;
            }
        }

        private void BuildGrid()
        {
            _cells = new GridCell[columns, rows];
            Sprite resolvedTileSprite = tileSprite != null ? tileSprite : GetFallbackSprite();

            float startX = -((columns - 1) * 0.5f) * cellSize + gridCenterOffset.x;
            float startY = -((rows - 1) * 0.5f) * cellSize + gridCenterOffset.y;

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    Vector3 worldPos = new Vector3(startX + x * cellSize, startY + y * cellSize, 0f);
                    _cells[x, y] = new GridCell(x, y, worldPos);

                    GameObject tileObj = new GameObject($"Tile_{x}_{y}");
                    tileObj.transform.SetParent(tilesRoot, false);
                    tileObj.transform.position = worldPos;
                    tileObj.transform.localScale = new Vector3(cellSize * 0.96f, cellSize * 0.96f, 1f);

                    SpriteRenderer sr = tileObj.AddComponent<SpriteRenderer>();
                    sr.sprite = resolvedTileSprite;
                    sr.color = ((x + y) % 2 == 0) ? tileColorLight : tileColorDark;
                    sr.sortingOrder = 0;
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

        private JellyType RollRandomJellyType()
        {
            if (Random.value < goldenSpawnChance)
            {
                return JellyType.Golden;
            }

            JellyType[] normalTypes = JellyMetadata.MarketTypes;
            return normalTypes[Random.Range(0, normalTypes.Length)];
        }

        private void SpawnOreAtCell(GridCell cell, JellyType type)
        {
            GameObject oreObj = new GameObject($"JellyOre_{type}_{cell.X}_{cell.Y}");
            oreObj.transform.SetParent(oresRoot, false);
            oreObj.transform.position = cell.WorldPosition;

            JellyOre ore = oreObj.AddComponent<JellyOre>();
            Sprite resolvedOreSprite = oreSprite != null ? oreSprite : GetFallbackSprite();
            float durability = type == JellyType.Golden ? defaultOreDurability * 1.4f : defaultOreDurability;
            ore.Initialize(type, cell, resolvedOreSprite, durability);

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
