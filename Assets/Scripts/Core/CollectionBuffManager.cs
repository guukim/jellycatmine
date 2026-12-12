using System;
using System.Collections.Generic;
using UnityEngine;

namespace JellyMine.Core
{
    public class CollectionBuffManager : MonoBehaviour
    {
        public static CollectionBuffManager Instance { get; private set; }

        [Header("보유 효과(영구 도감 버프) 설정")]
        [SerializeField] private float miningSpeedBonusPerItemPercent = 2.0f;

        private readonly HashSet<string> _ownedItemIds = new HashSet<string>();

        public int OwnedItemCount => _ownedItemIds.Count;
        public float BonusPerItemPercent => Mathf.Max(0f, miningSpeedBonusPerItemPercent);
        public float TotalMiningSpeedBonusPercent => OwnedItemCount * BonusPerItemPercent;
        public float MiningSpeedMultiplier => 1.0f + (TotalMiningSpeedBonusPercent * 0.01f);

        public event Action OnCollectionBuffChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool RegisterOwnedItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            if (_ownedItemIds.Add(itemId))
            {
                Debug.Log($"[보유버프] '{itemId}' 도감 등록! 현재 보유 버프: 채굴 속도 +{TotalMiningSpeedBonusPercent:0.#}% ({OwnedItemCount}종)");
                OnCollectionBuffChanged?.Invoke();
                return true;
            }

            return false;
        }

        public bool HasItem(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && _ownedItemIds.Contains(itemId);
        }

        public List<string> GetOwnedItemIdsCopy()
        {
            return new List<string>(_ownedItemIds);
        }

        public void LoadOwnedItems(IEnumerable<string> itemIds)
        {
            _ownedItemIds.Clear();
            if (itemIds != null)
            {
                foreach (string id in itemIds)
                {
                    if (!string.IsNullOrEmpty(id))
                    {
                        _ownedItemIds.Add(id);
                    }
                }
            }

            OnCollectionBuffChanged?.Invoke();
        }

        public void ResetCollection()
        {
            _ownedItemIds.Clear();
            OnCollectionBuffChanged?.Invoke();
        }

        public string GetBuffSummaryText()
        {
            return $"보유 버프: 채굴 속도 +{TotalMiningSpeedBonusPercent:0.#}% ({OwnedItemCount}종)";
        }
    }
}
