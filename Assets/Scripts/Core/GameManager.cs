using System;
using System.Collections.Generic;
using JellyMine.Market;
using UnityEngine;

namespace JellyMine.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Economy")]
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
                Debug.Log($"[GameManager] Sold {totalSoldCount} jellies for {totalEarned:N0}G.");
            }
            else
            {
                Debug.Log("[GameManager] No jellies in inventory to sell.");
            }

            return totalEarned;
        }
    }
}
