using System;
using System.Collections.Generic;
using JellyMine.Market;
using UnityEngine;

namespace JellyMine.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("경제")]
        [SerializeField] private long gold;

        private readonly Dictionary<JellyType, int> _inventory = new Dictionary<JellyType, int>();

        public long Gold => gold;

        public event Action<long> OnGoldChanged;
        public event Action<JellyType, int> OnInventoryChanged;
        public event Action<int, long> OnJelliesSold;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeInventory();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeInventory()
        {
            foreach (JellyType type in Enum.GetValues(typeof(JellyType)))
            {
                if (!_inventory.ContainsKey(type))
                {
                    _inventory[type] = 0;
                }
            }
        }

        public int GetJellyCount(JellyType type)
        {
            return _inventory.TryGetValue(type, out int count) ? count : 0;
        }

        public int GetTotalJellyCount()
        {
            int total = 0;
            foreach (KeyValuePair<JellyType, int> pair in _inventory)
            {
                total += pair.Value;
            }

            return total;
        }

        public void AddJelly(JellyType type, int amount = 1)
        {
            if (amount <= 0)
            {
                return;
            }

            InitializeInventory();
            _inventory[type] += amount;
            OnInventoryChanged?.Invoke(type, _inventory[type]);
        }

        public void AddGold(long amount)
        {
            if (amount == 0)
            {
                return;
            }

            gold = Math.Max(0L, gold + amount);
            OnGoldChanged?.Invoke(gold);
        }

        public long CalculateTotalInventoryValue()
        {
            InitializeInventory();
            long totalValue = 0;
            MarketManager market = MarketManager.Instance;

            foreach (KeyValuePair<JellyType, int> pair in _inventory)
            {
                if (pair.Value <= 0)
                {
                    continue;
                }

                int unitPrice = market != null
                    ? market.GetCurrentUnitPrice(pair.Key)
                    : JellyMetadata.GetBasePrice(pair.Key);

                totalValue += (long)pair.Value * unitPrice;
            }

            return totalValue;
        }

        public long SellJelly(JellyType type)
        {
            InitializeInventory();

            int count = _inventory[type];
            if (count <= 0)
            {
                Debug.Log($"[게임매니저] 판매할 {JellyMetadata.GetDisplayName(type)} 젤리가 없습니다.");
                return 0;
            }

            MarketManager market = MarketManager.Instance;
            int unitPrice = market != null
                ? market.GetCurrentUnitPrice(type)
                : JellyMetadata.GetBasePrice(type);

            long earned = (long)count * unitPrice;
            _inventory[type] = 0;
            OnInventoryChanged?.Invoke(type, 0);

            AddGold(earned);
            OnJelliesSold?.Invoke(count, earned);
            Debug.Log($"[게임매니저] {JellyMetadata.GetDisplayName(type)} 젤리 {count}개를 판매해 {earned:N0}골드를 얻었습니다.");
            return earned;
        }

        public long SellAllJellies()
        {
            InitializeInventory();

            int totalSoldCount = 0;
            long totalEarned = 0;
            MarketManager market = MarketManager.Instance;

            JellyType[] allTypes = (JellyType[])Enum.GetValues(typeof(JellyType));
            for (int i = 0; i < allTypes.Length; i++)
            {
                JellyType type = allTypes[i];
                int count = _inventory[type];
                if (count <= 0)
                {
                    continue;
                }

                int unitPrice = market != null
                    ? market.GetCurrentUnitPrice(type)
                    : JellyMetadata.GetBasePrice(type);

                totalSoldCount += count;
                totalEarned += (long)count * unitPrice;
                _inventory[type] = 0;
                OnInventoryChanged?.Invoke(type, 0);
            }

            if (totalSoldCount > 0)
            {
                AddGold(totalEarned);
                OnJelliesSold?.Invoke(totalSoldCount, totalEarned);
                Debug.Log($"[게임매니저] 젤리 {totalSoldCount}개를 판매해 {totalEarned:N0}골드를 얻었습니다.");
            }
            else
            {
                Debug.Log("[게임매니저] 판매할 젤리가 없습니다.");
            }

            return totalEarned;
        }

        public void LoadState(long savedGold, int strawberry, int lemon, int grape, int golden)
        {
            InitializeInventory();

            gold = Math.Max(0L, savedGold);
            _inventory[JellyType.Strawberry] = Math.Max(0, strawberry);
            _inventory[JellyType.Lemon] = Math.Max(0, lemon);
            _inventory[JellyType.Grape] = Math.Max(0, grape);
            _inventory[JellyType.Golden] = Math.Max(0, golden);

            OnGoldChanged?.Invoke(gold);
            OnInventoryChanged?.Invoke(JellyType.Strawberry, _inventory[JellyType.Strawberry]);
            OnInventoryChanged?.Invoke(JellyType.Lemon, _inventory[JellyType.Lemon]);
            OnInventoryChanged?.Invoke(JellyType.Grape, _inventory[JellyType.Grape]);
            OnInventoryChanged?.Invoke(JellyType.Golden, _inventory[JellyType.Golden]);
        }

        public void ResetState()
        {
            LoadState(0L, 0, 0, 0, 0);
        }
    }
}
